using System.Diagnostics;
using PDFPass.Main;

namespace PDFPass.Infrastructure;

internal sealed class WindowsOutputShell : IOutputShell
{
    public void RunCommand(string fileName, string arguments) => Process.Start(fileName, arguments);

    public void OpenFile(string path) => Process.Start(new ProcessStartInfo
    {
        FileName = path,
        UseShellExecute = true
    });

    public void RevealFile(string path) => Process.Start("explorer.exe", $"/select, \"{path}\"");
}
