using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SimpleConverter
{
    /// <summary>
    /// Applies common post-conversion fixes to C# code generated from VB.NET
    /// </summary>
    public static class PostConversionFixer
    {
        /// <summary>
        /// Apply all automatic fixes to converted C# code
        /// </summary>
        public static string ApplyAllFixes(string csCode, string fileName, ConversionReport report = null)
        {
            if (string.IsNullOrEmpty(csCode))
                return csCode;

            // Apply fixes in order, tracking each one
            csCode = ApplyFix(csCode, "RaiseEvent Statements", FixRaiseEventStatements, report);
            csCode = ApplyFix(csCode, "Nullable Type Issues", FixNullableTypeIssues, report);
            csCode = ApplyFix(csCode, "Global Namespace References", FixGlobalNamespace, report);
            csCode = ApplyFix(csCode, "Dictionary Type Arguments", FixDictionaryWithoutTypeArgs, report);
            csCode = ApplyFix(csCode, "Unnecessary 'new' Keywords", RemoveUnnecessaryNewKeywords, report);
            csCode = ApplyFix(csCode, "My Namespace References", c => FixMyNamespaceReferences(c, fileName), report);
            csCode = ApplyFix(csCode, "VisualBasic Import", EnsureVisualBasicImport, report);

            return csCode;
        }

        private static string ApplyFix(string code, string fixName, Func<string, string> fixFunc, ConversionReport report)
        {
            string originalCode = code;
            string fixedCode = fixFunc(code);

            if (report != null && fixedCode != originalCode)
            {
                report.RecordFix(fixName);
            }

            return fixedCode;
        }

        /// <summary>
        /// Fix: Cannot convert RaiseEventStatementSyntax
        /// Replace #error blocks with proper event invocation
        /// </summary>
        private static string FixRaiseEventStatements(string code)
        {
            // Pattern matches the entire error block from ICSharpCode
            var raiseEventPattern = new Regex(
                @";\s*#error\s+Cannot convert RaiseEventStatementSyntax.*?" +
                @"Context:\s*RaiseEvent\s+(\w+)\s*\(.*?\)\s*\*/",
                RegexOptions.Singleline
            );

            return raiseEventPattern.Replace(code, match =>
            {
                // Extract event name from the error comment
                var contextMatch = Regex.Match(match.Value, @"RaiseEvent\s+(\w+)\s*\(");
                if (contextMatch.Success)
                {
                    var eventName = contextMatch.Groups[1].Value;
                    return $"\r\n            {eventName}?.Invoke(this, e);";
                }
                return match.Value;
            });
        }

        /// <summary>
        /// Fix: Cannot declare variable of static type 'Nullable'
        /// Replace non-generic Nullable with int? or Nullable<int>
        /// </summary>
        private static string FixNullableTypeIssues(string code)
        {
            // Fix: private Nullable _FieldName; → private bool? _FieldName;
            // Look ahead to see what the actual type should be based on the property (multiline support)
            code = Regex.Replace(code,
                @"private\s+Nullable\s+(_\w+);\s*public\s+Nullable<(\w+)>",
                m => $"private {m.Groups[2].Value}? {m.Groups[1].Value};\n    public Nullable<{m.Groups[2].Value}>",
                RegexOptions.Singleline);

            // Fix: new Nullable → new int?
            code = Regex.Replace(code, @"\bnew\s+Nullable\s*(?![<])", "new int?");

            // Fix: Nullable variable declarations (only in assignments) → int?
            code = Regex.Replace(code, @"\bNullable\s+(\w+)\s*=", "int? $1 =");

            // Fix: Nullable as parameter type → int?
            code = Regex.Replace(code, @"\(\s*Nullable\s+(\w+)\s*\)", "(int? $1)");

            return code;
        }

        /// <summary>
        /// Fix: The type or namespace name 'Global' could not be found
        /// Remove Global. prefix or replace with proper namespace
        /// </summary>
        private static string FixGlobalNamespace(string code)
        {
            // Remove Global.CoreModel → CoreModel
            code = Regex.Replace(code, @"\bGlobal\.(\w+)", "$1");

            // Remove global::CoreModel.My.MySettings → My.MySettings (keep global::System)
            code = Regex.Replace(code, @"\bglobal::CoreModel\.My\.", "My.");

            // Remove global::CoreModel.Value → Value (inheritance)
            code = Regex.Replace(code, @"\bglobal::CoreModel\.(\w+)", "$1");

            // Remove remaining CoreModel. prefix in inheritance (: CoreModel.Value → : Value)
            code = Regex.Replace(code, @":\s*CoreModel\.(\w+)", ": $1");

            // Remove remaining global:: (but keep global::System)
            code = Regex.Replace(code, @"\bglobal::(?!System)(\w+)", "$1");

            return code;
        }

        /// <summary>
        /// Fix: Using the generic type 'Dictionary<TKey, TValue>' requires 2 type arguments
        /// Add default type arguments to Dictionary
        /// </summary>
        private static string FixDictionaryWithoutTypeArgs(string code)
        {
            // Dictionary without type args → Dictionary<string, object>
            code = Regex.Replace(code, @"\bDictionary\s+(\w+)\s*=\s*new\s+Dictionary\s*\(\)",
                "Dictionary<string, object> $1 = new Dictionary<string, object>()");

            // Fix: Constructor parameter Dictionary inSettings → Dictionary<string, string> inSettings
            code = Regex.Replace(code, @"\(Dictionary\s+(\w+)\)", "(Dictionary<string, string> $1)");

            return code;
        }

        /// <summary>
        /// Fix: CS0109 - The member does not hide an accessible member. The new keyword is not required.
        /// Remove unnecessary 'new' keywords from property/method declarations
        /// </summary>
        private static string RemoveUnnecessaryNewKeywords(string code)
        {
            // Remove 'new' from public properties that don't actually hide base members
            // This is a heuristic - may need refinement based on actual inheritance
            code = Regex.Replace(code,
                @"public\s+new\s+(\w+(?:<[^>]+>)?)\s+Item\s*\(",
                "public $1 Item(");

            return code;
        }

        /// <summary>
        /// Fix: My namespace references from VB.NET
        /// Replace VB's My namespace with equivalent C# code
        /// </summary>
        private static string FixMyNamespaceReferences(string code, string fileName)
        {
            // Skip fixing My Project files themselves
            if (fileName.Contains("My Project"))
                return code;

            // My.Settings → Properties.Settings.Default
            code = Regex.Replace(code, @"\bMy\.Settings\b", "Properties.Settings.Default");

            // My.Resources → Properties.Resources
            code = Regex.Replace(code, @"\bMy\.Resources\b", "Properties.Resources");

            // My.Application → System.Windows.Forms.Application (if using WinForms)
            code = Regex.Replace(code, @"\bMy\.Application\b", "System.Windows.Forms.Application");

            return code;
        }

        /// <summary>
        /// Ensure Microsoft.VisualBasic using directive is present if VB functions are used
        /// </summary>
        private static string EnsureVisualBasicImport(string code)
        {
            // Check if code uses VB-specific functions
            var vbFunctions = new[] { "IsNothing", "Split", "Left", "Right", "Len", "Mid", "InStr", "Trim", "RGB", "vbCrLf", "vbCr", "vbLf" };
            bool usesVbFunctions = vbFunctions.Any(func => Regex.IsMatch(code, $@"\b{func}\b"));

            // If uses VB functions but doesn't have the static imports, add them
            if (usesVbFunctions && !code.Contains("using static Microsoft.VisualBasic.Strings;"))
            {
                // Add after other using statements
                var match = Regex.Match(code, @"(using\s+[^;]+;\s*)+", RegexOptions.Multiline);
                if (match.Success)
                {
                    int insertPos = match.Index + match.Length;
                    code = code.Insert(insertPos, "using static Microsoft.VisualBasic.Strings;\nusing static Microsoft.VisualBasic.Information;\nusing static Microsoft.VisualBasic.Interaction;\n");
                }
                else
                {
                    // No existing usings, add at top
                    code = "using static Microsoft.VisualBasic.Strings;\nusing static Microsoft.VisualBasic.Information;\nusing static Microsoft.VisualBasic.Interaction;\n\n" + code;
                }
            }

            return code;
        }

        /// <summary>
        /// Create an enhanced C# project file with lessons learned
        /// </summary>
        public static string CreateEnhancedCsProjFile(string projectName, string targetFramework = "net472")
        {
            var csproj = new StringBuilder();

            csproj.AppendLine("<Project Sdk=\"Microsoft.NET.Sdk\">");
            csproj.AppendLine();
            csproj.AppendLine("  <PropertyGroup>");
            csproj.AppendLine($"    <TargetFramework>{targetFramework}</TargetFramework>");
            csproj.AppendLine($"    <RootNamespace>{projectName}</RootNamespace>");
            csproj.AppendLine($"    <AssemblyName>{projectName}</AssemblyName>");
            csproj.AppendLine("    <Nullable>enable</Nullable>");
            csproj.AppendLine("    <LangVersion>latest</LangVersion>");
            csproj.AppendLine();
            csproj.AppendLine("    <!-- Disable auto-generated assembly attributes to avoid duplicates -->");
            csproj.AppendLine("    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>");
            csproj.AppendLine();
            csproj.AppendLine("    <!-- Disable warnings for converted code -->");
            csproj.AppendLine("    <NoWarn>$(NoWarn);CS0109;CS0659;CS0108</NoWarn>");
            csproj.AppendLine("  </PropertyGroup>");
            csproj.AppendLine();
            csproj.AppendLine("  <!-- VB.NET compatibility -->");
            csproj.AppendLine("  <ItemGroup>");
            csproj.AppendLine("    <PackageReference Include=\"Microsoft.VisualBasic\" Version=\"10.3.0\" />");
            csproj.AppendLine("  </ItemGroup>");
            csproj.AppendLine();
            csproj.AppendLine("  <!-- Common framework references -->");
            csproj.AppendLine("  <ItemGroup>");
            csproj.AppendLine("    <Reference Include=\"System.ComponentModel.DataAnnotations\" />");
            csproj.AppendLine("  </ItemGroup>");
            csproj.AppendLine();
            csproj.AppendLine("</Project>");

            return csproj.ToString();
        }

        /// <summary>
        /// Generate a conversion report for tracking fixes applied
        /// </summary>
        public static string GenerateFixReport(string originalCode, string fixedCode, string fileName)
        {
            var report = new StringBuilder();
            report.AppendLine($"File: {fileName}");
            report.AppendLine($"Original Length: {originalCode.Length} chars");
            report.AppendLine($"Fixed Length: {fixedCode.Length} chars");
            report.AppendLine();

            // Count fixes applied
            int raiseEventFixes = CountOccurrences(originalCode, "#error Cannot convert RaiseEventStatementSyntax") -
                                  CountOccurrences(fixedCode, "#error Cannot convert RaiseEventStatementSyntax");
            int nullableFixes = CountOccurrences(originalCode, "new Nullable") -
                               CountOccurrences(fixedCode, "new Nullable");
            int globalFixes = CountOccurrences(originalCode, "Global.") -
                             CountOccurrences(fixedCode, "Global.");
            int dictionaryFixes = CountOccurrences(originalCode, "new Dictionary()") -
                                 CountOccurrences(fixedCode, "new Dictionary()");

            if (raiseEventFixes > 0)
                report.AppendLine($"  - Fixed {raiseEventFixes} RaiseEvent statement(s)");
            if (nullableFixes > 0)
                report.AppendLine($"  - Fixed {nullableFixes} Nullable type issue(s)");
            if (globalFixes > 0)
                report.AppendLine($"  - Fixed {globalFixes} Global namespace reference(s)");
            if (dictionaryFixes > 0)
                report.AppendLine($"  - Fixed {dictionaryFixes} Dictionary type argument(s)");

            int totalFixes = raiseEventFixes + nullableFixes + globalFixes + dictionaryFixes;
            if (totalFixes == 0)
                report.AppendLine("  - No automatic fixes needed");

            return report.ToString();
        }

        private static int CountOccurrences(string text, string pattern)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(pattern))
                return 0;

            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) != -1)
            {
                count++;
                index += pattern.Length;
            }
            return count;
        }
    }
}
