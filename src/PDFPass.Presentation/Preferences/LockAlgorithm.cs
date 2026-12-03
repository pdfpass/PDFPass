namespace PDFPass.Preferences;

public enum LockAlgorithm
{
    // These values are persisted in preferences and match iText's locking flags.
    AES_256 = 3,
    AES_128 = 2,
    RC4_128 = 1
}
