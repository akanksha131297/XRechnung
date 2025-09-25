using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace XRechnung.Model
{
    public enum ValidationSeverity
    {
        Info,
        Warning,
        Error
    }
    public class ValidationMessage
    {
        public ValidationSeverity Severity { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? LineNumber { get; set; }
        public string? XPath { get; set; }
        public string? RuleId { get; set; }
        public string? Context { get; set; }
    }

    public enum XRechnungDocumentType
    {
        Unknown,
        CII,    // CrossIndustryInvoice
        UBL     // Universal Business Language
    }

    public class ValidationResult
    {
        public string FilePath { get; set; } = string.Empty;
        public XRechnungDocumentType DocumentType { get; set; }
        public bool IsValid { get; set; }
        public IReadOnlyList<ValidationMessage> Messages { get; set; } = new List<ValidationMessage>();
        public int ErrorCount => Messages.Count(m => m.Severity == ValidationSeverity.Error);
        public int WarningCount => Messages.Count(m => m.Severity == ValidationSeverity.Warning);
        public int InfoCount => Messages.Count(m => m.Severity == ValidationSeverity.Info);
        public TimeSpan ValidationTime { get; set; }
        public bool HasErrors => ErrorCount > 0;
        public DateTime ValidatedAt { get; set; } = DateTime.UtcNow;
    }
}
