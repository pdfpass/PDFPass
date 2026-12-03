using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PDFPass.Preferences;

public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;

    public JsonSettingsStore(string path) => _path = Path.GetFullPath(path);

    public static JsonSettingsStore ForCurrentUser() =>
        new(Path.Combine(CurrentUserDirectory(), "settings.json"));

    internal static string CurrentUserDirectory()
    {
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        if (string.IsNullOrEmpty(directory))
            throw new DirectoryNotFoundException("The local application data directory is unavailable.");

        return Path.Combine(directory, "PDFPass");
    }

    public SettingsPreferences ReadPreferences()
    {
        try
        {
            return ReadDocument()?.preferences ?? new SettingsPreferences();
        }
        catch (Exception exception) when (exception is JsonException || PersistenceErrors.IsUnavailable(exception))
        {
            return new SettingsPreferences();
        }
    }

    public void WritePreferences(SettingsPreferences preferences) =>
        Update(document => RecordOverrides(document with
        {
            preferences = preferences.Normalize() with { language = document.preferences.language }
        }, SettingsPreferences.EditableNames));

    /// <summary>Applies only edited fields to the latest file and returns the saved preferences.</summary>
    public SettingsPreferences WriteChanges(SettingsPreferences baseline, SettingsPreferences edited)
    {
        return Update(document =>
        {
            var normalized = edited.Normalize();
            var changedNames = normalized.ChangesFrom(baseline.Normalize()).ToArray();
            document.preferences.CopyFieldsFrom(normalized, changedNames);
            return RecordOverrides(document, changedNames);
        }, baseline).preferences;
    }

    public object Read(string name, object defaultValue) => ReadPreferences().GetValue(name, defaultValue);

    public void Write(string name, bool value) => WriteValue(name, value);
    public void Write(string name, int value) => WriteValue(name, value);
    public void Write(string name, string value) => WriteValue(name, value);

    private void WriteValue(string name, object value)
    {
        if (!SettingsPreferences.IsPreference(name))
            return;

        Update(document =>
        {
            document.preferences.SetValue(name, value);
            return RecordOverrides(document, [name]);
        });
    }

    private SettingsDocument RecordOverrides(SettingsDocument document, IEnumerable<string> names)
    {
        if (document.legacy_preferences_imported.HasValue || IsLegacyMigrationComplete())
            return document;

        return document with
        {
            legacy_preference_overrides = (document.legacy_preference_overrides ?? []).Union(names).ToArray()
        };
    }

    private SettingsDocument Update(Func<SettingsDocument, SettingsDocument> update,
        SettingsPreferences? fallback = null)
    {
        using var writeLock = SettingsFile.AcquireLock(_path);
        SettingsDocument? document;
        try
        {
            document = ReadDocument();
        }
        catch (JsonException)
        {
            // An explicit save repairs invalid JSON. Unsupported schema versions are preserved.
            document = null;
        }

        var updated = update(document ?? new SettingsDocument { preferences = fallback?.Normalize() ?? new() });
        WriteDocument(updated);
        return updated;
    }

    internal FileStream AcquireLock() => SettingsFile.AcquireLock(_path);

    internal bool IsLegacyMigrationComplete()
    {
        try
        {
            using var marker = File.OpenRead(_path + ".migrated");
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }

    internal void CompleteLegacyMigration() => SettingsFile.Replace(_path + ".migrated", _ => { });

    internal SettingsDocument? ReadDocument()
    {
        try
        {
            using var stream = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var json = JsonDocument.Parse(stream);
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                !json.RootElement.TryGetProperty(nameof(SettingsDocument.schema_version), out var version) ||
                version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var schemaVersion))
                throw new JsonException("Invalid settings schema version.");

            if (schemaVersion != SettingsDocument.CurrentVersion)
                throw new NotSupportedException("Unsupported settings schema version.");

            var document = json.RootElement.Deserialize<SettingsDocument>(JsonOptions);
            if (document?.preferences is null)
                throw new JsonException("Missing preferences.");

            return document with
            {
                preferences = document.preferences.Normalize(),
                legacy_preference_overrides = document.legacy_preference_overrides?
                    .Where(SettingsPreferences.IsPreference).Distinct().ToArray()
            };
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    internal void WriteDocument(SettingsDocument document) =>
        SettingsFile.Replace(_path, stream => JsonSerializer.Serialize(stream, document, JsonOptions));
}

internal sealed record SettingsDocument
{
    public const int CurrentVersion = 1;

    public int schema_version { get; init; } = CurrentVersion;

    [JsonRequired]
    public SettingsPreferences preferences { get; init; } = new();

    // Null means the legacy lookup is pending. False records that no legacy profile was found.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? legacy_preferences_imported { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? legacy_preference_overrides { get; init; }
}
