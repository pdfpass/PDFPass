using System.IO;
using PDFPass.Infrastructure;
using Xunit;

namespace PDFPass.Core.Tests;

public sealed class StagedOutputTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PublicationPreservesDestinationCreatedDuringStaging(bool overwrite)
    {
        var directory = Directory.CreateTempSubdirectory("pdfpass staging ");
        try
        {
            var output = Path.Combine(directory.FullName, "output.pdf");
            var fileSystem = new PdfFileSystem();
            byte[] competingOutput = [4, 5, 6];

            Assert.Throws<IOException>(() => fileSystem.WriteStaged(output, overwrite, staging =>
            {
                staging.Write([1, 2, 3]);
                Assert.False(File.Exists(output));
                File.WriteAllBytes(output, competingOutput);
            }));

            Assert.Equal(competingOutput, File.ReadAllBytes(output));
            Assert.Equal(output, Assert.Single(Directory.GetFileSystemEntries(directory.FullName)));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
