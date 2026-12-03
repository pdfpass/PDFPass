using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;

namespace PDFPass.Preferences;

/// <summary>Ordinary desktop preferences. Credentials belong to ISecretStore.</summary>
public sealed record SettingsPreferences
{
    public bool run_after { get; set; }
    public string run_after_file { get; set; } = string.Empty;
    public string run_after_arguments { get; set; } = string.Empty;
    public bool password_confirm { get; set; }
    public bool close_after { get; set; }
    public bool show_folder_after { get; set; }
    public bool open_after { get; set; }
    public bool confirmation_dialog_after { get; set; }
    [JsonPropertyName("encryption_type")]
    public LockAlgorithm lock_algorithm { get; set; } = LockAlgorithm.AES_256;

    [JsonPropertyName("encrypt_metadata")]
    public bool lock_metadata { get; set; }
    public bool allow_printing { get; set; }
    public bool allow_degraded_printing { get; set; }
    public bool allow_modifying { get; set; }
    public bool allow_modifying_annotations { get; set; }
    public bool allow_copying { get; set; }
    public bool allow_form_fill { get; set; }
    public bool allow_assembly { get; set; }
    public bool allow_screenreaders { get; set; }
    public bool always_default_owner_password { get; set; } = true;
    public string language { get; set; } = "sk-SK";

    // JSON and Registry use the same persisted preference names.
    private static readonly Dictionary<string, PropertyInfo> Properties =
        typeof(SettingsPreferences).GetProperties().ToDictionary(
            property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name,
            StringComparer.Ordinal);

    internal static SettingsPreferences ReadFrom(Func<string, object, object?> read)
    {
        var preferences = new SettingsPreferences();
        foreach (var (name, property) in Properties)
        {
            var defaultValue = property.GetValue(preferences)!;
            var value = read(name, ToStoreValue(defaultValue));
            preferences.SetValue(name, value);
        }

        return preferences;
    }

    internal void WriteTo(ISettingsStore store)
    {
        foreach (var (name, property) in Properties)
        {
            if (name == nameof(language))
                continue;

            switch (property.GetValue(this))
            {
                case bool flag: store.Write(name, flag); break;
                case LockAlgorithm locking: store.Write(name, (int)locking); break;
                case string text: store.Write(name, text); break;
            }
        }
    }

    internal static IEnumerable<string> EditableNames => Properties.Keys.Where(name => name != nameof(language));

    internal static bool IsPreference(string? name) => name is not null && Properties.ContainsKey(name);

    internal IEnumerable<string> ChangesFrom(SettingsPreferences baseline) => EditableNames.Where(name =>
    {
        var property = Properties[name];
        return !Equals(property.GetValue(this), property.GetValue(baseline));
    });

    internal void CopyFieldsFrom(SettingsPreferences source, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var property = Properties[name];
            property.SetValue(this, property.GetValue(source));
        }
    }

    internal object GetValue(string name, object defaultValue) =>
        Properties.TryGetValue(name, out var property) ? ToStoreValue(property.GetValue(this)!) : defaultValue;

    internal void SetValue(string name, object? value)
    {
        if (!Properties.TryGetValue(name, out var property))
            return;

        if (property.PropertyType == typeof(bool))
        {
            if (value is bool flag)
                property.SetValue(this, flag);
            else if (value is int number)
                property.SetValue(this, number == 1);
            else if (value is string text && int.TryParse(text, out var parsed))
                property.SetValue(this, parsed == 1);
        }
        else if (property.PropertyType == typeof(LockAlgorithm))
        {
            if (value is string text && int.TryParse(text, out var parsed))
                value = parsed;

            if (value is int number)
                property.SetValue(this, Enum.IsDefined((LockAlgorithm)number)
                    ? (LockAlgorithm)number
                    : LockAlgorithm.AES_256);
        }
        else if (value is string text)
        {
            property.SetValue(this, text);
        }
    }

    internal SettingsPreferences Normalize() => this with
    {
        run_after_file = run_after_file ?? string.Empty,
        run_after_arguments = run_after_arguments ?? string.Empty,
        lock_algorithm = Enum.IsDefined(lock_algorithm) ? lock_algorithm : LockAlgorithm.AES_256,
        language = language ?? "sk-SK"
    };

    private static object ToStoreValue(object value) => value switch
    {
        bool flag => flag ? 1 : 0,
        LockAlgorithm locking => (int)locking,
        _ => value
    };
}
