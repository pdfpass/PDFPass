using System.IO;

namespace PDFPass.Pdf;

internal sealed class DesktopPdfOperations : IPdfOperations
{
    public bool FileExists(string path) => File.Exists(path);

    public bool AreEquivalentPaths(string inputFile, string outputFile) =>
        PdfUtils.AreEquivalentPaths(inputFile, outputFile);

    public bool IsLocked(string inputFile) => PdfUtils.GetLockStatus(inputFile) != PdfLockStatus.Unlocked;

    public bool IsPasswordCorrect(string inputFile, string password) =>
        PdfUtils.IsPasswordCorrect(inputFile, password);

    public bool IsPasswordWithFullPermissions(string inputFile, string password) =>
        PdfUtils.IsPasswordWithFullPermissions(inputFile, password);

    public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite)
    {
        var writerProperties = PdfUtils.CreateLockWriterProperties(userPassword, ownerPassword,
            options.Permissions, options.LockFlags);
        PdfUtils.WriteLockedPdf(inputFile, outputFile, writerProperties, watermarkText, watermarkOpacity, overwrite);
    }

    public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite)
    {
        if (recovery)
        {
            PdfUtils.WriteRecoveredPdf(inputFile, outputFile, password, overwrite);
        }
        else
        {
            PdfUtils.WriteUnlockedPdf(inputFile, outputFile, password, overwrite);
        }
    }
}
