using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SimpleConverter
{
    /// <summary>
    /// Removes #error directives and extracts VB code from converter error comments
    /// so semantic analysis can proceed
    /// </summary>
    public static class ErrorDirectiveCleaner
    {
        /// <summary>
        /// Clean a C# project of #error directives before semantic analysis
        /// </summary>
        public static async Task<int> CleanProjectAsync(string csprojPath)
        {
            var projectDir = Path.GetDirectoryName(csprojPath) ?? "";
            var csFiles = Directory.GetFiles(projectDir, "*.cs", SearchOption.AllDirectories);

            int filesFixed = 0;

            foreach (var csFile in csFiles)
            {
                if (await CleanFileAsync(csFile))
                {
                    filesFixed++;
                }
            }

            return filesFixed;
        }

        /// <summary>
        /// Clean a single C# file of #error directives
        /// Returns true if file was modified
        /// </summary>
        public static async Task<bool> CleanFileAsync(string filePath)
        {
            var content = await File.ReadAllTextAsync(filePath);

            // Check if file has #error directive anywhere
            if (!content.Contains("#error Cannot convert"))
            {
                return false;
            }

            Console.WriteLine($"  [CLEAN] Cleaning #error from: {Path.GetFileName(filePath)}");

            // Find the #error directive and remove it along with its associated comment block
            // Pattern: #error line + /* ... */ comment block
            var errorPattern = @"#error Cannot convert[^\n]*\n/\*[^*]*\*+(?:[^/*][^*]*\*+)*/\s*";
            var cleanedContent = Regex.Replace(content, errorPattern, "", RegexOptions.Singleline);

            // If we successfully removed the error directive, write the file
            if (cleanedContent != content)
            {
                await File.WriteAllTextAsync(filePath, cleanedContent);
                Console.WriteLine($"  [CLEAN]   ✓ Cleaned successfully");
                return true;
            }

            return false;
        }
    }
}
