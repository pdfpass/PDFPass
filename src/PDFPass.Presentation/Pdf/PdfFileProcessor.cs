using System;
using System.IO;
using PDFPass.Preferences;
using PDFPass.Resources;

namespace PDFPass.Pdf
{
    public class PdfFileProcessor
    {
        private readonly SettingsState _settings;

        public PdfFileProcessor(SettingsState settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            _settings = settings;
        }

        public ProcessResult Encrypt(string inputFile, string outputFile, string userPassword, string ownerPassword, bool applyWatermark, string watermarkText)
        {
            // Clean up text
            inputFile = inputFile.Trim();
            outputFile = outputFile.Trim();

            // Ensure input file exists.
            if (!File.Exists(inputFile))
            {
                return new ProcessResult(false, Strings.SourceFileDoesNotExist);
            }

            // Verify password if at least 1 pwd
            if (string.IsNullOrWhiteSpace(userPassword) && string.IsNullOrWhiteSpace(ownerPassword))
            {
                return new ProcessResult(false, Strings.NoPasswordEntered);
            }

            try
            {
                if (PdfUtils.AreEquivalentPaths(inputFile, outputFile))
                {
                    return new ProcessResult(false, Strings.SourceAndDestinationSame);
                }

                var options = DesktopEncryption.GetOptions(_settings);
                var writerProperties = PdfUtils.CreateEncryptionWriterProperties(userPassword, ownerPassword,
                    options.Permissions, options.EncryptionFlags);

                var waterMark = applyWatermark ? watermarkText : string.Empty;

                PdfUtils.WriteEncryptedPdf(inputFile, outputFile, writerProperties, waterMark);
            }
            catch (Exception ex)
            {
                return new ProcessResult(false, $@"{Strings.UnknownError}{ex.Message}");
            }

            return new ProcessResult(true);
        }

        public ProcessResult Decrypt(string inputFile, string outputFile, string password)
        {
            // Clean up text
            inputFile = inputFile.Trim();
            outputFile = outputFile.Trim();

            // Ensure input file exists.
            if (!File.Exists(inputFile))
            {
                return new ProcessResult(false, Strings.SourceFileDoesNotExist);
            }

            // Verify password:
            if (password == string.Empty)
            {
                return new ProcessResult(false, Strings.NoPasswordEntered);
            }

            try
            {
                if (PdfUtils.AreEquivalentPaths(inputFile, outputFile))
                {
                    return new ProcessResult(false, Strings.SourceAndDestinationSame);
                }

                if (!PdfUtils.IsPasswordCorrect(inputFile, password))
                {
                    return new ProcessResult(false, Strings.IncorrectPassword);
                }

                if (!PdfUtils.IsPasswordWithFullPermissions(inputFile, password))
                {
                    return new ProcessResult(false, Strings.OwnerPasswordRequired);
                }

                PdfUtils.WriteDecryptedPdf(inputFile, outputFile, password);
            }
            catch (Exception exception)
            {
                Console.WriteLine(exception.ToString());
                return new ProcessResult(false, Strings.UnknownErrorShort);
            }

            return new ProcessResult(true);
        }
    }
}
