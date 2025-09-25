namespace XRechnung.Core.Configuration
{
    public class ValidationConfiguration
    {
        public string SchematronBasePath { get; set; } = "Resources/schematron";
        public string CiiSchematronPath { get; set; } = "cii/XRechnung-CII-validation.xsl";
        public string UblSchematronPath { get; set; } = "ubl/XRechnung-UBL-validation.xsl";
        public int MaxFileSizeBytes { get; set; } = 50 * 1024 * 1024; // 50MB
        public TimeSpan ValidationTimeout { get; set; } = TimeSpan.FromMinutes(5);
    }
}
