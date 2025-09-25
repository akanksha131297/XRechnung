using Saxon.Api;
using System.Collections.Concurrent;
using System.IO;
using System.Xml;
using XRechnung.Core;
using XRechnung.Core.Configuration;
using XRechnung.Core.Interfaces;
using XRechnung.Model;

namespace XRechnung.Services
{
    public class SchematronValidator : ISchematronValidator, IDisposable
    {
        private readonly ValidationConfiguration _config;
        private readonly Processor _processor;
        private readonly ConcurrentDictionary<string, XsltExecutable> _compiledXsltCache;
        private bool _disposed = false;

        public SchematronValidator(ValidationConfiguration config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _processor = new Processor();
            _compiledXsltCache = new ConcurrentDictionary<string, XsltExecutable>();
        }

        public async Task<Result<IReadOnlyList<ValidationMessage>>> ValidateAsync(string xmlPath, string xsltPath)
        {
            if (string.IsNullOrWhiteSpace(xmlPath))
                return Result<IReadOnlyList<ValidationMessage>>.Failure("XML file path cannot be empty");

            if (string.IsNullOrWhiteSpace(xsltPath))
                return Result<IReadOnlyList<ValidationMessage>>.Failure("XSLT file path cannot be empty");

            if (!File.Exists(xmlPath))
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"XML file not found: {xmlPath}");

            if (!File.Exists(xsltPath))
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"Schematron XSLT not found: {xsltPath}");

            try
            {
                var tempOutputPath = Path.Combine(Path.GetTempPath(), $"xrechnung_validation_{Guid.NewGuid()}.xml");

                // Get or compile XSLT (cached for performance)
                var executable = await GetOrCompileXsltAsync(xsltPath).ConfigureAwait(false);
                if (executable == null)
                    return Result<IReadOnlyList<ValidationMessage>>.Failure($"Failed to compile XSLT: {xsltPath}");

                // Load input XML
                var docBuilder = _processor.NewDocumentBuilder();
                var inputDoc = await Task.Run(() => 
                    docBuilder.Build(new Uri(Path.GetFullPath(xmlPath)))).ConfigureAwait(false);

                // Transform with timeout
                using var cancellationSource = new CancellationTokenSource(_config.ValidationTimeout);
                var transformer = executable.Load();
                transformer.InitialContextNode = inputDoc;

                var serializer = _processor.NewSerializer();
                serializer.SetOutputFile(tempOutputPath);
                serializer.SetOutputProperty(Serializer.INDENT, "yes");

                await Task.Run(() => transformer.Run(serializer), cancellationSource.Token).ConfigureAwait(false);

                // Parse SVRL and extract messages
                var messages = await ParseSvrlOutputAsync(tempOutputPath).ConfigureAwait(false);
                
                // Cleanup temp file
                try { File.Delete(tempOutputPath); } catch { /* Best effort cleanup */ }
                
                return Result<IReadOnlyList<ValidationMessage>>.Success(messages);
            }
            catch (OperationCanceledException)
            {
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"Validation timed out after {_config.ValidationTimeout.TotalMinutes} minutes");
            }
            catch (FileNotFoundException ex)
            {
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"File not found: {ex.Message}");
            }
            catch (XmlException ex)
            {
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"XML processing error: {ex.Message}");
            }
            catch (Exception ex)
            {
                return Result<IReadOnlyList<ValidationMessage>>.Failure($"Validation failed: {ex.Message}");
            }
        }

        private async Task<XsltExecutable?> GetOrCompileXsltAsync(string xsltPath)
        {
            return _compiledXsltCache.GetOrAdd(xsltPath, path =>
            {
                try
                {
                    var compiler = _processor.NewXsltCompiler();
                    return compiler.Compile(new Uri(Path.GetFullPath(path)));
                }
                catch
                {
                    return null!; // Will be handled by caller
                }
            });
        }

        private async Task<IReadOnlyList<ValidationMessage>> ParseSvrlOutputAsync(string svrlPath)
        {
            var messages = new List<ValidationMessage>();

            if (!File.Exists(svrlPath))
                return messages;

            try
            {
                var xmlDoc = new XmlDocument();
                await Task.Run(() => xmlDoc.Load(svrlPath)).ConfigureAwait(false);

                var nsManager = new XmlNamespaceManager(xmlDoc.NameTable);
                nsManager.AddNamespace("svrl", "http://purl.oclc.org/dsdl/svrl");

                // Process failed assertions (errors)
                var failedAsserts = xmlDoc.SelectNodes("//svrl:failed-assert", nsManager);
                if (failedAsserts != null)
                {
                    foreach (XmlNode assert in failedAsserts)
                    {
                        messages.Add(CreateValidationMessage(assert, nsManager, ValidationSeverity.Error));
                    }
                }

                // Process successful reports (warnings)
                var successfulReports = xmlDoc.SelectNodes("//svrl:successful-report", nsManager);
                if (successfulReports != null)
                {
                    foreach (XmlNode report in successfulReports)
                    {
                        messages.Add(CreateValidationMessage(report, nsManager, ValidationSeverity.Warning));
                    }
                }

                // Add success message if no issues found
                if (messages.Count == 0)
                {
                    messages.Add(new ValidationMessage
                    {
                        Severity = ValidationSeverity.Info,
                        Message = "✓ No Schematron issues found - validation passed successfully."
                    });
                }
            }
            catch (Exception ex)
            {
                messages.Add(new ValidationMessage
                {
                    Severity = ValidationSeverity.Error,
                    Message = $"Error parsing validation results: {ex.Message}"
                });
            }

            return messages;
        }

        private static ValidationMessage CreateValidationMessage(XmlNode node, XmlNamespaceManager nsManager, ValidationSeverity defaultSeverity)
        {
            var textNode = node.SelectSingleNode("svrl:text", nsManager);
            var message = textNode?.InnerText?.Trim() ?? "Unknown Schematron message";

            var flagAttribute = node.Attributes?["flag"]?.Value;
            var severity = flagAttribute?.ToLowerInvariant() switch
            {
                "information" => ValidationSeverity.Info,
                "warning" => ValidationSeverity.Warning,
                "error" => ValidationSeverity.Error,
                _=> defaultSeverity
            };

            return new ValidationMessage
            {
                Severity = severity,
                Message = message,
                XPath = node.Attributes?["location"]?.Value,
                RuleId = node.Attributes?["id"]?.Value
            };
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _compiledXsltCache.Clear();
                _disposed = true;
            }
        }
    }
}
