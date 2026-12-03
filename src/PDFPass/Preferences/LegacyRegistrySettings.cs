using Microsoft.Win32;

namespace PDFPass.Preferences;

internal sealed class LegacyRegistrySettings(string parentPath = "Software", string keyName = "PDFPASS")
{
    internal SettingsPreferences? ReadPreferences()
    {
        using var key = OpenExistingKey();
        if (key is null)
            return null;

        return SettingsPreferences.ReadFrom((name, defaultValue) => key.GetValue(name, defaultValue));
    }

    internal string? ReadOwnerPassword()
    {
        using var key = OpenExistingKey();
        return key?.GetValue("owner_password") switch
        {
            byte[] protectedPassword => DpapiSecretStore.Unprotect(protectedPassword),
            string legacyPassword => legacyPassword,
            _ => null
        };
    }

    private RegistryKey? OpenExistingKey()
    {
        using var parent = Registry.CurrentUser.OpenSubKey(parentPath);
        if (parent is null)
            return null;

        // A fresh profile never opens or creates the legacy application key.
        foreach (var name in parent.GetSubKeyNames())
        {
            if (string.Equals(name, keyName, System.StringComparison.OrdinalIgnoreCase))
                return parent.OpenSubKey(name);
        }

        return null;
    }
}
