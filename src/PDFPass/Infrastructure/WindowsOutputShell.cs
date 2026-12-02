using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using PDFPass.Main;

namespace PDFPass.Infrastructure;

internal sealed class WindowsOutputShell : IOutputShell
{
    private const uint CoinitMultithreaded = 0;

    public void RunCommand(string fileName, string arguments) => Process.Start(fileName, arguments);

    public void RunCommand(string fileName, string arguments, string outputFile)
    {
        using var process = StartRunAfterCommand(fileName, arguments, outputFile);
    }

    internal static Process StartRunAfterCommand(string fileName, string arguments, string outputFile) =>
        Process.Start(fileName, $"{arguments} \"{outputFile}\"");

    public void OpenFile(string path) => Process.Start(new ProcessStartInfo
    {
        FileName = path,
        UseShellExecute = true
    });

    public void RevealFile(string path)
    {
        Application.OleRequired();
        SelectFile(ParseShellItem(path));
    }

    public async Task RevealFileAsync(string path)
    {
        Application.OleRequired();
        var item = await Task.Run(() =>
        {
            Marshal.ThrowExceptionForHR(CoInitializeEx(0, CoinitMultithreaded));
            try
            {
                return ParseShellItem(path);
            }
            finally
            {
                CoUninitialize();
            }
        });

        SelectFile(item);
    }

    private static nint ParseShellItem(string path)
    {
        Marshal.ThrowExceptionForHR(SHParseDisplayName(path, 0, out var item, 0, 0));
        return item;
    }

    private static void SelectFile(nint item)
    {
        try
        {
            // A zero item count selects the supplied item in its parent folder.
            Marshal.ThrowExceptionForHR(SHOpenFolderAndSelectItems(item, 0, 0, 0));
        }
        finally
        {
            Marshal.FreeCoTaskMem(item);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SHParseDisplayName(string name, nint bindContext, out nint item,
        uint attributesToQuery, nint attributes);

    [DllImport("shell32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SHOpenFolderAndSelectItems(nint folder, uint itemCount, nint items, uint flags);

    [DllImport("ole32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CoInitializeEx(nint reserved, uint flags);

    [DllImport("ole32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern void CoUninitialize();
}
