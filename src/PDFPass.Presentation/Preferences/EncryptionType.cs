namespace PDFPass.Preferences;

public enum EncryptionType
{
    // These values are persisted in preferences and match iText's encryption flags.
    AES_256 = 3,
    AES_128 = 2,
    RC4_128 = 1
}
