using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PDFPass.Controls;
using PDFPass.Input;
using PDFPass.Localization;
using PDFPass.Main;
using PDFPass.Preferences;
using Xunit;

namespace PDFPass.Tests;

public sealed class LocalizationUiTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("pdfpass-localization-");

    [Fact]
    public Task LanguageChangeRefreshesOnlyFormsUsingThatLocalization() => RunOnStaAsync(() =>
    {
        var ambientCulture = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentCulture = ambientCulture;
        CultureInfo.CurrentUICulture = ambientCulture;

        var localization = new LocalizationService("en");
        var otherLocalization = new LocalizationService("cs-CZ");
        var settings = new SettingsState { language = "en" };
        var store = new JsonSettingsStore(Path.Combine(_directory.FullName, "settings.json"));
        var persistence = new WindowsSettings(store, null);
        using var main = new TestMain(settings, persistence, localization);
        using var otherMain = new FrmMain(new SettingsState { language = "cs-CZ" },
            new WindowsSettings(null, null), otherLocalization);
        using var prompt = new FrmInputBox(localization);

        var mainSettingsButton = FindControl<Button>(main, "btnSettings");
        var otherSettingsButton = FindControl<Button>(otherMain, "btnSettings");
        var mainInputGroup = FindControl<GroupBox>(main, "groupBox1");
        var ownerPassword = FindControl<PasswordTextBox>(main, "txtOwnerPassword");
        var revealButton = Assert.Single(ownerPassword.Controls.OfType<Button>());
        var promptConfirmButton = FindControl<Button>(prompt, "btnOK");
        var promptInput = FindControl<PasswordTextBox>(prompt, "txtInput");
        Assert.Equal("Settings", mainSettingsButton.Text);
        Assert.Equal("SOURCE FILE", mainInputGroup.Text);
        Assert.Equal("Show password", revealButton.AccessibleName);
        Assert.Equal("Nastavení", otherSettingsButton.Text);
        Assert.Equal("Save", promptConfirmButton.Text);
        Assert.Equal("(enter password)", promptInput.PlaceholderText);

        main.ClickLanguage("Suomi");

        Assert.Equal("fi-FI", store.ReadPreferences().language);
        Assert.Equal("fi-FI", localization.Culture.Name);
        Assert.Equal("Asetukset", mainSettingsButton.Text);
        Assert.Equal("LÄHDETIEDOSTO", mainInputGroup.Text);
        Assert.Equal("Näytä salasana", revealButton.AccessibleName);
        Assert.Equal("Nastavení", otherSettingsButton.Text);
        Assert.Equal("Tallenna", promptConfirmButton.Text);
        Assert.Equal("(anna salasana)", promptInput.PlaceholderText);

        using var preferences = new FrmSettings(settings, persistence, localization);
        Assert.Equal("Tallenna", FindControl<Button>(preferences, "btnOK").Text);
        Assert.Equal(ambientCulture, CultureInfo.CurrentCulture);
        Assert.Equal(ambientCulture, CultureInfo.CurrentUICulture);
    });

    [Fact]
    public Task SelectedWatermarkPresetRefreshesWhenTheFirstPresetHasTheSameTranslation() => RunOnStaAsync(() =>
    {
        var localization = new LocalizationService("sk-SK");
        var settings = new SettingsState { language = "sk-SK" };
        using var main = new FrmMain(settings, new WindowsSettings(null, null), localization);
        var watermark = FindControl<ComboBox>(main, "cmbWatermark");
        Assert.Equal("VZOR", watermark.Items[0]);
        watermark.SelectedIndex = 1;
        Assert.Equal("KÓPIA", watermark.SelectedItem);

        localization.SetLanguage("cs-CZ");

        Assert.Equal("VZOR", watermark.Items[0]);
        Assert.Equal(1, watermark.SelectedIndex);
        Assert.Equal("KOPIE", watermark.SelectedItem);
        Assert.Equal("DŮVĚRNÉ", watermark.Items[2]);

        watermark.SelectedIndex = -1;
        watermark.Text = "Fixture watermark";
        localization.SetLanguage("en");
        Assert.Equal("Fixture watermark", watermark.Text);
    });

    [Fact]
    public Task BackgroundLanguageChangeRefreshesControlsOnTheFormThread() => RunOnStaAsync(() =>
    {
        var localization = new LocalizationService("en");
        var settings = new SettingsState { language = "en" };
        using var main = new FrmMain(settings, new WindowsSettings(null, null), localization);
        var settingsButton = FindControl<Button>(main, "btnSettings");
        var formThread = Environment.CurrentManagedThreadId;
        var refreshThread = 0;
        settingsButton.TextChanged += (_, _) => Volatile.Write(ref refreshThread, Environment.CurrentManagedThreadId);

        var change = Task.Run(() => localization.SetLanguage("fi-FI"));
        Assert.True(SpinWait.SpinUntil(() => change.IsCompleted, TimeSpan.FromSeconds(5)));
        Assert.True(change.IsCompletedSuccessfully, change.Exception?.ToString());
        Assert.Equal(0, Volatile.Read(ref refreshThread));

        Application.DoEvents();

        Assert.Equal(formThread, Volatile.Read(ref refreshThread));
        Assert.Equal("Asetukset", settingsButton.Text);
    });

    [Fact]
    public Task SettingsCanCloseWhileCredentialReadIsPending() => RunOnStaAsync(() =>
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var returned = new ManualResetEventSlim();
        var settings = new SettingsState { owner_password = "original-fixture" };
        var persistence = new WindowsSettings(null, new SlowSecretStore(entered, release, returned));
        using var dialog = new FrmSettings(settings, persistence, new LocalizationService("en"));
        try
        {
            dialog.Show();
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(FindControl<Button>(dialog, "btnCancel").Enabled);
            Assert.False(FindControl<Button>(dialog, "btnOK").Enabled);
            FindControl<Button>(dialog, "btnCancel").PerformClick();
            Assert.False(dialog.Visible);

            release.Set();
            Assert.True(returned.Wait(TimeSpan.FromSeconds(5)));
            Application.DoEvents();
            Assert.Equal("original-fixture", settings.owner_password);
        }
        finally
        {
            release.Set();
        }
    });

    private sealed class SlowSecretStore(ManualResetEventSlim entered, ManualResetEventSlim release,
        ManualResetEventSlim returned) : ISecretStore
    {
        public string? ReadOwnerPassword()
        {
            entered.Set();
            if (!release.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException();
            returned.Set();
            return "late-fixture";
        }

        public string UpdateOwnerPassword(Func<string?, string> update) =>
            throw new InvalidOperationException("The fixture should only read credentials.");
    }

    public void Dispose() => _directory.Delete(recursive: true);

    private sealed class TestMain(SettingsState settings, WindowsSettings persistence, LocalizationService localization)
        : FrmMain(settings, persistence, localization)
    {
        public void ClickLanguage(string accessibleName)
        {
            var panel = FindControl<FlowLayoutPanel>(this, "languagePanel");
            var button = Assert.Single(panel.Controls.OfType<Button>(), b => b.AccessibleName == accessibleName);
            InvokeOnClick(button, EventArgs.Empty);
        }
    }

    private static T FindControl<T>(Control parent, string name) where T : Control =>
        Assert.IsAssignableFrom<T>(Assert.Single(parent.Controls.Find(name, searchAllChildren: true)));

    private static Task RunOnStaAsync(Action action)
    {
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action();
                completed.SetResult();
            }
            catch (Exception exception)
            {
                completed.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completed.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }
}
