using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Forms;

namespace PDFPass.Localization
{
    public static class LanguageHelper
    {
        public const string DefaultLanguage = "en-EN";

        internal static void OpenDocumentation(string section, CultureInfo culture)
        {
            var language = culture.TwoLetterISOLanguageName is "sk" or "cs" ? "sk" : "en";
            Process.Start(new ProcessStartInfo($"https://pdfpass.app/{language}/docs/#{section}")
            {
                UseShellExecute = true
            });
        }

        internal static void RefreshOnLanguageChanged(Form form, LocalizationService localization, Action refresh)
        {
            var uiThreadId = Environment.CurrentManagedThreadId;
            var uiContext = new WindowsFormsSynchronizationContext();

            void RefreshIfOpen()
            {
                if (!form.Disposing && !form.IsDisposed)
                    refresh();
            }

            void OnLanguageChanged(object? sender, EventArgs e)
            {
                if (Environment.CurrentManagedThreadId == uiThreadId)
                    RefreshIfOpen();
                else
                    uiContext.Post(_ => RefreshIfOpen(), null);
            }

            localization.LanguageChanged += OnLanguageChanged;
            form.Disposed += (_, _) =>
            {
                localization.LanguageChanged -= OnLanguageChanged;
                uiContext.Dispose();
            };
        }
    }
}