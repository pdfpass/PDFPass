using System;
using System.IO;

namespace PDFPass.Preferences;

internal sealed class WindowsSettings(JsonSettingsStore? preferences, ISecretStore? secrets)
{
    private bool _canCreateOwnerPassword;

    internal static WindowsSettings Create()
    {
        try
        {
            return new WindowsSettings(JsonSettingsStore.ForCurrentUser(),
                new DpapiSecretStore(Path.Combine(JsonSettingsStore.CurrentUserDirectory(), "owner-password.bin")));
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return new WindowsSettings(null, null);
        }
    }

    internal bool TryMigrate()
    {
        var legacy = new LegacyRegistrySettings();
        _canCreateOwnerPassword = preferences is not null && secrets is not null &&
            SettingsMigration.TryRun(preferences, secrets, legacy.ReadPreferences, legacy.ReadOwnerPassword);
        return _canCreateOwnerPassword;
    }

    internal bool Load(SettingsState state)
    {
        if (preferences is not null)
            state.Load(preferences);

        var passwordLoaded = secrets is not null && state.TryLoadOwnerPassword(secrets, _canCreateOwnerPassword);
        if (ReferenceEquals(state, Settings.DefaultState))
            Settings.CallNotify();

        return passwordLoaded;
    }

    internal bool TrySavePreferences(SettingsState state, SettingsState edited)
    {
        try
        {
            if (preferences is null)
                return false;

            var saved = preferences.WriteChanges(state.SnapshotPreferences(), edited.SnapshotPreferences());
            state.ApplyPreferences(saved);
            return true;
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return false;
        }
    }

    internal bool TrySaveOwnerPassword(SettingsState state, string password) =>
        secrets is not null && state.TrySaveOwnerPassword(secrets, password);

    internal bool TrySaveLanguage(SettingsState state, string language)
    {
        try
        {
            if (preferences is null)
                return false;

            state.SaveLanguage(preferences, language);
            return true;
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return false;
        }
    }
}
