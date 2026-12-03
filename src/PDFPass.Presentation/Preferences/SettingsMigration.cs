using System;
using System.Text.Json;

namespace PDFPass.Preferences;

/// <summary>Imports settings and a password from a host's read-only legacy source.</summary>
public static class SettingsMigration
{
    public static bool TryRun(JsonSettingsStore settings, ISecretStore secrets,
        Func<SettingsPreferences?> readLegacyPreferences, Func<string?> readLegacyPassword)
    {
        try
        {
            using var writeLock = settings.AcquireLock();
            if (settings.IsLegacyMigrationComplete())
                return true;

            var document = settings.ReadDocument();
            if (document?.legacy_preferences_imported is null)
            {
                var legacyPreferences = readLegacyPreferences()?.Normalize();
                var importedPreferences = legacyPreferences ?? new SettingsPreferences();
                if (document is not null)
                    importedPreferences.CopyFieldsFrom(document.preferences, document.legacy_preference_overrides ?? []);

                document = new SettingsDocument
                {
                    preferences = importedPreferences,
                    legacy_preferences_imported = legacyPreferences is not null
                };
                settings.WriteDocument(document);
            }

            // A retry preserves the verified preferences, including edits made since the first attempt.
            if (settings.ReadDocument() != document)
                return false;

            var legacyPassword = document.legacy_preferences_imported == true ? readLegacyPassword() : null;
            if (!string.IsNullOrEmpty(legacyPassword))
            {
                var expected = secrets.UpdateOwnerPassword(current =>
                    string.IsNullOrEmpty(current) ? legacyPassword : current);
                if (secrets.ReadOwnerPassword() != expected)
                    return false;
            }

            settings.CompleteLegacyMigration();
            return true;
        }
        catch (Exception exception) when (exception is JsonException || PersistenceErrors.IsUnavailable(exception))
        {
            return false;
        }
    }
}
