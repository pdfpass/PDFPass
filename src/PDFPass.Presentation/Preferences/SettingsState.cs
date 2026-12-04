using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using PDFPass.Pdf;

namespace PDFPass.Preferences;

/// <summary>In-memory preferences owned by one desktop host.</summary>
public sealed class SettingsState
{
    private SettingsPreferences _preferences = new();

    public bool run_after
    {
        get => _preferences.run_after;
        set => _preferences.run_after = value;
    }

    public string run_after_file
    {
        get => _preferences.run_after_file;
        set => _preferences.run_after_file = value;
    }

    public string run_after_arguments
    {
        get => _preferences.run_after_arguments;
        set => _preferences.run_after_arguments = value;
    }

    public bool password_confirm
    {
        get => _preferences.password_confirm;
        set => _preferences.password_confirm = value;
    }

    public bool close_after
    {
        get => _preferences.close_after;
        set => _preferences.close_after = value;
    }

    public bool show_folder_after
    {
        get => _preferences.show_folder_after;
        set => _preferences.show_folder_after = value;
    }

    public bool open_after
    {
        get => _preferences.open_after;
        set => _preferences.open_after = value;
    }

    public bool confirmation_dialog_after
    {
        get => _preferences.confirmation_dialog_after;
        set => _preferences.confirmation_dialog_after = value;
    }

    public LockAlgorithm lock_algorithm
    {
        get => _preferences.lock_algorithm;
        set => _preferences.lock_algorithm = value;
    }

    public bool lock_metadata
    {
        get => _preferences.lock_metadata;
        set => _preferences.lock_metadata = value;
    }

    public bool allow_printing
    {
        get => _preferences.allow_printing;
        set => _preferences.allow_printing = value;
    }

    public bool allow_degraded_printing
    {
        get => _preferences.allow_degraded_printing;
        set => _preferences.allow_degraded_printing = value;
    }

    public bool allow_modifying
    {
        get => _preferences.allow_modifying;
        set => _preferences.allow_modifying = value;
    }

    public bool allow_modifying_annotations
    {
        get => _preferences.allow_modifying_annotations;
        set => _preferences.allow_modifying_annotations = value;
    }

    public bool allow_copying
    {
        get => _preferences.allow_copying;
        set => _preferences.allow_copying = value;
    }

    public bool allow_form_fill
    {
        get => _preferences.allow_form_fill;
        set => _preferences.allow_form_fill = value;
    }

    public bool allow_assembly
    {
        get => _preferences.allow_assembly;
        set => _preferences.allow_assembly = value;
    }

    public bool allow_screenreaders
    {
        get => _preferences.allow_screenreaders;
        set => _preferences.allow_screenreaders = value;
    }

    public bool always_default_owner_password
    {
        get => _preferences.always_default_owner_password;
        set => _preferences.always_default_owner_password = value;
    }

    public string language
    {
        get => _preferences.language;
        set => _preferences.language = value;
    }

    [JsonIgnore]
    public string owner_password { get; set; } = string.Empty;

    public void Load(ISettingsStore store) => _preferences = store.ReadPreferences().Normalize();

    public void Save(ISettingsStore store) => store.WritePreferences(_preferences.Normalize());

    public void SaveLanguage(ISettingsStore store, string languageCode)
    {
        store.Write(nameof(language), languageCode);
        language = languageCode;
    }

    public bool TryLoadOwnerPassword(ISecretStore secrets, bool createIfMissing = true) =>
        ApplyOwnerPassword(ReadOwnerPassword(secrets, createIfMissing));

    public bool TrySaveOwnerPassword(ISecretStore secrets, string password) =>
        ApplyOwnerPassword(SaveOwnerPassword(secrets, password));

    /// <summary>Reads or initializes the saved password without blocking the calling thread.</summary>
    public async Task<bool> TryLoadOwnerPasswordAsync(ISecretStore secrets, bool createIfMissing = true) =>
        ApplyOwnerPassword(await Task.Run(() => ReadOwnerPassword(secrets, createIfMissing)));

    /// <summary>Commits the edited password without blocking the calling thread.</summary>
    public async Task<bool> TrySaveOwnerPasswordAsync(ISecretStore secrets, string password) =>
        ApplyOwnerPassword(await Task.Run(() => SaveOwnerPassword(secrets, password)));

    private static (bool Success, string? Password) ReadOwnerPassword(ISecretStore secrets, bool createIfMissing)
    {
        try
        {
            var password = secrets.ReadOwnerPassword();
            if (string.IsNullOrEmpty(password) && createIfMissing)
            {
                password = secrets.UpdateOwnerPassword(current => string.IsNullOrEmpty(current)
                    ? PdfUtils.GenerateRandomPassword(20, 25)
                    : current);
            }

            return (true, password);
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return (false, null);
        }
    }

    private static (bool Success, string? Password) SaveOwnerPassword(ISecretStore secrets, string password)
    {
        try
        {
            return (true, secrets.UpdateOwnerPassword(_ => password));
        }
        catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
        {
            return (false, null);
        }
    }

    private bool ApplyOwnerPassword((bool Success, string? Password) result)
    {
        if (result.Success)
            owner_password = result.Password ?? string.Empty;

        return result.Success;
    }

    internal SettingsPreferences SnapshotPreferences() => _preferences with { };

    internal void ApplyPreferences(SettingsPreferences preferences) => _preferences = preferences.Normalize();

    internal SettingsState Snapshot() => new()
    {
        _preferences = _preferences with { },
        owner_password = owner_password
    };
}
