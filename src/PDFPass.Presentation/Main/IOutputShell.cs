using System.Threading.Tasks;

namespace PDFPass.Main;

public interface IOutputShell
{
    void RunCommand(string fileName, string arguments);

    /// <summary>Appends the output file using the host's command-line argument syntax.</summary>
    void RunCommand(string fileName, string arguments, string outputFile) =>
        RunCommand(fileName, arguments + " " + outputFile);

    void OpenFile(string path);
    void RevealFile(string path);

    Task RevealFileAsync(string path)
    {
        RevealFile(path);
        return Task.CompletedTask;
    }
}
