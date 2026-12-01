using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using iText.Kernel.Pdf;
using PDFPass.Main;
using PDFPass.Pdf;
using PDFPass.Preferences;
using PDFPass.Resources;
using Xunit;

namespace PDFPass.Tests;

public sealed class MainPresenterTests : IDisposable
{
    private const int OptionalPermissions = EncryptionConstants.ALLOW_PRINTING |
        EncryptionConstants.ALLOW_MODIFY_CONTENTS | EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS |
        EncryptionConstants.ALLOW_COPY | EncryptionConstants.ALLOW_FILL_IN |
        EncryptionConstants.ALLOW_ASSEMBLY | EncryptionConstants.ALLOW_SCREENREADERS;

    private readonly MemorySettingsStore _previousSettings = new();
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"PDFPass.Tests-{Guid.NewGuid():N}");

    public MainPresenterTests()
    {
        Settings.Save(_previousSettings);
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void SettingsClick_ShowsSettingsBeforeRefreshingView()
    {
        var calls = new List<string>();
        var view = new MainView(calls);
        _ = new MainPresenter(view, new MainModel(), new OutputShell(calls));

        view.ClickSettings();

        Assert.Equal(["settings", "refresh:False"], calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DesktopEncryption_WritesConfiguredAlgorithmMetadataAndPermissions(bool usePresenter)
    {
        var calls = new List<string>();
        var preferences = new MemorySettingsStore();
        preferences.Write("encryption_type", (int)Settings.EncryptionType.AES_128);
        preferences.Write("allow_copying", true);
        preferences.Write("allow_degraded_printing", true);
        preferences.Write("run_after", true);
        preferences.Write("run_after_file", "fixture-command.exe");
        preferences.Write("run_after_arguments", "--fixture");
        preferences.Write("open_after", true);
        preferences.Write("show_folder_after", true);
        preferences.Write("close_after", true);
        Settings.Load(preferences);

        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "output file.pdf");
        using (var document = new PdfDocument(new PdfWriter(input)))
        {
            document.AddNewPage();
        }

        const string userPassword = "reader-ž";
        const string ownerPassword = "owner-密碼";
        if (usePresenter)
        {
            var view = new MainView(calls)
            {
                InputFile = input,
                OutputFile = output,
                UserPassword = userPassword,
                OwnerPassword = ownerPassword
            };
            _ = new MainPresenter(view, new MainModel(), new OutputShell(calls));
            view.ClickEncrypt();

            Assert.Equal([
                Strings.StatusEncrypting,
                Strings.StatusCompleted,
                $"run:fixture-command.exe:--fixture {output}",
                $"open:{output}",
                $"reveal:{output}",
                "close"
            ], calls);
        }
        else
        {
            var result = new PdfFileProcessor().Encrypt(input, output, userPassword, ownerPassword, false, "");
            Assert.True(result.Success);
        }

        using var reader = new PdfReader(output, new ReaderProperties().SetPassword(Encoding.UTF8.GetBytes(userPassword)));
        using var encrypted = new PdfDocument(reader);
        Assert.False(reader.IsOpenedWithFullPermission());
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_128 | EncryptionConstants.DO_NOT_ENCRYPT_METADATA,
            reader.GetCryptoMode());
        Assert.Equal(EncryptionConstants.ALLOW_COPY | EncryptionConstants.ALLOW_DEGRADED_PRINTING,
            reader.GetPermissions() & OptionalPermissions);
        Assert.True(PdfUtils.IsPasswordWithFullPermissions(output, ownerPassword));
    }

    public void Dispose()
    {
        Settings.Load(_previousSettings);
        Directory.Delete(_directory, recursive: true);
    }

    private sealed class MainView(List<string> calls) : IMainView
    {
        public string InputFile { get; set; } = "";
        public string OutputFile { get; set; } = "";
        public string UserPassword { get; set; } = "";
        public string? OwnerPassword { get; set; }
        public bool WatermarkEnabled { get; set; }
        public int WatermarkOpacityPercent => 20;
        public string WatermarkText { get; set; } = "";
        public bool EncryptOnStart { get; set; }

        public event EventHandler? EncryptClick;
        public event EventHandler? SettingsClick;
        public event EventHandler? DecryptClick { add { } remove { } }
        public event EventHandler? DefaultOwnerPasswordClick { add { } remove { } }
        public event EventHandler? GeneratePasswordClick { add { } remove { } }
        public event EventHandler? InputFileChanged { add { } remove { } }
        public event EventHandler? CloseClick { add { } remove { } }

        public void ClickEncrypt() => EncryptClick?.Invoke(this, EventArgs.Empty);
        public void ClickSettings() => SettingsClick?.Invoke(this, EventArgs.Empty);
        public void ShowError(string message) => throw new InvalidOperationException(message);
        public bool ShowWarning(string message) => throw new InvalidOperationException(message);
        public void ShowInfo(string message) => throw new InvalidOperationException(message);
        public void ShowSettings() => calls.Add("settings");
        public void SetStatus(string message) => calls.Add(message);
        public void UpdateView(bool isInputEncrypted) => calls.Add($"refresh:{isInputEncrypted}");
        public void CloseForm() => calls.Add("close");
        public void SetPresenter(MainPresenter presenter) { }
        public bool ConfirmOverwrite() => throw new InvalidOperationException("Unexpected overwrite prompt.");
        public string? PromptForPassword(string title, string prompt, bool allowPasswordReveal = false) =>
            throw new InvalidOperationException("Unexpected password prompt.");
    }

    private sealed class OutputShell(List<string> calls) : IOutputShell
    {
        public void RunCommand(string fileName, string arguments) => calls.Add($"run:{fileName}:{arguments}");
        public void OpenFile(string path) => calls.Add($"open:{path}");
        public void RevealFile(string path) => calls.Add($"reveal:{path}");
    }

    private sealed class MemorySettingsStore : ISettingsStore
    {
        private readonly Dictionary<string, object> _values = new();
        private string _ownerPassword = "";

        public object Read(string name, object defaultValue) => _values.GetValueOrDefault(name, defaultValue);
        public void Write(string name, bool value) => _values[name] = value;
        public void Write(string name, int value) => _values[name] = value;
        public void Write(string name, string value) => _values[name] = value;
        public string ReadOwnerPassword() => _ownerPassword;
        public void WriteOwnerPassword(string password) => _ownerPassword = password;
    }
}
