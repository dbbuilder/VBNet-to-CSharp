using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SimpleConverter.AI
{
    /// <summary>
    /// Phase 3: Code Polisher
    /// Polishes converted C# code to use modern C# idioms and patterns.
    /// Final cleanup and optimization pass.
    /// </summary>
    public class CodePolisher
    {
        private readonly AnthropicClient _client;

        public CodePolisher(AnthropicClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public async Task<string> PolishCodeAsync(string convertedCode, string fileName)
        {
            var systemPrompt = BuildSystemPrompt();
            var userPrompt = BuildUserPrompt(convertedCode, fileName);

            var response = await _client.GenerateCodeAsync(systemPrompt, userPrompt, maxTokens: 4096);

            // Extract C# code from response
            var cleanedCode = ExtractCSharpCode(response);

            return cleanedCode;
        }

        private string BuildSystemPrompt()
        {
            return @"You are a C# code polisher. Your task is to improve converted C# code using modern C# idioms and best practices.

RULES:
1. Apply modern C# patterns:
   - Use expression-bodied members where appropriate
   - Use pattern matching where it simplifies code
   - Use null-coalescing operators (??, ??=)
   - Use string interpolation instead of concatenation
   - Use collection initializers where appropriate
   - Use var for obvious types
   - Use target-typed new() expressions (C# 9+)
2. Simplify logic without changing behavior:
   - Remove unnecessary variables
   - Combine statements where it improves readability
   - Use LINQ where it makes code clearer
3. Improve naming if VB conventions leaked through:
   - PascalCase for public members
   - camelCase for local variables
   - Remove 'e' prefix from exception parameters if present
4. Add necessary using statements at the top
5. Ensure proper indentation and formatting
6. Do NOT change:
   - Class names, method signatures, or public API
   - Core logic or behavior
   - Namespace
7. Output ONLY valid C# code, no explanations

CRITICAL: The output must compile and behave identically to the input.";
        }

        private string BuildUserPrompt(string convertedCode, string fileName)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Polish this C# code using modern C# idioms and best practices:");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            sb.AppendLine(convertedCode);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("IMPROVEMENTS TO MAKE:");
            sb.AppendLine("1. Use modern C# syntax (expression-bodied members, pattern matching, etc.)");
            sb.AppendLine("2. Apply null-coalescing operators and string interpolation");
            sb.AppendLine("3. Simplify logic without changing behavior");
            sb.AppendLine("4. Ensure proper formatting and using statements");
            sb.AppendLine("5. Keep the same class name, signatures, and public API");
            sb.AppendLine();
            sb.AppendLine("Output ONLY the polished C# code, nothing else.");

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
