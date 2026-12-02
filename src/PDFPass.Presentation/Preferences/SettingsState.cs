using System;

namespace PDFPass.Preferences;

/// <summary>In-memory preferences owned by one desktop host.</summary>
public sealed class SettingsState
{
    public bool run_after { get; set; }
    public string run_after_file { get; set; } = string.Empty;
    public string run_after_arguments { get; set; } = string.Empty;
    public bool password_confirm { get; set; }
    public bool close_after { get; set; }
    public bool show_folder_after { get; set; }
    public bool open_after { get; set; }
    public bool confirmation_dialog_after { get; set; }
    public Settings.EncryptionType encryption_type { get; set; } = Settings.EncryptionType.AES_256;
    public bool encrypt_metadata { get; set; }
    public bool allow_printing { get; set; }
    public bool allow_degraded_printing { get; set; }
    public bool allow_modifying { get; set; }
    public bool allow_modifying_annotations { get; set; }
    public bool allow_copying { get; set; }
    public bool allow_form_fill { get; set; }
    public bool allow_assembly { get; set; }
    public bool allow_screenreaders { get; set; }
    public string owner_password { get; set; } = string.Empty;
    public bool always_default_owner_password { get; set; } = true;
    public string language { get; set; } = "sk-SK";

    public void Load(ISettingsStore store)
    {
        // Run program after encryption?
        run_after = ReadFlag(store, "run_after");

        // Program to run:
        run_after_file = (store.Read("run_after_file", "") as string) ?? string.Empty;

        // Run After arguments
        run_after_arguments = (store.Read("run_after_arguments", "") as string) ?? string.Empty;

        // Require password confirmation
        password_confirm = ReadFlag(store, "password_confirm");

        // Close after encrypting
        close_after = ReadFlag(store, "close_after");

        // Show folder after encrypting
        show_folder_after = ReadFlag(store, "show_folder_after");

        // Open file after encrypting
        open_after = ReadFlag(store, "open_after");

        // Show confirmation dialog after encrypting
        confirmation_dialog_after = ReadFlag(store, "confirmation_dialog_after");

        // Encryption options:
        // Encryption type:
        var defaultEncryption = (int)Settings.EncryptionType.AES_256;
        var encryption = Convert.ToInt32(store.Read("encryption_type", defaultEncryption) ?? defaultEncryption);
        encryption_type = Enum.IsDefined(typeof(Settings.EncryptionType), encryption)
            ? (Settings.EncryptionType)encryption
            : Settings.EncryptionType.AES_256;

        // Encrypt metadata
        encrypt_metadata = ReadFlag(store, "encrypt_metadata");

        // Allow printing
        allow_printing = ReadFlag(store, "allow_printing");

        // Allow degraded printing
        allow_degraded_printing = ReadFlag(store, "allow_degraded_printing");

        // Allow modifying
        allow_modifying = ReadFlag(store, "allow_modifying");

        // Allow modifying notations
        allow_modifying_annotations = ReadFlag(store, "allow_modifying_annotations");

        // Allow copying
        allow_copying = ReadFlag(store, "allow_copying");

        // Allow form fill
        allow_form_fill = ReadFlag(store, "allow_form_fill");

        // Allow assembly
        allow_assembly = ReadFlag(store, "allow_assembly");

        // Allow screenreaders
        allow_screenreaders = ReadFlag(store, "allow_screenreaders");

        // Owner Password:
        owner_password = store.ReadOwnerPassword();

        // Use the stored owner password by default
        always_default_owner_password = ReadFlag(store, "always_default_owner_password", defaultValue: 1);

        // Selected language
        language = (store.Read("language", "sk-SK") as string) ?? "sk-SK";
    }

    public void Save(ISettingsStore store)
    {
        store.Write("run_after", run_after);
        store.Write("run_after_file", run_after_file);
        store.Write("run_after_arguments", run_after_arguments);

        store.Write("password_confirm", password_confirm);
        store.Write("close_after", close_after);
        store.Write("show_folder_after", show_folder_after);
        store.Write("open_after", open_after);
        store.Write("confirmation_dialog_after", confirmation_dialog_after);

        // Encryption options:
        store.Write("encryption_type", (int)encryption_type);
        store.Write("encrypt_metadata", encrypt_metadata);
        store.Write("allow_printing", allow_printing);
        store.Write("allow_degraded_printing", allow_degraded_printing);
        store.Write("allow_modifying", allow_modifying);
        store.Write("allow_modifying_annotations", allow_modifying_annotations);
        store.Write("allow_copying", allow_copying);
        store.Write("allow_form_fill", allow_form_fill);
        store.Write("allow_assembly", allow_assembly);
        store.Write("allow_screenreaders", allow_screenreaders);
        store.WriteOwnerPassword(owner_password);
        store.Write("always_default_owner_password", always_default_owner_password);
    }

    public void SaveLanguage(ISettingsStore store, string languageCode)
    {
        store.Write("language", languageCode);
        language = languageCode;
    }

    internal SettingsState Snapshot() => (SettingsState)MemberwiseClone();

    private static bool ReadFlag(ISettingsStore store, string name, int defaultValue = 0)
    {
        return Convert.ToInt32(store.Read(name, defaultValue) ?? defaultValue) == 1;
    }
}
