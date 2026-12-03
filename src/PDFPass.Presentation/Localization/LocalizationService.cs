using System;
using System.Globalization;
using System.Resources;
using System.Threading;
using PDFPass.Resources;

namespace PDFPass.Localization;

/// <summary>Provides RESX lookup and language selection for one desktop host.</summary>
public sealed class LocalizationService
{
    private static readonly ResourceManager Resources = new("PDFPass.Resources.Strings",
        typeof(LocalizationService).Assembly);
    private CultureInfo _culture;

    public LocalizationService(string language)
    {
        _culture = CultureInfo.GetCultureInfo(language);
        Strings = new Strings(this);
    }

    public CultureInfo Culture => Volatile.Read(ref _culture);

    public Strings Strings { get; }

    /// <summary>Raised on the caller's thread after the selected culture changes.</summary>
    public event EventHandler? LanguageChanged;

    public void SetLanguage(string language)
    {
        var next = CultureInfo.GetCultureInfo(language);
        var previous = Interlocked.Exchange(ref _culture, next);
        if (!previous.Equals(next))
        {
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string GetString(string key) => GetString(key, Culture);

    public string GetFormattedString(string key, params object?[] args)
    {
        var culture = Culture;
        try
        {
            return string.Format(culture, GetString(key, culture), args);
        }
        catch (FormatException ex)
        {
            Console.WriteLine($"Error formatting resource {key}: {ex.Message}");
            return $"[{key}]";
        }
    }

    private static string GetString(string key, CultureInfo culture)
    {
        try
        {
            var value = Resources.GetString(key, culture);
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }

            Console.WriteLine($"WARNING: Missing resource key: {key}");
        }
        catch (MissingManifestResourceException ex)
        {
            Console.WriteLine($"Error retrieving resource {key}: {ex.Message}");
        }

        return $"[{key}]";
    }
}
