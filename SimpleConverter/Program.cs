using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using ICSharpCode.CodeConverter.CSharp;
using ICSharpCode.CodeConverter.Common;
using SimpleConverter.AI;

namespace SimpleConverter
{
    class Program
    {
        static async Task<int> Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: SimpleConverter <input-vbproj-path> <output-directory> [--semantic] [--ai]");
                Console.WriteLine("  --semantic: Apply Roslyn-based semantic fixes after conversion (recommended)");
                Console.WriteLine("  --ai: Use hybrid AI conversion - AI improves/validates ALL ICSharpCode output");
                Console.WriteLine("       Hybrid mode: AI learns from ICSharpCode patterns, fixes errors, modernizes code");
                Console.WriteLine("       (requires ANTHROPIC_API_KEY environment variable)");
                return 1;
            }

            string vbprojPath = args[0];
            string outputDir = args[1];
            bool enableSemanticFixes = args.Contains("--semantic");
            bool enableAIFallback = args.Contains("--ai");

            if (!File.Exists(vbprojPath))
            {
                Console.Error.WriteLine($"Error: Project file not found: {vbprojPath}");
                return 1;
            }

            Console.WriteLine($"Converting {vbprojPath}...");
            Console.WriteLine($"Output directory: {outputDir}");
            if (enableSemanticFixes)
            {
                Console.WriteLine("Semantic fixes: ENABLED");
            }
            if (enableAIFallback)
            {
                Console.WriteLine("Hybrid AI mode: ENABLED");
                Console.WriteLine("  → AI will improve/validate ALL conversions using ICSharpCode as reference");
            }

