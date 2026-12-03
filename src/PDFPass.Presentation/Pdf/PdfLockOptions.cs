namespace PDFPass.Pdf;

/// <summary>Document permission bits and locking flags accepted by the Core PDF writer.</summary>
public readonly record struct PdfLockOptions(int Permissions, int LockFlags);
