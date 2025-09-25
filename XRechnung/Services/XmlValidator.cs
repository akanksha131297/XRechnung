using System.IO;
using System.Xml;
using XRechnung.Core;
using XRechnung.Core.Configuration;
using XRechnung.Core.Interfaces;
using XRechnung.Model;

namespace XRechnung.Services
{
    public class XmlValidator : IXmlValidator
    {
        private readonly ValidationConfiguration _config;

        public XmlValidator(ValidationConfiguration config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public async Task<Result<bool>> IsWellFormedAsync(string xmlPath)
        {
            if (string.IsNullOrWhiteSpace(xmlPath))
                return Result<bool>.Failure("XML file path cannot be empty");

            if (!File.Exists(xmlPath))
                return Result<bool>.Failure($"XML file not found: {xmlPath}");

            try
            {
                var fileInfo = new FileInfo(xmlPath);
                if (fileInfo.Length > _config.MaxFileSizeBytes)
                    return Result<bool>.Failure($"File size ({fileInfo.Length:N0} bytes) exceeds maximum allowed size ({_config.MaxFileSizeBytes:N0} bytes)");

                var settings = new XmlReaderSettings
                {
                    CheckCharacters = true,
                    ConformanceLevel = ConformanceLevel.Document,
                    DtdProcessing = DtdProcessing.Ignore,
                    ValidationType = ValidationType.None,
                    Async = true
                };

                using var reader = XmlReader.Create(xmlPath, settings);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    // Just reading through to check well-formedness
                }

                return Result<bool>.Success(true);
            }
            catch (XmlException ex)
            {
                return Result<bool>.Failure($"XML is not well-formed: {ex.Message}");
            }
            catch (IOException ex)
            {
                return Result<bool>.Failure($"Error reading file: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                return Result<bool>.Failure($"Access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Unexpected error validating XML: {ex.Message}");
            }
        }

        public async Task<Result<XRechnungDocumentType>> GetInvoiceTypeAsync(string xmlPath)
        {
            if (string.IsNullOrWhiteSpace(xmlPath))
                return Result<XRechnungDocumentType>.Failure("XML file path cannot be empty");

            if (!File.Exists(xmlPath))
                return Result<XRechnungDocumentType>.Failure($"XML file not found: {xmlPath}");

            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    ValidationType = ValidationType.None,
                    Async = true
                };

                using var reader = XmlReader.Create(xmlPath, settings);
                await reader.MoveToContentAsync().ConfigureAwait(false);

                var rootElementName = reader.LocalName;
                
                return rootElementName switch
                {
                    "Invoice" => Result<XRechnungDocumentType>.Success(XRechnungDocumentType.UBL),
                    "CrossIndustryInvoice" => Result<XRechnungDocumentType>.Success(XRechnungDocumentType.CII),
                    _ => Result<XRechnungDocumentType>.Failure($"Unknown root element: {rootElementName}. Expected 'Invoice' (UBL) or 'CrossIndustryInvoice' (CII)")
                };
            }
            catch (XmlException ex)
            {
                return Result<XRechnungDocumentType>.Failure($"Error parsing XML: {ex.Message}");
            }
            catch (IOException ex)
            {
                return Result<XRechnungDocumentType>.Failure($"Error reading file: {ex.Message}");
            }
            catch (Exception ex)
            {
                return Result<XRechnungDocumentType>.Failure($"Unexpected error determining invoice type: {ex.Message}");
            }
        }

        public string GetSchematronXslPath(XRechnungDocumentType documentType)
        {
            var basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _config.SchematronBasePath);
            
            return documentType switch
            {
                XRechnungDocumentType.UBL => Path.Combine(basePath, _config.UblSchematronPath),
                XRechnungDocumentType.CII => Path.Combine(basePath, _config.CiiSchematronPath),
                _ => string.Empty
            };
        }
    }
}
