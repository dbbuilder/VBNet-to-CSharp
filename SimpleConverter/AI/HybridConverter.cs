using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SimpleConverter.AI
{
    /// <summary>
    /// Hybrid Converter: Uses ICSharpCode output as reference for AI conversion
    /// Strategy: AI learns from ICSharpCode's successful patterns while fixing errors
    /// </summary>
    public class HybridConverter
    {
        private readonly AnthropicClient _client;

        public HybridConverter(AnthropicClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>
        /// Converts VB to C# using ICSharpCode output as reference context
        /// AI can learn from good patterns and fix/replace problematic sections
        /// </summary>
        public async Task<string> ConvertWithReferenceAsync(string vbCode, string icSharpCodeOutput, string fileName)
        {
            var systemPrompt = BuildSystemPrompt();
            var userPrompt = BuildUserPrompt(vbCode, icSharpCodeOutput, fileName);

            var response = await _client.GenerateCodeAsync(systemPrompt, userPrompt, maxTokens: 4096);

            // Extract C# code from response
            var cleanedCode = ExtractCSharpCode(response);

            return cleanedCode;
        }

        private string BuildSystemPrompt()
        {
            return @"You are a hybrid VB.NET to C# converter using AI + traditional converter output.

STRATEGY:
You have TWO inputs:
1. Original VB.NET source code
2. ICSharpCode converter output (may contain #error directives or suboptimal code)

YOUR TASK:
- LEARN from ICSharpCode's successful patterns (correct signatures, property conversions, etc.)
- FIX any #error directives or compilation issues
- IMPROVE code quality using modern C# idioms
- PRESERVE working logic from ICSharpCode where it's correct
- OUTPUT a complete, compilable C# file

RULES:
1. Analyze ICSharpCode output to identify:
   - ✓ Correct class structure, method signatures, properties
   - ✓ Successful namespace and using statements
   - ✗ #error directives that need fixing
   - ✗ Suboptimal patterns that can be modernized
2. Keep what works from ICSharpCode (don't reinvent the wheel)
3. Fix compilation errors (#error directives, missing implementations)
4. Apply modern C# patterns:
   - Expression-bodied members where appropriate
   - Pattern matching
   - Null-coalescing operators (??, ??=)
   - String interpolation
   - Target-typed new() expressions
5. Convert VB-specific syntax:
   - Me → this
   - MyBase → base
   - Now → DateTime.Now
   - IsNothing → == null
   - String concatenation & → +
6. Add parentheses to method calls (VB: Method → C#: Method())
7. Output ONLY valid C# code, no explanations

CRITICAL: The output must compile. You have both VB source and ICSharpCode reference - use both wisely.";
        }

        private string BuildUserPrompt(string vbCode, string icSharpCodeOutput, string fileName)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Convert VB.NET to C# using the ICSharpCode reference output:");
            sb.AppendLine();
            sb.AppendLine("=== ORIGINAL VB.NET SOURCE ===" );
            sb.AppendLine("```vb");
            sb.AppendLine(vbCode);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("=== ICSHARPCODE REFERENCE OUTPUT (may have errors) ===");
            sb.AppendLine("```csharp");
            sb.AppendLine(icSharpCodeOutput);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("ANALYSIS:");
            sb.AppendLine("1. Identify what ICSharpCode got RIGHT (keep these patterns)");
            sb.AppendLine("2. Identify what needs FIXING (#error directives, incorrect logic)");
            sb.AppendLine("3. Apply modern C# idioms to improve code quality");
            sb.AppendLine();
            sb.AppendLine("OUTPUT:");
            sb.AppendLine("Complete, compilable C# code combining:");
            sb.AppendLine("- Best patterns from ICSharpCode reference");
            sb.AppendLine("- Accurate VB→C# logic conversion");
            sb.AppendLine("- Modern C# syntax improvements");
            sb.AppendLine();
            sb.AppendLine("Output ONLY the final C# code, nothing else.");

            return sb.ToString();
        }

        private string ExtractCSharpCode(string response)
        {
            // Remove markdown code fences if present
            var codeBlockPattern = @"```(?:csharp|cs|c#)?\s*\n(.*?)\n```";
            var match = Regex.Match(response, codeBlockPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            // If no code block found, return the whole response
            return response.Trim();
        }
    }
}
