using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;

namespace SimpleConverter
{
    /// <summary>
    /// Performs semantic analysis and fixes on converted C# code using Roslyn
    /// </summary>
    public class SemanticPostFixer
    {
        private static bool _msbuildLocatorRegistered = false;
        private readonly ConversionReport? _report;

        public SemanticPostFixer(ConversionReport? report = null)
        {
            _report = report;

            // Register MSBuild once per app domain
            if (!_msbuildLocatorRegistered)
            {
                try
                {
                    MSBuildLocator.RegisterDefaults();
                    _msbuildLocatorRegistered = true;
                }
                catch (InvalidOperationException)
                {
                    // Already registered, ignore
                }
            }
        }

        /// <summary>
        /// Apply all semantic fixes to a converted C# project
        /// </summary>
        public async Task<bool> ApplySemanticFixesAsync(string csprojPath)
        {
            if (!File.Exists(csprojPath))
            {
                Console.WriteLine($"Warning: Project file not found: {csprojPath}");
                return false;
            }

            try
            {
                Console.WriteLine($"  Applying semantic fixes to {Path.GetFileName(csprojPath)}...");

                // Clean #error directives first
                Console.WriteLine($"  [CLEAN] Removing #error directives...");
                var filesCleaned = await ErrorDirectiveCleaner.CleanProjectAsync(csprojPath);
                if (filesCleaned > 0)
                {
                    Console.WriteLine($"  [CLEAN] Cleaned {filesCleaned} files with #error directives");
                }

                Console.WriteLine($"  [DEBUG] Loading workspace...");

                // Load project into Roslyn workspace
                using var workspace = MSBuildWorkspace.Create();

                // Track workspace diagnostics
                var workspaceErrors = new List<string>();
                workspace.WorkspaceFailed += (sender, e) =>
                {
                    var message = $"  [DEBUG] Workspace: {e.Diagnostic.Kind} - {e.Diagnostic.Message}";
                    Console.WriteLine(message);
                    if (e.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
                    {
                        workspaceErrors.Add(e.Diagnostic.Message);
                    }
                };

                Console.WriteLine($"  [DEBUG] Opening project: {csprojPath}");
                var project = await workspace.OpenProjectAsync(csprojPath);
                if (project == null)
                {
                    Console.WriteLine("  Warning: Could not load project into workspace");
                    return false;
                }

                Console.WriteLine($"  [DEBUG] Project loaded: {project.Name}");
                Console.WriteLine($"  [DEBUG] Documents: {project.Documents.Count()}");
                Console.WriteLine($"  [DEBUG] References: {project.MetadataReferences.Count()}");

                // Check if workspace had errors
                if (workspaceErrors.Any())
                {
                    Console.WriteLine($"  [DEBUG] Workspace had {workspaceErrors.Count} errors");
                }

                // Apply fixes to each document
                int totalFixes = 0;
                foreach (var document in project.Documents)
                {
                    if (document.FilePath == null || !document.FilePath.EndsWith(".cs"))
                        continue;

                    Console.WriteLine($"  [DEBUG] Processing: {Path.GetFileName(document.FilePath)}");
                    var fixes = await ApplyDocumentFixesAsync(document);
                    Console.WriteLine($"  [DEBUG] Fixes applied: {fixes}");
                    totalFixes += fixes;
                }

                Console.WriteLine($"  ✓ Applied {totalFixes} semantic fixes");
                return totalFixes > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Warning: Semantic fixing failed: {ex.Message}");
                Console.WriteLine($"  [DEBUG] Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        /// <summary>
        /// Apply semantic fixes to a single document
        /// </summary>
        private async Task<int> ApplyDocumentFixesAsync(Document document)
        {
            Console.WriteLine($"    [DEBUG] Getting syntax root...");
            var root = await document.GetSyntaxRootAsync();
            if (root == null)
            {
                Console.WriteLine($"    [DEBUG] ERROR: root is null");
                return 0;
            }
            Console.WriteLine($"    [DEBUG] Root node: {root.GetType().Name}, Children: {root.ChildNodes().Count()}");

            Console.WriteLine($"    [DEBUG] Getting semantic model...");
            var semanticModel = await document.GetSemanticModelAsync();
            if (semanticModel == null)
            {
                Console.WriteLine($"    [DEBUG] ERROR: semantic model is null");
                return 0;
            }
            Console.WriteLine($"    [DEBUG] Semantic model obtained successfully");

            // Check for compilation errors
            var diagnostics = semanticModel.Compilation.GetDiagnostics();
            var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
            Console.WriteLine($"    [DEBUG] Compilation errors: {errors.Count}");
            if (errors.Any())
            {
                foreach (var error in errors.Take(5))
                {
                    Console.WriteLine($"    [DEBUG]   - {error.Id}: {error.GetMessage()}");
                }
            }

            int fixCount = 0;
            Console.WriteLine($"    [DEBUG] Creating rewriter and visiting tree...");
            var rewriter = new SemanticFixRewriter(semanticModel, _report, ref fixCount);
            var newRoot = rewriter.Visit(root);
            Console.WriteLine($"    [DEBUG] Tree visit complete, fixCount={fixCount}");

            if (newRoot != root && document.FilePath != null)
            {
                Console.WriteLine($"    [DEBUG] Writing changes to file...");
                // Write the fixed code back to the file
                var code = newRoot.ToFullString();
                await File.WriteAllTextAsync(document.FilePath, code);
                Console.WriteLine($"    [DEBUG] File written successfully");
            }
            else if (newRoot == root)
            {
                Console.WriteLine($"    [DEBUG] No changes made to syntax tree");
            }

            return fixCount;
        }

        /// <summary>
        /// Roslyn syntax rewriter that applies semantic fixes
        /// </summary>
        private class SemanticFixRewriter : CSharpSyntaxRewriter
        {
            private readonly SemanticModel _semanticModel;
            private readonly ConversionReport? _report;
            private int _fixCount;

            public SemanticFixRewriter(SemanticModel semanticModel, ConversionReport? report, ref int fixCount)
            {
                _semanticModel = semanticModel;
                _report = report;
                _fixCount = fixCount;
            }

            /// <summary>
            /// Fix VB constants like vbCrLf, Now, Today
            /// Example: vbCrLf → Environment.NewLine
            /// </summary>
            public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
            {
                var visited = (IdentifierNameSyntax?)base.VisitIdentifierName(node);
                if (visited == null)
                    return null;

                // Get symbol information
                var symbolInfo = _semanticModel.GetSymbolInfo(node);
                var symbol = symbolInfo.Symbol;

                // Check for VB constants (when symbol is undefined)
                if (symbol == null && symbolInfo.CandidateSymbols.Length == 0)
                {
                    var replacements = new Dictionary<string, string>
                    {
                        { "vbCrLf", "Environment.NewLine" },
                        { "vbCr", "\"\\r\"" },
                        { "vbLf", "\"\\n\"" },
                        { "vbTab", "\"\\t\"" },
                        { "vbNullString", "string.Empty" },
                        { "Now", "DateTime.Now" },
                        { "Today", "DateTime.Today" }
                    };

                    var identifier = visited.Identifier.ValueText;
                    if (replacements.ContainsKey(identifier))
                    {
                        var replacement = replacements[identifier];
                        var expr = SyntaxFactory.ParseExpression(replacement);
                        _fixCount++;
                        _report?.RecordFix("Semantic: VB Constant Replacement");
                        return expr.WithTriviaFrom(visited);
                    }
                }

                return visited;
            }

            /// <summary>
            /// Fix missing parentheses on method calls
            /// Example: frame.GetFileName → frame.GetFileName()
            /// </summary>
            public override SyntaxNode? VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
            {
                var memberName = node.Name.Identifier.ValueText;

                var visited = (MemberAccessExpressionSyntax?)base.VisitMemberAccessExpression(node);
                if (visited == null)
                    return visited;

                // Don't fix if already part of an invocation
                if (node.Parent is InvocationExpressionSyntax)
                {
                    return visited;
                }

                // Don't fix if it's a declaration or assignment target
                if (IsDeclarationOrAssignmentTarget(node))
                {
                    return visited;
                }

                // Get symbol information for the member being accessed
                var symbolInfo = _semanticModel.GetSymbolInfo(node);
                var symbol = symbolInfo.Symbol;

                // Debug output for GetFileName, GetMethod, GetFileLineNumber
                if (memberName == "GetFileName" || memberName == "GetMethod" || memberName == "GetFileLineNumber")
                {
                    Console.WriteLine($"      [DEBUG] Found {memberName}: symbol={symbol?.GetType().Name ?? "null"}, kind={symbol?.Kind}");
                    if (symbol is IMethodSymbol ms)
                    {
                        Console.WriteLine($"      [DEBUG]   MethodKind={ms.MethodKind}");
                    }
                    else if (symbolInfo.CandidateSymbols.Any())
                    {
                        Console.WriteLine($"      [DEBUG]   CandidateSymbols={symbolInfo.CandidateSymbols.Length}, Reason={symbolInfo.CandidateReason}");
                    }
                }

                // Check if it's a method without parentheses
                if (symbol is IMethodSymbol methodSymbol)
                {
                    // Skip property getters/setters and operators
                    if (methodSymbol.MethodKind == MethodKind.PropertyGet ||
                        methodSymbol.MethodKind == MethodKind.PropertySet ||
                        methodSymbol.MethodKind == MethodKind.BuiltinOperator ||
                        methodSymbol.MethodKind == MethodKind.UserDefinedOperator)
                    {
                        return visited;
                    }

                    Console.WriteLine($"      [DEBUG] FIXING {memberName} by adding parentheses");
                    // Add parentheses to make it an invocation
                    var invocation = SyntaxFactory.InvocationExpression(visited);
                    _fixCount++;
                    _report?.RecordFix("Semantic: Missing Method Parentheses");
                    return invocation;
                }

                return visited;
            }

            /// <summary>
            /// Fix collection Item() method calls to indexer syntax
            /// Example: list.Item(0) → list[0]
            /// </summary>
            public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
            {
                var visited = (InvocationExpressionSyntax?)base.VisitInvocationExpression(node);
                if (visited == null)
                    return visited;

                // Check for .Item() method calls
                if (visited.Expression is MemberAccessExpressionSyntax memberAccess &&
                    memberAccess.Name.Identifier.ValueText == "Item" &&
                    visited.ArgumentList.Arguments.Count == 1)
                {
                    var symbolInfo = _semanticModel.GetSymbolInfo(memberAccess);
                    var symbol = symbolInfo.Symbol;

                    // Check if this should be an indexer
                    if (symbol is IMethodSymbol methodSymbol)
                    {
                        var containingType = methodSymbol.ContainingType;

                        // Check if the containing type has an indexer
                        var indexer = containingType.GetMembers()
                            .OfType<IPropertySymbol>()
                            .FirstOrDefault(p => p.IsIndexer);

                        if (indexer != null)
                        {
                            // Convert to indexer syntax: obj[arg]
                            var elementAccess = SyntaxFactory.ElementAccessExpression(
                                memberAccess.Expression,
                                SyntaxFactory.BracketedArgumentList(visited.ArgumentList.Arguments)
                            );

                            _fixCount++;
                            _report?.RecordFix("Semantic: Collection Item to Indexer");
                            return elementAccess.WithTriviaFrom(visited);
                        }
                    }
                }

                return visited;
            }

            /// <summary>
            /// Fix nullable bool conversions
            /// Example: if (nullableBool) → if (nullableBool == true)
            /// </summary>
            public override SyntaxNode? VisitIfStatement(IfStatementSyntax node)
            {
                var visited = (IfStatementSyntax?)base.VisitIfStatement(node);
                if (visited == null)
                    return visited;

                // Check if condition is nullable bool
                var typeInfo = _semanticModel.GetTypeInfo(node.Condition);
                if (typeInfo.Type != null &&
                    typeInfo.Type.ToString() == "bool?" &&
                    node.Condition is IdentifierNameSyntax identifier)
                {
                    // Add .GetValueOrDefault() or == true
                    var fixedCondition = SyntaxFactory.BinaryExpression(
                        SyntaxKind.EqualsExpression,
                        identifier,
                        SyntaxFactory.LiteralExpression(
                            SyntaxKind.TrueLiteralExpression)
                    );

                    _fixCount++;
                    _report?.RecordFix("Semantic: Nullable Bool Conversion");
                    return visited.WithCondition(fixedCondition);
                }

                return visited;
            }

            /// <summary>
            /// Helper: Check if node is a declaration or assignment target
            /// </summary>
            private bool IsDeclarationOrAssignmentTarget(SyntaxNode node)
            {
                var parent = node.Parent;

                // Check for variable declaration
                if (parent is VariableDeclaratorSyntax)
                    return true;

                // Check for parameter
                if (parent is ParameterSyntax)
                    return true;

                // Check for assignment target
                if (parent is AssignmentExpressionSyntax assignment &&
                    assignment.Left == node)
                    return true;

                return false;
            }
        }
    }
}
