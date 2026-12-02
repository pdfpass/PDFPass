using System.IO;

namespace PDFPass.Pdf;

internal sealed class DesktopPdfOperations : IPdfOperations
{
    public bool FileExists(string path) => File.Exists(path);

    public bool AreEquivalentPaths(string inputFile, string outputFile) =>
        PdfUtils.AreEquivalentPaths(inputFile, outputFile);

    public bool IsEncrypted(string inputFile) => PdfUtils.GetEncryption(inputFile) != PdfEncryptionStatus.Unencrypted;

    public bool IsPasswordCorrect(string inputFile, string password) =>
        PdfUtils.IsPasswordCorrect(inputFile, password);

    public bool IsPasswordWithFullPermissions(string inputFile, string password) =>
        PdfUtils.IsPasswordWithFullPermissions(inputFile, password);

    public void Encrypt(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfEncryptionOptions options, string watermarkText, float watermarkOpacity, bool overwrite)
    {
        var writerProperties = PdfUtils.CreateEncryptionWriterProperties(userPassword, ownerPassword,
            options.Permissions, options.EncryptionFlags);
        PdfUtils.WriteEncryptedPdf(inputFile, outputFile, writerProperties, watermarkText, watermarkOpacity, overwrite);
    }

    public void Decrypt(string inputFile, string outputFile, string password, bool recovery, bool overwrite)
    {
        if (recovery)
        {
            PdfUtils.WriteRecoveredPdf(inputFile, outputFile, password, overwrite);
        }
        else
        {
            PdfUtils.WriteDecryptedPdf(inputFile, outputFile, password, overwrite);
        }
    }
}
