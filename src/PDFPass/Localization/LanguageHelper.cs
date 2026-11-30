using System.Diagnostics;
using System.Globalization;

namespace PDFPass.Localization
{
    public static class LanguageHelper
    {
        public const string DefaultLanguage = "en-EN";

        internal static void OpenDocumentation(string section)
        {
            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "sk" or "cs" ? "sk" : "en";
            Process.Start(new ProcessStartInfo($"https://pdfpass.app/{language}/docs/#{section}")
            {
                UseShellExecute = true
            });
        }
    }
}