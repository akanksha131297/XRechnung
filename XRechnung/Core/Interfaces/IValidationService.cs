using XRechnung.Core;
using XRechnung.Model;

namespace XRechnung.Core.Interfaces
{
    public interface IValidationService
    {
        /// <summary>
        /// Performs complete validation of XRechnung XML file
        /// </summary>
        Task<Result<ValidationResult>> ValidateAsync(string xmlPath);
    }
}
