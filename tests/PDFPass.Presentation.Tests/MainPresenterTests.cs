using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Layout;
using iText.Layout.Element;
using PDFPass.Main;
using PDFPass.Pdf;
using PDFPass.Preferences;
using PDFPass.Resources;
using Xunit;

namespace PDFPass.Presentation.Tests;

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
        _previousSettings.Write("language", Settings.language);
        Settings.Load(new MemorySettingsStore());
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task ShowSettingsAsync_RefreshesViewAfterDialogCloses()
    {
        var calls = new List<string>();
        var view = new MainView(calls);
        var pendingDialog = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        view.SettingsDialog = pendingDialog.Task;
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        var operation = presenter.ShowSettingsAsync();

        Assert.Equal(["settings"], calls);
        pendingDialog.SetResult();
        await operation;
        Assert.Equal(["settings", "refresh:False"], calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EncryptAsync_UsesOverwriteDecisionForTheOriginalDestination(bool confirm)
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "existing.pdf");
        var otherOutput = Path.Combine(_directory, "other.pdf");
        WritePdf(input);
        File.WriteAllText(output, "existing content");
        File.WriteAllText(otherOutput, "other content");

        var calls = new List<string>();
        var pendingDialog = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var view = new MainView(calls)
        {
            InputFile = input,
            OutputFile = output,
            UserPassword = "reader",
            OverwriteDialog = pendingDialog.Task
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        var operation = presenter.EncryptAsync();

        Assert.Equal(["overwrite"], calls);
        Assert.Equal("existing content", File.ReadAllText(output));
        view.OutputFile = otherOutput;
        pendingDialog.SetResult(confirm);
        await operation;

        if (confirm)
        {
            Assert.True(PdfUtils.IsPasswordCorrect(output, "reader"));
        }
        else
        {
            Assert.Equal("existing content", File.ReadAllText(output));
        }
        Assert.Equal("other content", File.ReadAllText(otherOutput));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DesktopEncryption_WritesConfiguredAlgorithmMetadataAndPermissions(bool usePresenter)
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
        WritePdf(input);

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
            var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));
            await presenter.EncryptAsync();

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

    [Theory]
    [InlineData(false, "missing")]
    [InlineData(true, "missing")]
    [InlineData(false, "same")]
    [InlineData(true, "same")]
    [InlineData(false, "password")]
    [InlineData(true, "password")]
    public async Task ProcessAsync_RejectsInvalidInputBeforeWriting(bool decrypt, string invalidInput)
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "output.pdf");
        if (invalidInput != "missing")
        {
            WritePdf(input);
        }

        var calls = new List<string>();
        var view = new MainView(calls)
        {
            InputFile = $"  {input}  ",
            OutputFile = invalidInput == "same"
                ? Path.Combine(_directory, ".", "input.pdf")
                : $"  {output}  ",
            UserPassword = invalidInput == "password" ? (decrypt ? "" : "  ") : "reader"
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await (decrypt ? presenter.DecryptAsync() : presenter.EncryptAsync());

        var expected = invalidInput switch
        {
            "missing" => Strings.SourceFileDoesNotExist,
            "same" => Strings.SourceAndDestinationSame,
            _ => Strings.NoPasswordEntered
        };
        Assert.Equal([$"error:{expected}"], calls);
        Assert.Equal(input, view.InputFile);
        Assert.False(File.Exists(output));
        if (invalidInput != "missing")
        {
            Assert.Equal(PdfEncryptionStatus.Unencrypted, PdfUtils.GetEncryption(input));
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("wrong", null)]
    [InlineData("reader", null)]
    [InlineData("reader", "wrong")]
    public async Task EncryptAsync_StopsOnCancelledOrMismatchedConfirmation(string? readerReply, string? ownerReply)
    {
        Settings.password_confirm = true;
        var calls = new List<string>();
        var view = new MainView(calls)
        {
            InputFile = Path.Combine(_directory, "input.pdf"),
            OutputFile = Path.Combine(_directory, "output.pdf"),
            UserPassword = "reader",
            OwnerPassword = "owner"
        };
        WritePdf(view.InputFile);
        view.PasswordReplies.Enqueue(readerReply);
        if (readerReply == view.UserPassword)
        {
            view.PasswordReplies.Enqueue(ownerReply);
        }
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.EncryptAsync();

        var expected = new List<string> { PasswordPrompt(Strings.ConfirmReadingPasswordTitle, Strings.ConfirmReadingPassword) };
        if (readerReply == view.UserPassword)
        {
            expected.Add(PasswordPrompt(Strings.ConfirmOwnerPasswordTitle, Strings.OwnerPasswordSetConfirm));
            if (ownerReply != null)
            {
                expected.Add($"error:{Strings.OwnerPasswordMismatch}");
            }
        }
        else if (readerReply != null)
        {
            expected.Add($"error:{Strings.PasswordsMismatch}");
        }
        Assert.Equal(expected, calls);
        Assert.False(File.Exists(view.OutputFile));
    }

    [Theory]
    [InlineData("", true, false)]
    [InlineData("", false, true)]
    [InlineData("owner", false, false)]
    [InlineData("owner", true, true)]
    public async Task EncryptAsync_HonorsPasswordWarningDecision(string readerPassword, bool yes, bool writesOutput)
    {
        var calls = new List<string>();
        var view = new MainView(calls)
        {
            InputFile = Path.Combine(_directory, "input.pdf"),
            OutputFile = Path.Combine(_directory, "output.pdf"),
            UserPassword = readerPassword,
            OwnerPassword = "owner",
            WarningReply = yes
        };
        WritePdf(view.InputFile);
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.EncryptAsync();

        var warning = readerPassword.Length == 0 ? Strings.NoReadingPasswordWarning : Strings.MatchingPasswordsWarning;
        if (writesOutput)
        {
            Assert.Equal([$"warning:{warning}", Strings.StatusEncrypting, Strings.StatusCompleted], calls);
            Assert.True(PdfUtils.IsPasswordWithFullPermissions(view.OutputFile, "owner"));
        }
        else
        {
            Assert.Equal([$"warning:{warning}"], calls);
            Assert.False(File.Exists(view.OutputFile));
        }
    }

    [Fact]
    public async Task InputFileChangedAsync_ReplacesSuggestionsAndPreservesCustomOutput()
    {
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = Path.Combine(_directory, "first.pdf") };
        WritePdf(view.InputFile);
        var second = Path.Combine(_directory, "second.pdf");
        WritePdf(second);
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.InitializeAsync();
        Assert.Equal(Path.Combine(_directory, $"first-{Strings.Encrypted}.pdf"), view.OutputFile);

        view.InputFile = second;
        await presenter.InputFileChangedAsync();
        Assert.Equal(Path.Combine(_directory, $"second-{Strings.Encrypted}.pdf"), view.OutputFile);

        var custom = Path.Combine(_directory, "custom.pdf");
        view.OutputFile = custom;
        view.InputFile = Path.Combine(_directory, "first.pdf");
        await presenter.InputFileChangedAsync();
        Assert.Equal(custom, view.OutputFile);

        view.OutputFile = view.InputFile;
        await presenter.InputFileChangedAsync();
        Assert.Equal(Path.Combine(_directory, $"first-{Strings.Encrypted}.pdf"), view.OutputFile);
        Assert.Equal(["refresh:False", "refresh:False", "refresh:False", "refresh:False"], calls);
    }

    [Fact]
    public async Task InputFileChangedAsync_ReportsDamagedPdfAndClearsInput()
    {
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = Path.Combine(_directory, "damaged.pdf") };
        File.WriteAllText(view.InputFile, "Invalid PDF");
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.InputFileChangedAsync();

        Assert.Equal([$"error:{Strings.FileNotPdfOrDamaged}", "refresh:False"], calls);
        Assert.Empty(view.InputFile);
        Assert.Empty(view.OutputFile);
    }

    [Fact]
    public async Task Presenter_RoundTripsPdfThroughEncryptionAndDecryption()
    {
        const string text = "Portable presentation round trip";
        const string readerPassword = "reader-ž";
        const string ownerPassword = "owner-密碼";
        var preferences = new MemorySettingsStore();
        preferences.Write("password_confirm", true);
        preferences.Write("confirmation_dialog_after", true);
        preferences.Write("open_after", true);
        preferences.WriteOwnerPassword(ownerPassword);
        Settings.Load(preferences);

        var calls = new List<string>();
        var input = Path.Combine(_directory, "input.pdf");
        using (var document = new Document(new PdfDocument(new PdfWriter(input))))
        {
            document.Add(new Paragraph(text));
        }
        var view = new MainView(calls) { InputFile = input, UserPassword = readerPassword, EncryptOnStart = true };
        view.PasswordReplies.Enqueue(readerPassword);
        view.PasswordReplies.Enqueue(ownerPassword);
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.InitializeAsync();

        var encrypted = Path.Combine(_directory, $"input-{Strings.Encrypted}.pdf");
        Assert.Equal(encrypted, view.OutputFile);
        Assert.Equal(ownerPassword, view.OwnerPassword);
        Assert.Equal([
            "refresh:False",
            PasswordPrompt(Strings.ConfirmReadingPasswordTitle, Strings.ConfirmReadingPassword),
            PasswordPrompt(Strings.ConfirmOwnerPasswordTitle, Strings.OwnerPasswordSetConfirm),
            Strings.StatusEncrypting,
            Strings.StatusCompleted,
            $"info:{Strings.EncryptionSuccessful}",
            $"open:{encrypted}"
        ], calls);
        Assert.Equal(PdfEncryptionStatus.OpenPasswordRequired, PdfUtils.GetEncryption(encrypted));

        calls.Clear();
        view.InputFile = encrypted;
        await presenter.InputFileChangedAsync();
        var decrypted = Path.Combine(_directory, $"input-{Strings.Decrypted}.pdf");
        Assert.Equal(decrypted, view.OutputFile);
        Assert.Equal(["refresh:True"], calls);

        calls.Clear();
        view.UserPassword = "wrong";
        await presenter.DecryptAsync();
        Assert.Equal([$"error:{Strings.IncorrectPassword}"], calls);
        Assert.False(File.Exists(decrypted));

        calls.Clear();
        view.UserPassword = readerPassword;
        await presenter.DecryptAsync();
        Assert.Equal([$"info:{Strings.OwnerPasswordRequired}"], calls);
        Assert.False(File.Exists(decrypted));

        calls.Clear();
        view.UserPassword = ownerPassword;
        await presenter.DecryptAsync();
        Assert.Equal([Strings.StatusDecrypting, Strings.StatusCompleted, $"open:{decrypted}"], calls);

        using var pdf = new PdfDocument(new PdfReader(decrypted));
        Assert.Equal(PdfEncryptionStatus.Unencrypted, PdfUtils.GetEncryption(decrypted));
        Assert.Equal(1, pdf.GetNumberOfPages());
        Assert.Equal(text, PdfTextExtractor.GetTextFromPage(pdf.GetPage(1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("reader-password")]
    public async Task Recovery_RequiresTheOpenPasswordAndPreservesTheOriginal(string openPassword)
    {
        const string text = "Recovery preserves document content";
        var input = Path.Combine(_directory, "protected.pdf");
        var output = Path.Combine(_directory, "recovered.pdf");
        var properties = PdfUtils.CreateEncryptionWriterProperties(openPassword, "owner-password", 0,
            EncryptionConstants.ENCRYPTION_AES_256);
        using (var document = new Document(new PdfDocument(new PdfWriter(input, properties))))
        {
            document.Add(new Paragraph(text));
        }
        var sourceBytes = File.ReadAllBytes(input);
        Assert.False(PdfUtils.IsPasswordWithFullPermissions(input, openPassword));
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input, OutputFile = output, UserPassword = "wrong" };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls));

        await presenter.DecryptAsync(recovery: true);

        Assert.Equal([$"error:{Strings.IncorrectPassword}"], calls);
        Assert.False(File.Exists(output));

        calls.Clear();
        view.UserPassword = openPassword;
        await presenter.DecryptAsync(recovery: true);

        Assert.Equal([Strings.StatusRecovering, Strings.StatusCompleted], calls);
        Assert.Equal(sourceBytes, File.ReadAllBytes(input));
        using var pdf = new PdfDocument(new PdfReader(output));
        Assert.False(pdf.GetReader().IsEncrypted());
        Assert.Equal(1, pdf.GetNumberOfPages());
        Assert.Equal(text, PdfTextExtractor.GetTextFromPage(pdf.GetPage(1)));
    }

    private static string PasswordPrompt(string title, string prompt, bool allowPasswordReveal = false) =>
        $"password:{title}:{prompt}:{allowPasswordReveal}";

    private static void WritePdf(string path)
    {
        using var document = new PdfDocument(new PdfWriter(path));
        document.AddNewPage();
    }

    public void Dispose()
    {
        Settings.Load(_previousSettings);
        Directory.Delete(_directory, recursive: true);
    }

    private sealed class MainView(List<string> calls) : IMainView, IMainDialogs
    {
        public string InputFile { get; set; } = "";
        public string OutputFile { get; set; } = "";
        public string UserPassword { get; set; } = "";
        public string? OwnerPassword { get; set; }
        public bool WatermarkEnabled { get; set; }
        public int WatermarkOpacityPercent => 20;
        public string WatermarkText { get; set; } = "";
        public bool EncryptOnStart { get; set; }

        public Task SettingsDialog { get; set; } = Task.CompletedTask;
        public Task<bool>? OverwriteDialog { get; set; }
        public bool? WarningReply { get; set; }
        public Queue<string?> PasswordReplies { get; } = new();

        public Task ShowErrorAsync(string message)
        {
            calls.Add($"error:{message}");
            return Task.CompletedTask;
        }
        public Task<bool> ShowWarningAsync(string message)
        {
            calls.Add($"warning:{message}");
            return Task.FromResult(WarningReply ?? throw new InvalidOperationException("Unexpected warning."));
        }
        public Task ShowInfoAsync(string message)
        {
            calls.Add($"info:{message}");
            return Task.CompletedTask;
        }
        public Task ShowSettingsAsync()
        {
            calls.Add("settings");
            return SettingsDialog;
        }

        public void SetStatus(string message) => calls.Add(message);
        public void UpdateView(bool isInputEncrypted) => calls.Add($"refresh:{isInputEncrypted}");
        public void Close() => calls.Add("close");
        public Task<bool> ConfirmOverwriteAsync()
        {
            calls.Add("overwrite");
            return OverwriteDialog ?? throw new InvalidOperationException("Unexpected overwrite prompt.");
        }
        public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false)
        {
            calls.Add(PasswordPrompt(title, prompt, allowPasswordReveal));
            return Task.FromResult(PasswordReplies.Dequeue());
        }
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
