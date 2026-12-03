using System.Collections.Generic;
using iText.Kernel.Pdf;

namespace PDFPass.Preferences;

public static class Settings
{
    public enum EncryptionType
    {
        AES_256 = EncryptionConstants.ENCRYPTION_AES_256,
        AES_128 = EncryptionConstants.ENCRYPTION_AES_128,
        RC4_128 = EncryptionConstants.STANDARD_ENCRYPTION_128
    }

    /// <summary>Shared preference state for callers using the legacy static API.</summary>
    public static SettingsState DefaultState { get; } = new();

    public static bool run_after
    {
        get => DefaultState.run_after;
        set => DefaultState.run_after = value;
    }

    public static string run_after_file
    {
        get => DefaultState.run_after_file;
        set => DefaultState.run_after_file = value;
    }

    public static string run_after_arguments
    {
        get => DefaultState.run_after_arguments;
        set => DefaultState.run_after_arguments = value;
    }

    public static bool password_confirm
    {
        get => DefaultState.password_confirm;
        set => DefaultState.password_confirm = value;
    }

    public static bool close_after
    {
        get => DefaultState.close_after;
        set => DefaultState.close_after = value;
    }

    public static bool show_folder_after
    {
        get => DefaultState.show_folder_after;
        set => DefaultState.show_folder_after = value;
    }

    public static bool open_after
    {
        get => DefaultState.open_after;
        set => DefaultState.open_after = value;
    }

    public static bool confirmation_dialog_after
    {
        get => DefaultState.confirmation_dialog_after;
        set => DefaultState.confirmation_dialog_after = value;
    }

    public static EncryptionType encryption_type
    {
        get => DefaultState.encryption_type;
        set => DefaultState.encryption_type = value;
    }

    public static bool encrypt_metadata
    {
        get => DefaultState.encrypt_metadata;
        set => DefaultState.encrypt_metadata = value;
    }

    public static bool allow_printing
    {
        get => DefaultState.allow_printing;
        set => DefaultState.allow_printing = value;
    }

    public static bool allow_degraded_printing
    {
        get => DefaultState.allow_degraded_printing;
        set => DefaultState.allow_degraded_printing = value;
    }

    public static bool allow_modifying
    {
        get => DefaultState.allow_modifying;
        set => DefaultState.allow_modifying = value;
    }

    public static bool allow_modifying_annotations
    {
        get => DefaultState.allow_modifying_annotations;
        set => DefaultState.allow_modifying_annotations = value;
    }

    public static bool allow_copying
    {
        get => DefaultState.allow_copying;
        set => DefaultState.allow_copying = value;
    }

    public static bool allow_form_fill
    {
        get => DefaultState.allow_form_fill;
        set => DefaultState.allow_form_fill = value;
    }

    public static bool allow_assembly
    {
        get => DefaultState.allow_assembly;
        set => DefaultState.allow_assembly = value;
    }

    public static bool allow_screenreaders
    {
        get => DefaultState.allow_screenreaders;
        set => DefaultState.allow_screenreaders = value;
    }

    public static string owner_password
    {
        get => DefaultState.owner_password;
        set => DefaultState.owner_password = value;
    }

    public static bool always_default_owner_password
    {
        get => DefaultState.always_default_owner_password;
        set => DefaultState.always_default_owner_password = value;
    }

    public static string language
    {
        get => DefaultState.language;
        set => DefaultState.language = value;
    }

    public delegate void SettingChangedNotification();

    public static List<SettingChangedNotification> Notify = [];

    public static void Load(ISettingsStore store)
    {
        DefaultState.Load(store);
        CallNotify();
    }

    public static void Save(ISettingsStore store)
    {
        DefaultState.Save(store);
        CallNotify();
    }

    public static void SaveLanguage(ISettingsStore store, string languageCode)
    {
        DefaultState.SaveLanguage(store, languageCode);
    }

    internal static void CallNotify()
    {
        foreach (var changedNotification in Notify)
        {
            changedNotification();
        }
    }
}