using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SimpleConverter.AI
{
    /// <summary>
    /// Phase 1: Scaffolding Generator
    /// Generates C# class structure (namespace, class declaration, properties, method signatures)
    /// WITHOUT implementing method bodies.
    /// </summary>
    public class ScaffoldingGenerator
    {
        private readonly AnthropicClient _client;

        public ScaffoldingGenerator(AnthropicClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public async Task<string> GenerateScaffoldingAsync(string vbCode, string fileName)
        {
            var systemPrompt = BuildSystemPrompt();
            var userPrompt = BuildUserPrompt(vbCode, fileName);

            var response = await _client.GenerateCodeAsync(systemPrompt, userPrompt, maxTokens: 4096);

            // Extract C# code from response (remove markdown fences if present)
            var cleanedCode = ExtractCSharpCode(response);

            return cleanedCode;
        }

        private string BuildSystemPrompt()
        {
            return @"You are a VB.NET to C# scaffolding generator. Your ONLY task is to generate the C# class structure WITHOUT implementing method bodies.

RULES:
1. Generate ONLY: namespace, using statements, class declaration, properties, constructors, method signatures
2. For method bodies: Use 'throw new NotImplementedException();' placeholder
3. For property getters/setters: Use auto-properties where possible (get; set;)
4. Convert VB attributes to C# attributes (e.g., <Serializable> → [Serializable])
5. Preserve XML comments from VB as C# XML comments
6. Use modern C# syntax (properties, nullable reference types)
7. Do NOT implement any business logic
8. Do NOT add comments explaining the conversion
9. Output ONLY valid C# code, no explanations

CRITICAL: Your output must compile. The scaffolding phase focuses on structure, not logic.";
        }

        private string BuildUserPrompt(string vbCode, string fileName)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Convert this VB.NET file to C# scaffolding ONLY (structure, no logic):");
            sb.AppendLine();
            sb.AppendLine($"File: {fileName}");
            sb.AppendLine();
            sb.AppendLine("```vb");
            sb.AppendLine(vbCode);
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("Generate C# scaffolding with:");
            sb.AppendLine("- Namespace and using statements");
            sb.AppendLine("- Class declaration with attributes");
            sb.AppendLine("- All properties as auto-properties");
            sb.AppendLine("- All constructors with parameter lists (throw NotImplementedException)");
            sb.AppendLine("- All method signatures (throw NotImplementedException)");
            sb.AppendLine();
            sb.AppendLine("Output ONLY the C# code, nothing else.");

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

            // If no code block found, return the whole response (assume it's already clean)
            return response.Trim();
        }
    }
}
