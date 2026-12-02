namespace PDFPass.Pdf;

/// <summary>Local-path PDF operations invoked by the presenter on a worker thread.</summary>
public interface IPdfOperations
{
    bool FileExists(string path);
    bool AreEquivalentPaths(string inputFile, string outputFile);
    bool IsEncrypted(string inputFile);
    bool IsPasswordCorrect(string inputFile, string password);
    bool IsPasswordWithFullPermissions(string inputFile, string password);

    void Encrypt(string inputFile, string outputFile, string userPassword, string? ownerPassword,
        PdfEncryptionOptions options, string watermarkText, float watermarkOpacity, bool overwrite);

    void Decrypt(string inputFile, string outputFile, string password, bool recovery, bool overwrite);
}
