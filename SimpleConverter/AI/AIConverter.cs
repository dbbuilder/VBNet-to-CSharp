using System;
using System.Threading.Tasks;

namespace SimpleConverter.AI
{
    /// <summary>
    /// AI-Assisted VB.NET to C# Converter
    /// Orchestrates the 3-phase conversion process:
    /// Phase 1: Scaffolding (structure only)
    /// Phase 2: Logic (method bodies)
    /// Phase 3: Polish (modern C# idioms)
    /// </summary>
    public class AIConverter
    {
        private readonly AnthropicClient _client;
        private readonly ScaffoldingGenerator _scaffoldingGenerator;
        private readonly LogicConverter _logicConverter;
        private readonly CodePolisher _codePolisher;
        private readonly HybridConverter _hybridConverter;

        public AIConverter(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                throw new ArgumentException("API key cannot be null or empty", nameof(apiKey));
            }

            _client = new AnthropicClient(apiKey);
            _scaffoldingGenerator = new ScaffoldingGenerator(_client);
            _logicConverter = new LogicConverter(_client);
            _codePolisher = new CodePolisher(_client);
            _hybridConverter = new HybridConverter(_client);
        }

        /// <summary>
        /// Converts VB.NET code to C# using 3-phase AI-assisted process
        /// </summary>
        public async Task<AIConversionResult> ConvertAsync(string vbCode, string fileName)
        {
            var result = new AIConversionResult { FileName = fileName };

            try
            {
                Console.WriteLine($"[AI] Phase 1: Generating scaffolding for {fileName}...");
                var scaffolding = await _scaffoldingGenerator.GenerateScaffoldingAsync(vbCode, fileName);
                result.Phase1Scaffolding = scaffolding;
                Console.WriteLine($"[AI]   ✓ Scaffolding: {scaffolding.Length} characters");

                Console.WriteLine($"[AI] Phase 2: Converting logic for {fileName}...");
                var withLogic = await _logicConverter.ConvertLogicAsync(vbCode, scaffolding, fileName);
                result.Phase2WithLogic = withLogic;
                Console.WriteLine($"[AI]   ✓ Logic implemented: {withLogic.Length} characters");

                Console.WriteLine($"[AI] Phase 3: Polishing code for {fileName}...");
                var polished = await _codePolisher.PolishCodeAsync(withLogic, fileName);
                result.Phase3Polished = polished;
                result.FinalCode = polished;
                result.Success = true;
                Console.WriteLine($"[AI]   ✓ Code polished: {polished.Length} characters");

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Console.WriteLine($"[AI]   ✗ Error: {ex.Message}");
                return result;
            }
        }

        /// <summary>
        /// Converts VB.NET code to C# using only scaffolding phase (for testing)
        /// </summary>
        public async Task<AIConversionResult> ConvertScaffoldingOnlyAsync(string vbCode, string fileName)
        {
            var result = new AIConversionResult { FileName = fileName };

            try
            {
                Console.WriteLine($"[AI] Generating scaffolding for {fileName}...");
                var scaffolding = await _scaffoldingGenerator.GenerateScaffoldingAsync(vbCode, fileName);
                result.Phase1Scaffolding = scaffolding;
                result.FinalCode = scaffolding;
                result.Success = true;
                Console.WriteLine($"[AI]   ✓ Scaffolding: {scaffolding.Length} characters");

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Console.WriteLine($"[AI]   ✗ Error: {ex.Message}");
                return result;
            }
        }

        /// <summary>
        /// Hybrid conversion: Uses ICSharpCode output as reference for AI improvement
        /// AI learns from ICSharpCode's patterns while fixing errors and modernizing code
        /// </summary>
        public async Task<AIConversionResult> ConvertHybridAsync(string vbCode, string icSharpCodeOutput, string fileName)
        {
            var result = new AIConversionResult { FileName = fileName };

            try
            {
                Console.WriteLine($"[AI] Hybrid conversion for {fileName}...");
                Console.WriteLine($"[AI]   Using ICSharpCode output as reference ({icSharpCodeOutput.Length} chars)");

                var hybridCode = await _hybridConverter.ConvertWithReferenceAsync(vbCode, icSharpCodeOutput, fileName);
                result.Phase1Scaffolding = icSharpCodeOutput; // Store ICSharpCode output for comparison
                result.FinalCode = hybridCode;
                result.Success = true;
                Console.WriteLine($"[AI]   ✓ Hybrid conversion complete: {hybridCode.Length} characters");

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Console.WriteLine($"[AI]   ✗ Error: {ex.Message}");
                return result;
            }
        }
    }

    public class AIConversionResult
    {
        public string FileName { get; set; } = "";
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }

        // Phase outputs (for debugging/analysis)
        public string? Phase1Scaffolding { get; set; }
        public string? Phase2WithLogic { get; set; }
        public string? Phase3Polished { get; set; }

        // Final output
        public string? FinalCode { get; set; }
    }
}
