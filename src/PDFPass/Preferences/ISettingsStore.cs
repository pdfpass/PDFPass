namespace PDFPass.Preferences;

internal interface ISettingsStore
{
    object? Read(string name, object defaultValue);
    void Write(string name, bool value);
    void Write(string name, int value);
    void Write(string name, string value);
    string ReadOwnerPassword();
    void WriteOwnerPassword(string password);
}
