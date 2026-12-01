namespace PDFPass.Main;

public interface IOutputShell
{
    void RunCommand(string fileName, string arguments);
    void OpenFile(string path);
    void RevealFile(string path);
}
