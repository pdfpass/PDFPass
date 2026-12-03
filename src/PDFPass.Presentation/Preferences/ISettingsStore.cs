namespace PDFPass.Preferences;

public interface ISettingsStore
{
    object? Read(string name, object defaultValue);
    void Write(string name, bool value);
    void Write(string name, int value);
    void Write(string name, string value);

    SettingsPreferences ReadPreferences() => SettingsPreferences.ReadFrom(Read);

    // Language is saved separately so a dialog save preserves the latest language selection.
    void WritePreferences(SettingsPreferences preferences) => preferences.WriteTo(this);
}
