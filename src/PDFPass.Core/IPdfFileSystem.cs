using System;
using System.IO;

namespace PDFPass.Pdf;

public interface IPdfFileSystem
{
    bool AreEquivalentPaths(string input, string output);

    // Publish a sibling staging file only after writing and closing it successfully.
    // An existing destination may be replaced only when overwrite is true.
    void WriteStaged(string output, bool overwrite, Action<Stream> write);
}
