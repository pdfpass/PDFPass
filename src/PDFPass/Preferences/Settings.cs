using System;
using System.Collections.Generic;
using iText.Kernel.Pdf;

namespace PDFPass.Preferences
{
    public static class Settings
    {
        public enum EncryptionType
        {
            AES_256 = EncryptionConstants.ENCRYPTION_AES_256,
            AES_128 = EncryptionConstants.ENCRYPTION_AES_128,
            RC4_128 = EncryptionConstants.STANDARD_ENCRYPTION_128
        }

        public static bool run_after; // Run program after encrypting?
        public static string run_after_file = string.Empty; // File to run after encrypting
        public static string run_after_arguments = string.Empty; // Arguments to pass to the run_after file.
        public static bool password_confirm; // Confirm password?
        public static bool close_after; // Close after encrypting?
        public static bool show_folder_after; // Show folder in Explorer after encrypting?
        public static bool open_after; // Open the destination file in its default program?
        public static bool confirmation_dialog_after; // Show a confirmation dialog after encrypting?

        // Encryption options:
        public static EncryptionType encryption_type; // Type of encryption to use
        public static bool encrypt_metadata; // Should metadata be encrypted?
        public static bool allow_printing; // Should end user be allowed to print PDF?
        public static bool allow_degraded_printing; // Should end user be allowed to print PDF degraded?
        public static bool allow_modifying; // Should end user be allowed to modify the PDF?
        public static bool allow_modifying_annotations; // Should end user be allowed to modify annotations?
        public static bool allow_copying; // Should end user be allowed to copy from PDF?
        public static bool allow_form_fill; // Should end user be allowed to fill in form fields?
        public static bool allow_assembly; // Should end user be allowed to assemble the document?
        public static bool allow_screenreaders; // Should screenreaders be allowed to access the document?
        public static string owner_password = string.Empty;
        public static bool always_default_owner_password;

        // i18n
        public static string language = "sk-SK"; // The selected language code (e.g., "sk-SK", "en", "cs-CZ")


        // Events to execute upon setting changes
        public delegate void SettingChangedNotification();

        public static List<SettingChangedNotification>
            Notify = []; // Add delegate functions to this list to be notified.

        private static readonly ISettingsStore Store = new RegistrySettingsStore();

        public static void Load() => Load(Store);

        internal static void Load(ISettingsStore store)
        {
            object obj;

            // Run program after encryption?
            obj = store.Read("run_after", 0) ?? 0;
            run_after = Convert.ToInt32(obj) == 1;

            // Program to run:
            run_after_file = (store.Read("run_after_file", "") as string) ?? string.Empty;

            // Run After arguments
            run_after_arguments = (store.Read("run_after_arguments", "") as string) ?? string.Empty;

            // Require password confirmation
            obj = store.Read("password_confirm", 0) ?? 0;
            password_confirm = Convert.ToInt32(obj) == 1;

            // Close after encrypting
            obj = store.Read("close_after", 0) ?? 0;
            close_after = Convert.ToInt32(obj) == 1;


            // Show folder after encrypting
            obj = store.Read("show_folder_after", 0) ?? 0;
            show_folder_after = Convert.ToInt32(obj) == 1;

            // Open file after encrypting
            obj = store.Read("open_after", 0) ?? 0;
            open_after = Convert.ToInt32(obj) == 1;

            // Show confirmation dialog after encrypting
            obj = store.Read("confirmation_dialog_after", 0) ?? 0;
            confirmation_dialog_after = Convert.ToInt32(obj) == 1;


            // Encryption options:
            // Encryption type:
            obj = store.Read("encryption_type", (int)EncryptionType.AES_256) ??
                  (int)EncryptionType.AES_256;
            var encVal = Convert.ToInt32(obj);
            encryption_type = Enum.IsDefined(typeof(EncryptionType), encVal)
                ? (EncryptionType)encVal
                : EncryptionType.AES_256;

            // Encrypt metadata
            obj = store.Read("encrypt_metadata", 0) ?? 0;
            encrypt_metadata = Convert.ToInt32(obj) == 1;

            // Allow printing
            obj = store.Read("allow_printing", 0) ?? 0;
            allow_printing = Convert.ToInt32(obj) == 1;

            // Allow degraded printing
            obj = store.Read("allow_degraded_printing", 0) ?? 0;
            allow_degraded_printing = Convert.ToInt32(obj) == 1;

            // Allow modifying
            obj = store.Read("allow_modifying", 0) ?? 0;
            allow_modifying = Convert.ToInt32(obj) == 1;

            // Allow modifying notations
            obj = store.Read("allow_modifying_annotations", 0) ?? 0;
            allow_modifying_annotations = Convert.ToInt32(obj) == 1;

            // Allow copying
            obj = store.Read("allow_copying", 0) ?? 0;
            allow_copying = Convert.ToInt32(obj) == 1;

            // Allow form fill
            obj = store.Read("allow_form_fill", 0) ?? 0;
            allow_form_fill = Convert.ToInt32(obj) == 1;

            // Allow assembly
            obj = store.Read("allow_assembly", 0) ?? 0;
            allow_assembly = Convert.ToInt32(obj) == 1;

            // Allow screenreaders
            obj = store.Read("allow_screenreaders", 0) ?? 0;
            allow_screenreaders = Convert.ToInt32(obj) == 1;

            // Owner Password:
            owner_password = store.ReadOwnerPassword();

            //Set Always Deafult Owner Password:
            obj = store.Read("always_default_owner_password", 1) ?? 1;
            always_default_owner_password = Convert.ToInt32(obj) == 1;

            // Selected language
            language = (store.Read("language", "sk-SK") as string) ?? "sk-SK";

            // Notify all listeners of updates.
            CallNotify();
        }

        private static void CallNotify()
            // Notify all listeners of updates.
        {
            // Notify each listener of the updates.
            foreach (var changedNotification in Notify)
            {
                changedNotification(); // Call the function.
            }
        }


        public static void Save() => Save(Store);

        internal static void Save(ISettingsStore store)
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

            // Notify all listeners
            CallNotify();
        }

        internal static void SaveLanguage(string languageCode)
        {
            Store.Write("language", languageCode);
            language = languageCode;
        }
    }
}