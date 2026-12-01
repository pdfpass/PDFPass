using Microsoft.Win32;

namespace PDFPass.Preferences;

internal sealed class RegistrySettingsStore(string registryPath = @"HKEY_CURRENT_USER\Software\PDFPASS\") : ISettingsStore
{
    internal static readonly RegistrySettingsStore Instance = new();

    public object? Read(string name, object defaultValue) => Registry.GetValue(registryPath, name, defaultValue);

    public void Write(string name, bool value) => Write(name, value ? 1 : 0);

    public void Write(string name, int value) => Registry.SetValue(registryPath, name, value, RegistryValueKind.DWord);

    public void Write(string name, string value) =>
        Registry.SetValue(registryPath, name, value, RegistryValueKind.String);

    public string ReadOwnerPassword() => OwnerPasswordStore.Load(registryPath);

    public void WriteOwnerPassword(string password) => OwnerPasswordStore.Save(registryPath, password);
}
