using Saxon.Api;
using System;
using System.IO;

namespace XRechnung.Services
{
    internal static class SchematronCompiler
    {
     
        public static string Compile(string schPath, string schematronDir, string? outputXsltPath = null)
        {
            if (!File.Exists(schPath))
                throw new FileNotFoundException($"Schematron file not found: {schPath}");

            if (!Directory.Exists(schematronDir))
                throw new DirectoryNotFoundException($"Schematron XSLT directory not found: {schematronDir}");

            string outputPath = outputXsltPath ?? Path.ChangeExtension(schPath, ".xslt");
            var processor = new Processor();
            var compiler = processor.NewXsltCompiler();

            // Temporary intermediate files
            string step1 = Path.GetTempFileName();
            string step2 = Path.GetTempFileName();

            try
            {
                // include expansion
                Transform(processor, compiler, schPath, Path.Combine(schematronDir, "iso_dsdl_include.xsl"), step1);

                // abstract pattern expansion
                Transform(processor, compiler, step1, Path.Combine(schematronDir, "iso_abstract_expand.xsl"), step2);

                //final compilation to SVRL XSLT
                Transform(processor, compiler, step2, Path.Combine(schematronDir, "iso_svrl_for_xslt2.xsl"), outputPath);

                return outputPath;
            }
            finally
            {
                SafeDelete(step1);
                SafeDelete(step2);
            }
        }

        private static void Transform(Processor processor, XsltCompiler compiler, string inputFile, string xsltFile, string outputFile)
        {
            if (!File.Exists(xsltFile))
                throw new FileNotFoundException($"Required XSLT not found: {xsltFile}");

            var executable = compiler.Compile(new Uri(xsltFile));
            var transformer = executable.Load();

            // Load input XML
            var inputDoc = processor.NewDocumentBuilder().Build(new Uri(inputFile));
            transformer.InitialContextNode = inputDoc;

            // Prepare output
            using var outputStream = new FileStream(outputFile, FileMode.Create, FileAccess.Write);
            var serializer = processor.NewSerializer();
            serializer.SetOutputStream(outputStream);

            // Run transformation
            transformer.Run(serializer);
        }

        private static void SafeDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // ignore cleanup errors
            }
        }
    }
}
