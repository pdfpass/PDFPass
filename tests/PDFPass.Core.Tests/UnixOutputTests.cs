using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using iText.Kernel.Pdf;
using PDFPass.Infrastructure;
using PDFPass.Pdf;
using PDFPass.TestSupport;
using Xunit;

namespace PDFPass.Core.Tests;

public sealed class UnixOutputTests
{
    [UnixFact]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    public void ReplacingOutputPreservesPrivateModeAndDropsSpecialBits()
    {
        const string ownerPassword = "test owner";
        const UnixFileMode privateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        const UnixFileMode originalMode = privateMode | UnixFileMode.SetUser;
        var directory = Directory.CreateTempSubdirectory("pdfpass unix ");
        try
        {
            var input = Path.Combine(directory.FullName, "locked.pdf");
            var output = Path.Combine(directory.FullName, "existing.pdf");
            var properties = PdfUtils.CreateLockWriterProperties(null, ownerPassword, 0,
                EncryptionConstants.ENCRYPTION_AES_256);
            PdfFixture.WritePdf(input, properties);
            File.WriteAllText(output, "previous output");
            File.SetUnixFileMode(output, originalMode);
            Assert.Equal(originalMode, File.GetUnixFileMode(output));
            var sourceBytes = File.ReadAllBytes(input);
            var entries = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

            var pdf = new PdfUtils(new PdfFileSystem());
            pdf.WriteUnlockedPdf(input, output, ownerPassword, overwrite: true);

            Assert.Equal(privateMode, File.GetUnixFileMode(output));
            PdfFixture.AssertPlainPdf(output);
            Assert.Equal(sourceBytes, File.ReadAllBytes(input));
            Assert.Equal(entries, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class UnixFactAttribute : FactAttribute
    {
        public UnixFactAttribute()
        {
            if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
            {
                Skip = "Requires Unix file modes on Linux or macOS.";
            }
        }
    }
}
