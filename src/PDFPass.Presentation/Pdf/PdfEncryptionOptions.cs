namespace PDFPass.Pdf;

/// <summary>Document permission bits and encryption flags accepted by the Core PDF writer.</summary>
public readonly record struct PdfEncryptionOptions(int Permissions, int EncryptionFlags);
