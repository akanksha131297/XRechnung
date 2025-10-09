namespace XRechnung.Core.Configuration
{
    public class ValidationConfiguration
    {
        public string SchematronToolsPath { get; set; } = "Resources/schematronTools";
        public string CiiSchematronPath { get; set; } = "Resources/schematron/cii/XRechnung-CII-validation.sch";
        public string[] UblSchematronPaths { get; set; } = new[]
        {
            "Resources/schematronTools/CEN-EN16931-UBL.sch",
             "Resources/schematron/ubl/XRechnung-UBL-validation.sch"
        };
        public int MaxFileSizeBytes { get; set; } = 50 * 1024 * 1024; // 50MB
        public TimeSpan ValidationTimeout { get; set; } = TimeSpan.FromMinutes(5);
    }
}
