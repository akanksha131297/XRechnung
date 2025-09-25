using XRechnung.Core;
using XRechnung.Model;

namespace XRechnung.Core.Interfaces
{
    public interface ISchematronValidator
    {
        /// <summary>
        /// Validates XML against Schematron rules
        /// </summary>
        Task<Result<IReadOnlyList<ValidationMessage>>> ValidateAsync(string xmlPath, string xsltPath);
    }
}
