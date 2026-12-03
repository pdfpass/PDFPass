using System;
using System.IO;
using PDFPass.Localization;
using PDFPass.Preferences;
using PDFPass.Resources;

namespace PDFPass.Pdf
{
    public class PdfFileProcessor
    {
        private readonly SettingsState _settings;
        private readonly Strings _strings;
        private readonly PdfUtils _pdf;

        public PdfFileProcessor(SettingsState settings, LocalizationService localization, PdfUtils pdf)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(localization);
            _pdf = pdf ?? throw new ArgumentNullException(nameof(pdf));
            _settings = settings;
            _strings = localization.Strings;
        }

        public ProcessResult Lock(string inputFile, string outputFile, string userPassword, string ownerPassword, bool applyWatermark, string watermarkText)
        {
            // Clean up text
            inputFile = inputFile.Trim();
            outputFile = outputFile.Trim();

            // Ensure input file exists.
            if (!File.Exists(inputFile))
            {
                return new ProcessResult(false, _strings.SourceFileDoesNotExist);
            }

            // Verify password if at least 1 pwd
            if (string.IsNullOrWhiteSpace(userPassword) && string.IsNullOrWhiteSpace(ownerPassword))
            {
                return new ProcessResult(false, _strings.NoPasswordEntered);
            }

            try
            {
                if (_pdf.AreEquivalentPaths(inputFile, outputFile))
                {
                    return new ProcessResult(false, _strings.SourceAndDestinationSame);
                }

                var options = DesktopLock.GetOptions(_settings);
                var writerProperties = PdfUtils.CreateLockWriterProperties(userPassword, ownerPassword,
                    options.Permissions, options.LockFlags);

                var waterMark = applyWatermark ? watermarkText : string.Empty;

                _pdf.WriteLockedPdf(inputFile, outputFile, writerProperties, waterMark);
            }
            catch (Exception ex)
            {
                return new ProcessResult(false, $@"{_strings.UnknownError}{ex.Message}");
            }

            return new ProcessResult(true);
        }

        public ProcessResult Unlock(string inputFile, string outputFile, string password)
        {
            // Clean up text
            inputFile = inputFile.Trim();
            outputFile = outputFile.Trim();

            // Ensure input file exists.
            if (!File.Exists(inputFile))
            {
                return new ProcessResult(false, _strings.SourceFileDoesNotExist);
            }

            // Verify password:
            if (password == string.Empty)
            {
                return new ProcessResult(false, _strings.NoPasswordEntered);
            }

            try
            {
                if (_pdf.AreEquivalentPaths(inputFile, outputFile))
                {
                    return new ProcessResult(false, _strings.SourceAndDestinationSame);
                }

                if (!PdfUtils.IsPasswordCorrect(inputFile, password))
                {
                    return new ProcessResult(false, _strings.IncorrectPassword);
                }

                if (!PdfUtils.IsPasswordWithFullPermissions(inputFile, password))
                {
                    return new ProcessResult(false, _strings.OwnerPasswordRequired);
                }

                _pdf.WriteUnlockedPdf(inputFile, outputFile, password);
            }
            catch (Exception exception)
            {
                Console.WriteLine(exception.ToString());
                return new ProcessResult(false, _strings.UnknownErrorShort);
            }

            return new ProcessResult(true);
        }
    }
}
