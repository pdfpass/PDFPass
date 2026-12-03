using System.Globalization;
using System.Threading.Tasks;
using PDFPass.Localization;
using Xunit;

namespace PDFPass.Presentation.Tests;

public sealed class LocalizationServiceTests
{
    [Theory]
    [InlineData("en-EN", "Lock")]
    [InlineData("en-US", "Lock")]
    [InlineData("sk-SK", "Uzamknúť")]
    [InlineData("cs-CZ", "Uzamknout")]
    [InlineData("fi-FI", "Lukitse")]
    public void TypedLookupUsesTheSelectedResource(string language, string expected)
    {
        var localization = new LocalizationService(language);

        Assert.Equal(expected, localization.Strings.Lock);
        Assert.Equal("[MissingResource]", localization.GetString("MissingResource"));
    }

    [Fact]
    public void SwitchingLanguageNotifiesOnlyThatInstanceAndLeavesAmbientCultureAlone()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        var first = new LocalizationService("en");
        var second = new LocalizationService("cs-CZ");
        var strings = first.Strings;
        var firstNotifications = 0;
        var secondNotifications = 0;
        first.LanguageChanged += (sender, _) =>
        {
            Assert.Same(first, sender);
            Assert.Equal("Lukitse", strings.Lock);
            firstNotifications++;
        };
        second.LanguageChanged += (_, _) => secondNotifications++;

        first.SetLanguage("fi-FI");
        first.SetLanguage("fi-FI");

        Assert.Equal(1, firstNotifications);
        Assert.Equal(0, secondNotifications);
        Assert.Equal("Uzamknout", second.Strings.Lock);
        Assert.Equal(originalCulture, CultureInfo.CurrentCulture);
        Assert.Equal(originalUiCulture, CultureInfo.CurrentUICulture);
    }

    [Fact]
    public async Task ConcurrentReadersUseTheirOwnInstancesDuringLanguageChanges()
    {
        var switching = new LocalizationService("en");
        var finnish = new LocalizationService("fi-FI");
        var czech = new LocalizationService("cs-CZ");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var writer = Task.Run(async () =>
        {
            await start.Task;
            for (var index = 0; index < 512; index++)
            {
                switching.SetLanguage(index % 2 == 0 ? "sk-SK" : "en");
                await Task.Yield();
            }
        });
        var readers = new Task[4];
        for (var reader = 0; reader < readers.Length; reader++)
        {
            readers[reader] = Task.Run(async () =>
            {
                await start.Task;
                for (var index = 0; index < 512; index++)
                {
                    Assert.Equal("lukittu", finnish.Strings.Locked);
                    Assert.Equal("uzamčený", czech.Strings.Locked);
                    Assert.Contains(switching.Strings.Locked, new[] { "locked", "uzamknutý" });
                    await Task.Yield();
                }
            });
        }

        start.SetResult();
        await Task.WhenAll(Task.WhenAll(readers), writer);
    }

    [Fact]
    public void FormattingUsesSelectedCultureEvenWhenCallerUsesAnotherCulture()
    {
        var english = new LocalizationService("en-US");
        var finnish = new LocalizationService("fi-FI");

        // The current RESX strings have no format items. A missing key exercises the
        // existing bracketed fallback, which is passed through the same formatter.
        const string key = "test-{0:0.0}";
        Assert.Equal("[test-1.5]", english.GetFormattedString(key, 1.5));
        Assert.Equal("[test-1,5]", finnish.GetFormattedString(key, 1.5));
        Assert.Equal("[test-{0:0.0}]", finnish.GetFormattedString(key));
    }
}
