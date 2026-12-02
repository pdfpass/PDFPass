using System;
using System.IO;
using System.Linq;
using System.Text;
using iText.Kernel.Exceptions;
using iText.Kernel.Pdf;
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

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("pdfpass core skúška ");

    [Fact]
    public void EncryptDecryptAndRecoverPreserveContentAndSource()
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var encrypted = FilePath("zašifrovaný.pdf");
        var decrypted = FilePath("decrypted.pdf");
        var recovered = FilePath("recovered.pdf");

        PdfUtils.WriteEncryptedPdf(input, encrypted, EncryptionProperties(USER_PASSWORD), null);
        var protectedBytes = File.ReadAllBytes(encrypted);
        Assert.Equal(PdfEncryptionStatus.OpenPasswordRequired, PdfUtils.GetEncryption(encrypted));
        Assert.False(PdfUtils.IsPasswordWithFullPermissions(encrypted, USER_PASSWORD));
        Assert.True(PdfUtils.IsPasswordWithFullPermissions(encrypted, OWNER_PASSWORD));

        Assert.Throws<BadPasswordException>(() => PdfUtils.WriteDecryptedPdf(encrypted, decrypted, USER_PASSWORD));
        Assert.Throws<BadPasswordException>(() => PdfUtils.WriteRecoveredPdf(encrypted, recovered, WRONG_PASSWORD));
        Assert.False(File.Exists(decrypted));
        Assert.False(File.Exists(recovered));

        PdfUtils.WriteDecryptedPdf(encrypted, decrypted, OWNER_PASSWORD);
        PdfUtils.WriteRecoveredPdf(encrypted, recovered, USER_PASSWORD);
        AssertPlainPdf(decrypted);
        AssertPlainPdf(recovered);
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(protectedBytes, File.ReadAllBytes(encrypted));
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, 0.65f)]
    public void UnicodeWatermarkPreservesContentOnAllPages(bool encrypt, float? opacity)
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var output = FilePath("dôverný.pdf");

        if (encrypt)
        {
            PdfUtils.WriteEncryptedPdf(input, output, EncryptionProperties(null), WATERMARK, opacity);
        }
        else
        {
            PdfUtils.WriteWatermarkedPdf(input, output, WATERMARK, opacity, overwrite: false);
        }

        AssertWatermark(output, encrypt ? OWNER_PASSWORD : null, WATERMARK, opacity ?? 0.2f);
        Assert.Equal(original, File.ReadAllBytes(input));
    }

    [Fact]
    public void RejectsSamePathAndPreservesSource()
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var alias = FilePath(Path.Combine(".", Path.GetFileName(input)));

        Assert.Throws<PdfInputException>(() =>
            PdfUtils.WriteWatermarkedPdf(input, alias, WATERMARK, null, overwrite: true));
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
            PdfUtils.WriteWatermarkedPdf(input, output, WATERMARK, null, overwrite: false));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public void EncryptPreservesExistingOutputWhenInputIsMalformed()
    {
        var input = FilePath("malformed.pdf");
        var output = FilePath("existing.pdf");
        File.WriteAllText(input, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        Assert.ThrowsAny<Exception>(() => PdfUtils.WriteEncryptedPdf(input, output, new WriterProperties(), ""));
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

        Assert.Throws<PdfInputException>(() => PdfUtils.WriteDecryptedPdf(plain, output, OWNER_PASSWORD));
        Assert.Throws<PdfInputException>(() => PdfUtils.WriteEncryptedPdf(ownerOnly, output, new WriterProperties(), ""));
        Assert.Throws<BadPasswordException>(() => PdfUtils.WriteDecryptedPdf(ownerOnly, output, WRONG_PASSWORD));
    }

    [Fact]
    public void DistinguishesEncryptionFromAnOpenPasswordRequirement()
    {
        Assert.Equal(PdfEncryptionStatus.Unencrypted, PdfUtils.GetEncryption(CreatePdf()));
        Assert.Equal(PdfEncryptionStatus.EncryptedWithoutOpenPassword,
            PdfUtils.GetEncryption(CreateProtectedPdf(userPassword: null)));
        Assert.Equal(PdfEncryptionStatus.OpenPasswordRequired, PdfUtils.GetEncryption(CreateProtectedPdf(USER_PASSWORD)));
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

        // iText rejects this setting when it initializes the encryption writer.
        var properties = new WriterProperties().SetStandardEncryption(null, Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, 7);

        Assert.Throws<PdfException>(() => PdfUtils.WriteEncryptedPdf(input, output, properties, ""));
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
        return CreatePdf("protected.pdf", EncryptionProperties(userPassword));
    }

    private static WriterProperties EncryptionProperties(string? userPassword) =>
        new WriterProperties().SetStandardEncryption(
            userPassword is null ? null : Encoding.UTF8.GetBytes(userPassword), Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, EncryptionConstants.ENCRYPTION_AES_256);
}
