using System;
using System.Threading.Tasks;
using PDFPass.Credentials;

namespace PDFPass.Preferences;

internal sealed class WindowsSettings(JsonSettingsStore? preferences, ISecretStore? secrets)
{
    private bool _canCreateOwnerPassword;

    internal static WindowsSettings Create()
    {
        try
        {
            return new WindowsSettings(JsonSettingsStore.ForCurrentUser(), SecretStores.ForCurrentUser());
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return new WindowsSettings(null, null);
        }
    }

    private bool TryMigrate()
    {
        var legacy = new LegacyRegistrySettings();
        _canCreateOwnerPassword = preferences is not null && secrets is not null &&
            SettingsMigration.TryRun(preferences, secrets, legacy.ReadPreferences, legacy.ReadOwnerPassword);
        return _canCreateOwnerPassword;
    }

    internal async Task<(bool Migrated, bool PasswordLoaded)> InitializeAsync(SettingsState state)
    {
        var loaded = new SettingsState();
        var result = await Task.Run(() =>
        {
            var migrated = TryMigrate();
            LoadPreferences(loaded);
            var passwordLoaded = secrets is not null && loaded.TryLoadOwnerPassword(secrets, migrated);
            return (migrated, passwordLoaded);
        });

        state.ApplyPreferences(loaded.SnapshotPreferences());
        state.owner_password = loaded.owner_password;
        return result;
    }

    internal void LoadPreferences(SettingsState state)
    {
        if (preferences is not null)
            state.Load(preferences);
    }

    internal async Task LoadAsync(SettingsState state)
    {
        LoadPreferences(state);

        if (secrets is not null)
            await state.TryLoadOwnerPasswordAsync(secrets, _canCreateOwnerPassword);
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

    internal Task<bool> TrySaveOwnerPasswordAsync(SettingsState state, string password) =>
        secrets is null ? Task.FromResult(false) : state.TrySaveOwnerPasswordAsync(secrets, password);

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
