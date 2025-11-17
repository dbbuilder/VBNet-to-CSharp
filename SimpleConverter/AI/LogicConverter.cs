using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SimpleConverter.AI
{
    /// <summary>
    /// Phase 2: Logic Converter
    /// Implements method bodies by converting VB logic to C# method-by-method.
    /// Works with scaffolding from Phase 1.
    /// </summary>
    public class LogicConverter
    {
        private readonly AnthropicClient _client;

        public LogicConverter(AnthropicClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public async Task<string> ConvertLogicAsync(string vbCode, string scaffoldedCode, string fileName)
        {
            var systemPrompt = BuildSystemPrompt();
            var userPrompt = BuildUserPrompt(vbCode, scaffoldedCode, fileName);

            var response = await _client.GenerateCodeAsync(systemPrompt, userPrompt, maxTokens: 4096);

            // Extract C# code from response
            var cleanedCode = ExtractCSharpCode(response);

            return cleanedCode;
        }

        private string BuildSystemPrompt()
        {
            return @"You are a VB.NET to C# logic converter. Your task is to implement method bodies in an existing C# scaffolding.

RULES:
1. Take the C# scaffolding (which has 'throw new NotImplementedException()' placeholders)
2. Look at the VB.NET source code for the actual logic
3. Convert ONLY the method bodies from VB to C#
4. Preserve the exact class structure, properties, and method signatures from the scaffolding
5. Convert VB syntax to C#:
   - Me → this
   - MyBase → base
   - ByVal/ByRef parameters → standard C# parameters
   - VB property syntax → C# property syntax
   - VB collection syntax → C# collection syntax
   - Now → DateTime.Now
   - IsNothing → == null
   - String concatenation & → +
6. Add parentheses to method calls (VB: GetFileName → C#: GetFileName())
7. Use modern C# patterns where appropriate
8. Do NOT change class name, namespace, or member signatures
9. Output ONLY valid C# code, no explanations

CRITICAL: The output must compile. Focus on accurate logic conversion.";
        }

        private string BuildUserPrompt(string vbCode, string scaffoldedCode, string fileName)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Implement the method bodies in this C# scaffolding using logic from the VB.NET source:");
            sb.AppendLine();
            sb.AppendLine("=== VB.NET SOURCE (for reference) ===");
            sb.AppendLine("```vb");
            sb.AppendLine(vbCode);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("=== C# SCAFFOLDING (to be completed) ===");
            sb.AppendLine("```csharp");
            sb.AppendLine(scaffoldedCode);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("TASK:");
            sb.AppendLine("1. Replace ALL 'throw new NotImplementedException()' with actual VB logic converted to C#");
            sb.AppendLine("2. Keep the exact same class structure and signatures");
            sb.AppendLine("3. Convert VB syntax to C# (Me→this, MyBase→base, Now→DateTime.Now, etc.)");
            sb.AppendLine("4. Add parentheses to method calls");
            sb.AppendLine();
            sb.AppendLine("Output ONLY the complete C# code with logic implemented, nothing else.");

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