            try
            {
                await ConvertProjectAsync(vbprojPath, outputDir, enableSemanticFixes, enableAIFallback);
                Console.WriteLine("Conversion completed successfully!");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error during conversion: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                return 1;
            }
        }

        static async Task ConvertProjectAsync(string vbprojPath, string outputDir, bool enableSemanticFixes, bool enableAIFallback)
        {
            var report = new ConversionReport { StartTime = DateTime.Now };

            // Initialize AI converter if needed
            AIConverter? aiConverter = null;
            if (enableAIFallback)
            {
                var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
                if (string.IsNullOrEmpty(apiKey))
                {
                    Console.WriteLine("Warning: --ai flag specified but ANTHROPIC_API_KEY environment variable not set");
                    Console.WriteLine("AI fallback will be disabled.");
                    enableAIFallback = false;
                }
                else
                {
                    aiConverter = new AIConverter(apiKey);
                    Console.WriteLine("[AI] AI converter initialized");
                }
            }

            // Create output directory
            Directory.CreateDirectory(outputDir);

            // Parse .vbproj to get source files
            var projectDir = Path.GetDirectoryName(vbprojPath) ?? "";
            var projectName = Path.GetFileNameWithoutExtension(vbprojPath);
            var vbFiles = GetSourceFilesFromProject(vbprojPath);

            Console.WriteLine($"Found {vbFiles.Count} VB files to convert");

            // Convert each file individually using text-based conversion
            int converted = 0;
            int failed = 0;

            var conversionOptions = new TextConversionOptions(Array.Empty<Microsoft.CodeAnalysis.PortableExecutableReference>());

            foreach (var vbFile in vbFiles)
            {
                // Normalize path separators (VB projects may use backslashes)
                var normalizedPath = vbFile.Replace('\\', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(projectDir, normalizedPath);
                if (!File.Exists(fullPath))
                {
                    Console.WriteLine($"Warning: File not found: {fullPath}");
                    failed++;
                    continue;
                }

                try
                {
                    Console.WriteLine($"Converting: {vbFile}");

                    var vbCode = await File.ReadAllTextAsync(fullPath);

                    // Use ICSharpCode's text-based conversion
                    var result = await ProjectConversion.ConvertTextAsync<VBToCSConversion>(
                        vbCode,
                        conversionOptions,
                        cancellationToken: CancellationToken.None
                    );

                    if (result.Success)
                    {
                        // Debug: Check what converter actually produced
                        var codeLength = (result.ConvertedCode ?? "").Length;
                        var hasError = (result.ConvertedCode ?? "").Contains("#error");

                        // Preserve directory structure from VB file
                        var relativeVbPath = Path.GetRelativePath(projectDir, fullPath);
                        var csRelativePath = Path.ChangeExtension(relativeVbPath, ".cs");
                        var outputPath = Path.Combine(outputDir, csRelativePath);

                        // Create subdirectories if needed
                        var outputSubdir = Path.GetDirectoryName(outputPath);
                        if (!string.IsNullOrEmpty(outputSubdir))
                        {
                            Directory.CreateDirectory(outputSubdir);
                        }

                        // Apply post-conversion fixes (Phase 1: Regex-based)
                        var originalCode = result.ConvertedCode ?? "";
                        var fixedCode = PostConversionFixer.ApplyAllFixes(originalCode, vbFile, report);

                        // Hybrid AI Pipeline: Always use AI to improve/validate ICSharpCode output
                        bool usedAI = false;
                        if (enableAIFallback && aiConverter != null)
                        {
                            Console.WriteLine($"  → Running hybrid AI conversion...");
                            try
                            {
                                // Use hybrid converter: AI learns from ICSharpCode, fixes errors, modernizes
                                var aiResult = await aiConverter.ConvertHybridAsync(vbCode, fixedCode, vbFile);
                                if (aiResult.Success && !string.IsNullOrEmpty(aiResult.FinalCode))
                                {
                                    fixedCode = aiResult.FinalCode;
                                    usedAI = true;
                                    report.FilesConvertedWithAI++;
                                }
                                else
                                {
                                    Console.WriteLine($"  ⚠ AI hybrid conversion failed, using ICSharpCode output: {aiResult.ErrorMessage}");
                                }
                            }
                            catch (Exception aiEx)
                            {
                                Console.WriteLine($"  ⚠ AI hybrid error, using ICSharpCode output: {aiEx.Message}");
                            }
                        }

                        await File.WriteAllTextAsync(outputPath, fixedCode);
                        Console.WriteLine($"  ✓ Converted: {csRelativePath}{(usedAI ? " [Hybrid AI]" : "")}");
                        converted++;
                        report.FilesConverted++;
                    }
                    else
                    {
                        Console.WriteLine($"  ✗ Failed: {string.Join(", ", result.Exceptions)}");
                        report.RecordError(vbFile, string.Join(", ", result.Exceptions));
                        failed++;
                        report.FilesFailed++;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ✗ Failed: {ex.Message}");
                    report.RecordError(vbFile, ex.Message);
                    failed++;
                    report.FilesFailed++;
                }
            }

            // Create .csproj file for the converted project
            var csprojPath = Path.Combine(outputDir, $"{projectName}.csproj");
            await CreateCSharpProjectFileAsync(csprojPath, projectName);
            Console.WriteLine($"\nCreated C# project file: {csprojPath}");

            // Apply semantic fixes (Phase 2: Roslyn-based)
            if (enableSemanticFixes && converted > 0)
            {
                Console.WriteLine("\n=== Phase 2: Applying Semantic Fixes ===");
                try
                {
                    var semanticFixer = new SemanticPostFixer(report);
                    var semanticFixesApplied = await semanticFixer.ApplySemanticFixesAsync(csprojPath);

                    if (semanticFixesApplied)
                    {
                        Console.WriteLine("Semantic fixes completed successfully!");
                    }
                    else
                    {
                        Console.WriteLine("No semantic fixes were needed.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning: Semantic fixing encountered issues: {ex.Message}");
                    // Don't fail the entire conversion if semantic fixes fail
                }
            }

            report.EndTime = DateTime.Now;
            Console.WriteLine("\n" + report.GenerateSummary());
        }

        static async Task CreateCSharpProjectFileAsync(string csprojPath, string projectName)
        {
            var csprojContent = $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <RootNamespace>{projectName}</RootNamespace>
    <AssemblyName>{projectName}</AssemblyName>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <NoWarn>$(NoWarn);CS0109;CS0659;CS0108</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include=""Microsoft.VisualBasic"" Version=""10.3.0"" />
  </ItemGroup>
</Project>";

            await File.WriteAllTextAsync(csprojPath, csprojContent);
        }

        static List<string> GetSourceFilesFromProject(string vbprojPath)
        {
            var files = new List<string>();
            var projectDir = Path.GetDirectoryName(vbprojPath) ?? "";

            try
            {
                var doc = XDocument.Load(vbprojPath);
                var ns = doc.Root?.Name.Namespace ?? XNamespace.None;

                // Find all <Compile Include="..." /> elements
                var compileElements = doc.Descendants(ns + "Compile");
                foreach (var element in compileElements)
                {
                    var include = element.Attribute("Include")?.Value;
                    if (!string.IsNullOrEmpty(include) && include.EndsWith(".vb", StringComparison.OrdinalIgnoreCase))
                    {
                        files.Add(include);
                    }
                }

                // If no Compile elements, try to find all .vb files in directory
                if (files.Count == 0)
                {
                    Console.WriteLine("No <Compile> elements found, scanning directory for .vb files...");
                    files.AddRange(
                        Directory.GetFiles(projectDir, "*.vb", SearchOption.AllDirectories)
                            .Select(f => Path.GetRelativePath(projectDir, f))
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not parse project file: {ex.Message}");
                Console.WriteLine("Scanning directory for .vb files...");

                files.AddRange(
                    Directory.GetFiles(projectDir, "*.vb", SearchOption.AllDirectories)
                        .Select(f => Path.GetRelativePath(projectDir, f))
                );
            }

            return files;
        }
    }
}
