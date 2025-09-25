using System.Diagnostics;
using System.IO;
using XRechnung.Core;
using XRechnung.Core.Configuration;
using XRechnung.Core.Interfaces;
using XRechnung.Model;

namespace XRechnung.Services
{
    public class ValidationService : IValidationService
    {
        private readonly IXmlValidator _xmlValidator;
        private readonly ISchematronValidator _schematronValidator;
        private readonly ValidationConfiguration _config;

        public ValidationService(
            IXmlValidator xmlValidator, 
            ISchematronValidator schematronValidator,
            ValidationConfiguration config)
        {
            _xmlValidator = xmlValidator ?? throw new ArgumentNullException(nameof(xmlValidator));
            _schematronValidator = schematronValidator ?? throw new ArgumentNullException(nameof(schematronValidator));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public async Task<Result<ValidationResult>> ValidateAsync(string xmlPath)
        {
            if (string.IsNullOrWhiteSpace(xmlPath))
                return Result<ValidationResult>.Failure("XML file path cannot be empty");

            var stopwatch = Stopwatch.StartNew();
            var messages = new List<ValidationMessage>();

            try
            {
                // Step 1: Check well-formedness
                var wellFormedResult = await _xmlValidator.IsWellFormedAsync(xmlPath).ConfigureAwait(false);
                if (!wellFormedResult.IsSuccess)
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = $"❌ {wellFormedResult.Error}"
                    });

                    return CreateValidationResult(xmlPath, XRechnungDocumentType.Unknown, messages, stopwatch.Elapsed, false);
                }

                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Info,
                    Message = "✓ XML is well-formed."
                });

                // Step 2: Determine document type
                var documentTypeResult = await _xmlValidator.GetInvoiceTypeAsync(xmlPath).ConfigureAwait(false);
                if (!documentTypeResult.IsSuccess)
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = $"❌ {documentTypeResult.Error}"
                    });

                    return CreateValidationResult(xmlPath, XRechnungDocumentType.Unknown, messages, stopwatch.Elapsed, false);
                }

                var documentType = documentTypeResult.Value;
                var documentTypeName = documentType switch
                {
                    XRechnungDocumentType.UBL => "UBL (Universal Business Language)",
                    XRechnungDocumentType.CII => "CII (Cross Industry Invoice)",
                    _ => "Unknown"
                };

                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Info,
                    Message = $"📋 Detected document type: {documentTypeName}"
                });

                // Step 3: Get Schematron path
                var xmlValidatorService = (XmlValidator)_xmlValidator;
                var xsltPath = xmlValidatorService.GetSchematronXslPath(documentType);
                
                if (string.IsNullOrEmpty(xsltPath) || !File.Exists(xsltPath))
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = $"❌ Schematron XSLT not found for {documentTypeName}: {xsltPath}"
                    });

                    return CreateValidationResult(xmlPath, documentType, messages, stopwatch.Elapsed, false);
                }

                // Step 4: Run Schematron validation
                var schematronResult = await _schematronValidator.ValidateAsync(xmlPath, xsltPath).ConfigureAwait(false);
                if (!schematronResult.IsSuccess)
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = $"❌ Schematron validation failed: {schematronResult.Error}"
                    });

                    return CreateValidationResult(xmlPath, documentType, messages, stopwatch.Elapsed, false);
                }

                // Add Schematron validation messages
                messages.AddRange(schematronResult.Value);

                // Determine overall validation success
                var hasErrors = messages.Any(m => m.Severity == ValidationSeverity.Error);
                var isValid = !hasErrors;

                return CreateValidationResult(xmlPath, documentType, messages, stopwatch.Elapsed, isValid);
            }
            catch (Exception ex)
            {
                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Error,
                    Message = $"❌ Unexpected error during validation: {ex.Message}"
                });

                return CreateValidationResult(xmlPath, XRechnungDocumentType.Unknown, messages, stopwatch.Elapsed, false);
            }
        }

        private static Result<ValidationResult> CreateValidationResult(
            string xmlPath, 
            XRechnungDocumentType documentType, 
            List<ValidationMessage> messages, 
            TimeSpan validationTime, 
            bool isValid)
        {
            var result = new ValidationResult
            {
                FilePath = xmlPath,
                DocumentType = documentType,
                Messages = messages.AsReadOnly(),
                ValidationTime = validationTime,
                IsValid = isValid,
                ValidatedAt = DateTime.UtcNow
            };

            return Result<ValidationResult>.Success(result);
        }
    }
}
