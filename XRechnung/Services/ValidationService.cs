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
                //  Check well-formedness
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

                //  Determine document type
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

                var xmlValidatorService = (XmlValidator)_xmlValidator;

                //  Run Schematron validation (compile and validate all .sch files)
                var schematronPaths = xmlValidatorService.GetSchematronPaths(documentType);
                var schematronToolsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _config.SchematronToolsPath);
                var allValidationsPassed = true;

                foreach (var schematronPath in schematronPaths)
                {
                    if (!File.Exists(schematronPath))
                    {
                        messages.Add(new ValidationMessage
                        {
                            Severity = ValidationSeverity.Warning,
                            Message = $"⚠ Schematron file not found: {schematronPath}"
                        });
                        continue;
                    }

                    string? tempXsltPath = null;

                    try
                    {
                        // Compile .sch → .xslt
                        tempXsltPath = Path.Combine(Path.GetTempPath(), $"{Path.GetFileNameWithoutExtension(schematronPath)}_{Guid.NewGuid():N}.xslt");
                        var xsltPath = SchematronCompiler.Compile(schematronPath, schematronToolsDir, tempXsltPath);

                        // Validate using compiled XSLT
                        var schematronResult = await _schematronValidator.ValidateAsync(xmlPath, xsltPath).ConfigureAwait(false);
                        if (schematronResult.IsSuccess)
                        {
                            messages.AddRange(schematronResult.Value);

                            // Check if any validation errors were found
                            var hasValidationErrors = schematronResult.Value.Any(m => m.Severity == ValidationSeverity.Error);
                            if (hasValidationErrors)
                                allValidationsPassed = false;
                        }
                        else
                        {
                            messages.Add(new ValidationMessage
                            {
                                Severity = ValidationSeverity.Error,
                                Message = $"❌ Schematron validation failed ({Path.GetFileName(schematronPath)}): {schematronResult.Error}"
                            });
                            allValidationsPassed = false;
                        }
                    }
                    catch (Exception ex)
                    {
                        messages.Add(new ValidationMessage
                        {
                            Severity = ValidationSeverity.Error,
                            Message = $"❌ Schematron compilation/validation failed ({Path.GetFileName(schematronPath)}): {ex.Message}"
                        });
                        allValidationsPassed = false;
                    }
                    finally
                    {
                        // Always cleanup temporary XSLT file
                        if (tempXsltPath != null)
                        {
                            try { if (File.Exists(tempXsltPath)) File.Delete(tempXsltPath); } catch { }
                        }
                    }
                }

                //  Determine overall validation result
                bool isValid = allValidationsPassed;

                // Add final summary message
                if (isValid)
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Info,
                        Message = "✓ All Schematron validations passed successfully."
                    });
                }
                else
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Error,
                        Message = "❌ Validation failed - see errors above."
                    });
                }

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
