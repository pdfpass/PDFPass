using System;
using System.IO;
using System.Linq;
using System.Text;
using iText.Kernel.Exceptions;
using iText.Kernel.Pdf;
using PDFPass.Infrastructure;
using PDFPass.Pdf;
using Xunit;
using static PDFPass.TestSupport.PdfFixture;

namespace PDFPass.Core.Tests;

public sealed class PdfUtilsTests : IDisposable
{
    private const string USER_PASSWORD = "test user $' 123";
    private const string OWNER_PASSWORD = "test owner $' 456";
    private const string WRONG_PASSWORD = "definitely wrong 654";
    private const string WATERMARK = "Príliš žltý kôň";

    private readonly PdfUtils pdf = new(new PdfFileSystem());
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("pdfpass core skúška ");

    [Fact]
    public void LockUnlockAndRecoverPreserveContentAndSource()
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var locked = FilePath("uzamknutý.pdf");
        var unlocked = FilePath("unlocked.pdf");
        var recovered = FilePath("recovered.pdf");

        pdf.WriteLockedPdf(input, locked, LockFlags(USER_PASSWORD), null);
        var protectedBytes = File.ReadAllBytes(locked);
        Assert.Equal(PdfLockStatus.OpenPasswordRequired, PdfUtils.GetLockStatus(locked));
        Assert.False(PdfUtils.IsPasswordWithFullPermissions(locked, USER_PASSWORD));
        Assert.True(PdfUtils.IsPasswordWithFullPermissions(locked, OWNER_PASSWORD));

        Assert.Throws<BadPasswordException>(() => pdf.WriteUnlockedPdf(locked, unlocked, USER_PASSWORD));
        Assert.Throws<BadPasswordException>(() => pdf.WriteRecoveredPdf(locked, recovered, WRONG_PASSWORD));
        Assert.False(File.Exists(unlocked));
        Assert.False(File.Exists(recovered));

        pdf.WriteUnlockedPdf(locked, unlocked, OWNER_PASSWORD);
        pdf.WriteRecoveredPdf(locked, recovered, USER_PASSWORD);
        AssertPlainPdf(unlocked);
        AssertPlainPdf(recovered);
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(protectedBytes, File.ReadAllBytes(locked));
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, 0.65f)]
    public void UnicodeWatermarkPreservesContentOnAllPages(bool lockOutput, float? opacity)
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var output = FilePath("dôverný.pdf");

        if (lockOutput)
        {
            pdf.WriteLockedPdf(input, output, LockFlags(null), WATERMARK, opacity);
        }
        else
        {
            pdf.WriteWatermarkedPdf(input, output, WATERMARK, opacity, overwrite: false);
        }

        AssertWatermark(output, lockOutput ? OWNER_PASSWORD : null, WATERMARK, opacity ?? 0.2f);
        Assert.Equal(original, File.ReadAllBytes(input));
    }

    [Fact]
    public void RejectsSamePathAndPreservesSource()
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var alias = FilePath(Path.Combine(".", Path.GetFileName(input)));

        Assert.Throws<PdfInputException>(() =>
            pdf.WriteWatermarkedPdf(input, alias, WATERMARK, null, overwrite: true));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Single(directory.EnumerateFileSystemInfos());
    }

    [Fact]
    public void ExistingDestinationWithoutOverwriteIsPreservedAndStagingFileIsRemoved()
    {
        var input = CreatePdf();
        var output = FilePath("existing.pdf");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        Assert.Throws<IOException>(() =>
            pdf.WriteWatermarkedPdf(input, output, WATERMARK, null, overwrite: false));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public void LockPreservesExistingOutputWhenInputIsMalformed()
    {
        var input = FilePath("malformed.pdf");
        var output = FilePath("existing.pdf");
        File.WriteAllText(input, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        Assert.ThrowsAny<Exception>(() => pdf.WriteLockedPdf(input, output, new WriterProperties(), ""));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public void RejectsInvalidInputBeforeOpeningTheOutput()
    {
        var plain = CreatePdf();
        var ownerOnly = CreateProtectedPdf(userPassword: null);
        var output = FilePath(Path.Combine("missing", "output.pdf"));

        Assert.Throws<PdfInputException>(() => pdf.WriteUnlockedPdf(plain, output, OWNER_PASSWORD));
        Assert.Throws<PdfInputException>(() => pdf.WriteLockedPdf(ownerOnly, output, new WriterProperties(), ""));
        Assert.Throws<BadPasswordException>(() => pdf.WriteUnlockedPdf(ownerOnly, output, WRONG_PASSWORD));
    }

    [Fact]
    public void DistinguishesLockStatusFromAnOpenPasswordRequirement()
    {
        Assert.Equal(PdfLockStatus.Unlocked, PdfUtils.GetLockStatus(CreatePdf()));
        Assert.Equal(PdfLockStatus.LockedWithoutOpenPassword,
            PdfUtils.GetLockStatus(CreateProtectedPdf(userPassword: null)));
        Assert.Equal(PdfLockStatus.OpenPasswordRequired, PdfUtils.GetLockStatus(CreateProtectedPdf(USER_PASSWORD)));
    }

    [Fact]
    public void WriterFailurePreservesExistingOutputAndCleansUpTemporaryOutput()
    {
        var input = CreatePdf();
        var output = FilePath("existing.pdf");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        // iText rejects this setting when it initializes the locking writer.
        var properties = new WriterProperties().SetStandardEncryption(null, Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, 7);

        Assert.Throws<PdfException>(() => pdf.WriteLockedPdf(input, output, properties, ""));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    public void Dispose() => directory.Delete(recursive: true);

    private string FilePath(string name) => Path.Combine(directory.FullName, name);

    private string CreatePdf(string name = "source document.pdf", WriterProperties? writerProperties = null)
    {
        var path = FilePath(name);
        WritePdf(path, writerProperties);
        return path;
    }

    private string CreateProtectedPdf(string? userPassword)
    {
        return CreatePdf("protected.pdf", LockFlags(userPassword));
    }

    private static WriterProperties LockFlags(string? userPassword) =>
        new WriterProperties().SetStandardEncryption(
            userPassword is null ? null : Encoding.UTF8.GetBytes(userPassword), Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, EncryptionConstants.ENCRYPTION_AES_256);
}
