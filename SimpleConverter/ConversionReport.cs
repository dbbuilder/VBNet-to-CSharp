using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SimpleConverter
{
    /// <summary>
    /// Tracks conversion statistics and fixes applied
    /// </summary>
    public class ConversionReport
    {
        public int FilesConverted { get; set; }
        public int FilesFailed { get; set; }
        public int FilesConvertedWithAI { get; set; }
        public Dictionary<string, int> FixesApplied { get; set; } = new Dictionary<string, int>();
        public List<string> Errors { get; set; } = new List<string>();
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public void RecordFix(string fixName)
        {
            if (!FixesApplied.ContainsKey(fixName))
                FixesApplied[fixName] = 0;
            FixesApplied[fixName]++;
        }

        public void RecordError(string fileName, string error)
        {
            Errors.Add($"{fileName}: {error}");
        }

        public string GenerateSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("\n========================================");
            sb.AppendLine("     CONVERSION SUMMARY");
            sb.AppendLine("========================================");
            sb.AppendLine($"Files Converted: {FilesConverted}");
            if (FilesConvertedWithAI > 0)
            {
                sb.AppendLine($"  ├─ AI-Assisted: {FilesConvertedWithAI}");
                sb.AppendLine($"  └─ Standard: {FilesConverted - FilesConvertedWithAI}");
            }
            sb.AppendLine($"Files Failed: {FilesFailed}");
            sb.AppendLine($"Duration: {(EndTime - StartTime).TotalSeconds:F1}s");

            if (FixesApplied.Any())
            {
                sb.AppendLine("\nAuto-Fixes Applied:");
                foreach (var fix in FixesApplied.OrderByDescending(x => x.Value))
                {
                    sb.AppendLine($"  • {fix.Key}: {fix.Value} occurrences");
                }
            }

            if (Errors.Any())
            {
                sb.AppendLine($"\nConversion Errors: {Errors.Count}");
                foreach (var error in Errors.Take(10))
                {
                    sb.AppendLine($"  ✗ {error}");
                }
                if (Errors.Count > 10)
                {
                    sb.AppendLine($"  ... and {Errors.Count - 10} more");
                }
            }

            sb.AppendLine("========================================\n");
            return sb.ToString();
        }
    }
}
