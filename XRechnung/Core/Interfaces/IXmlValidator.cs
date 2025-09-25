using XRechnung.Core;
using XRechnung.Model;

namespace XRechnung.Core.Interfaces
{
    public interface IXmlValidator
    {
        /// <summary>
        /// Validates if XML file is well-formed
        /// </summary>
        Task<Result<bool>> IsWellFormedAsync(string xmlPath);
        
        /// <summary>
        /// Determines the invoice type from XML content
        /// </summary>
        Task<Result<XRechnungDocumentType>> GetInvoiceTypeAsync(string xmlPath);
    }
}
