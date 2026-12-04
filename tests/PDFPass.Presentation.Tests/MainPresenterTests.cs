using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Layout;
using iText.Layout.Element;
using PDFPass.Infrastructure;
using PDFPass.Localization;
using PDFPass.Main;
using PDFPass.Pdf;
using PDFPass.Preferences;
using PDFPass.Resources;
using Xunit;

namespace PDFPass.Presentation.Tests;

public sealed class MainPresenterTests : IDisposable
{
    private static readonly PdfUtils Pdf = new(new PdfFileSystem());
    private static readonly DesktopPdfOperations PdfOperations = new(Pdf);
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);
    private const int OptionalPermissions = EncryptionConstants.ALLOW_PRINTING |
        EncryptionConstants.ALLOW_MODIFY_CONTENTS | EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS |
        EncryptionConstants.ALLOW_COPY | EncryptionConstants.ALLOW_FILL_IN |
        EncryptionConstants.ALLOW_ASSEMBLY | EncryptionConstants.ALLOW_SCREENREADERS;

    private readonly SettingsState _settings = new();
    private readonly LocalizationService _localization = new("en");
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"PDFPass.Tests-{Guid.NewGuid():N}");

    private Strings Localized => _localization.Strings;

    public MainPresenterTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task ShowSettingsAsync_RefreshesViewAfterDialogCloses()
    {
        var calls = new List<string>();
        var view = new MainView(calls);
        var pendingDialog = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        view.SettingsDialog = pendingDialog.Task;
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        var operation = presenter.ShowSettingsAsync();

        Assert.Equal(["settings"], calls);
        pendingDialog.SetResult();
        await operation;
        Assert.Equal(["settings", "refresh:False"], calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LockAsync_UsesOverwriteDecisionForTheOriginalDestination(bool confirm)
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "existing.pdf");
        var otherOutput = Path.Combine(_directory, "other.pdf");
        WritePdf(input);
        File.WriteAllText(output, "existing content");
        File.WriteAllText(otherOutput, "other content");

        var calls = new List<string>();
        var pendingDialog = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var overwriteRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var view = new MainView(calls)
        {
            InputFile = input,
            OutputFile = output,
            UserPassword = "reader",
            OverwriteDialog = pendingDialog.Task,
            OverwriteRequested = overwriteRequested
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        var operation = presenter.LockAsync();

        try
        {
            await overwriteRequested.Task.WaitAsync(TestTimeout);
            Assert.Equal(["overwrite"], calls);
            Assert.Equal([true], view.BusyChanges);
            await presenter.ShowSettingsAsync().WaitAsync(TestTimeout);
            Assert.Equal(["overwrite"], calls);
            Assert.Equal("existing content", File.ReadAllText(output));
            view.OutputFile = otherOutput;
        }
        finally
        {
            pendingDialog.SetResult(confirm);
        }
        await operation;

        Assert.Equal([true, false], view.BusyChanges);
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
    public async Task LockAsync_PinsRelativePathsAcrossWorkingDirectoryChanges(bool lockOnStart)
    {
        var otherDirectory = Directory.CreateDirectory(Path.Combine(_directory, "other")).FullName;
        const string inputName = "input.pdf";
        const string outputName = "existing.pdf";
        var output = Path.Combine(_directory, outputName);
        var otherOutput = Path.Combine(otherDirectory, outputName);
        WritePdf(Path.Combine(_directory, inputName));
        WritePdf(Path.Combine(otherDirectory, inputName));
        File.WriteAllText(output, "existing output");
        File.WriteAllText(otherOutput, "unrelated output");

        var pendingOverwrite = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var overwriteRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string>();
        var view = new MainView(calls)
        {
            InputFile = inputName,
            OutputFile = outputName,
            UserPassword = "reader",
            LockOnStart = lockOnStart,
            OverwriteDialog = pendingOverwrite.Task,
            OverwriteRequested = overwriteRequested,
            ObserveCall = call =>
            {
                if (lockOnStart && call == "refresh:False")
                    Directory.SetCurrentDirectory(otherDirectory);
            }
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            new SettingsState { open_after = true }, _localization, PdfOperations);

        var previousDirectory = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(_directory);
            // The working directory can have a different spelling than the temp path on macOS.
            var expectedOpenPath = Path.Combine(Directory.GetCurrentDirectory(), outputName);
            var operation = lockOnStart ? presenter.InitializeAsync() : presenter.LockAsync();
            try
            {
                await overwriteRequested.Task.WaitAsync(TestTimeout);
                Directory.SetCurrentDirectory(otherDirectory);
                pendingOverwrite.SetResult(true);
            }
            finally
            {
                pendingOverwrite.TrySetResult(false);
                await operation.WaitAsync(TestTimeout);
            }

            Assert.Equal("unrelated output", File.ReadAllText(otherOutput));
            Assert.True(PdfUtils.IsPasswordCorrect(output, "reader"));
            Assert.Contains($"open:{expectedOpenPath}", calls);
            Assert.Equal(inputName, view.InputFile);
            Assert.Equal(outputName, view.OutputFile);
        }
        finally
        {
            Directory.SetCurrentDirectory(previousDirectory);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DesktopLock_WritesConfiguredAlgorithmMetadataAndPermissions(bool usePresenter)
    {
        var calls = new List<string>();
        var preferences = new MemorySettingsStore();
        preferences.Write("encryption_type", (int)LockAlgorithm.AES_128);
        preferences.Write("allow_copying", true);
        preferences.Write("allow_degraded_printing", true);
        preferences.Write("run_after", true);
        preferences.Write("run_after_file", "fixture-command.exe");
        preferences.Write("run_after_arguments", "--fixture");
        preferences.Write("open_after", true);
        preferences.Write("show_folder_after", true);
        preferences.Write("close_after", true);
        _settings.Load(preferences);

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
            var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
                _settings, _localization, PdfOperations);
            await presenter.LockAsync();

            Assert.Equal([
                Localized.StatusLocking,
                Localized.StatusCompleted,
                $"run:fixture-command.exe:--fixture:{output}",
                $"open:{output}",
                $"reveal:{output}",
                "close"
            ], calls);
        }
        else
        {
            var result = new PdfFileProcessor(_settings, _localization, Pdf)
                .Lock(input, output, userPassword, ownerPassword, false, "");
            Assert.True(result.Success);
        }

        using var reader = new PdfReader(output, new ReaderProperties().SetPassword(Encoding.UTF8.GetBytes(userPassword)));
        using var locked = new PdfDocument(reader);
        Assert.False(reader.IsOpenedWithFullPermission());
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_128 | EncryptionConstants.DO_NOT_ENCRYPT_METADATA,
            reader.GetCryptoMode());
        Assert.Equal(EncryptionConstants.ALLOW_COPY | EncryptionConstants.ALLOW_DEGRADED_PRINTING,
            reader.GetPermissions() & OptionalPermissions);
        Assert.True(PdfUtils.IsPasswordWithFullPermissions(output, ownerPassword));
    }

    [Fact]
    public void PdfFileProcessorsUseIndependentSettings()
    {
        var firstState = new SettingsState { lock_algorithm = LockAlgorithm.AES_128, lock_metadata = true };
        var secondState = new SettingsState { lock_metadata = true };
        var firstProcessor = new PdfFileProcessor(firstState, _localization, Pdf);
        var secondProcessor = new PdfFileProcessor(secondState, _localization, Pdf);
        firstState.allow_copying = true;

        var input = Path.Combine(_directory, "input.pdf");
        var firstOutput = Path.Combine(_directory, "first.pdf");
        var secondOutput = Path.Combine(_directory, "second.pdf");
        WritePdf(input);
        const string userPassword = "reader-fixture";
        const string ownerPassword = "owner-fixture";

        Assert.True(firstProcessor.Lock(input, firstOutput, userPassword, ownerPassword, false, "").Success);
        Assert.True(secondProcessor.Lock(input, secondOutput, userPassword, ownerPassword, false, "").Success);

        var readerProperties = new ReaderProperties().SetPassword(Encoding.UTF8.GetBytes(userPassword));
        using var firstReader = new PdfReader(firstOutput, readerProperties);
        using var firstPdf = new PdfDocument(firstReader);
        using var secondReader = new PdfReader(secondOutput, readerProperties);
        using var secondPdf = new PdfDocument(secondReader);
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_128, firstReader.GetCryptoMode());
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_256, secondReader.GetCryptoMode());
        Assert.Equal(EncryptionConstants.ALLOW_COPY, firstReader.GetPermissions() & OptionalPermissions);
        Assert.Equal(0, secondReader.GetPermissions() & OptionalPermissions);
    }

    [Theory]
    [InlineData(false, "missing")]
    [InlineData(true, "missing")]
    [InlineData(false, "same")]
    [InlineData(true, "same")]
    [InlineData(false, "password")]
    [InlineData(true, "password")]
    public async Task ProcessAsync_RejectsInvalidInputBeforeWriting(bool unlock, string invalidInput)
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
            UserPassword = invalidInput == "password" ? (unlock ? "" : "  ") : "reader"
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await (unlock ? presenter.UnlockAsync() : presenter.LockAsync());

        var expected = invalidInput switch
        {
            "missing" => Localized.SourceFileDoesNotExist,
            "same" => Localized.SourceAndDestinationSame,
            _ => Localized.NoPasswordEntered
        };
        Assert.Equal([$"error:{expected}"], calls);
        Assert.Equal(invalidInput == "same" ? Localized.InvalidFilePathsStatus : null, view.LastDialogStatus);
        Assert.Equal(input, view.InputFile);
        Assert.False(File.Exists(output));
        if (invalidInput != "missing")
        {
            Assert.Equal(PdfLockStatus.Unlocked, PdfUtils.GetLockStatus(input));
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("wrong", null)]
    [InlineData("reader", null)]
    [InlineData("reader", "wrong")]
    public async Task LockAsync_StopsOnCancelledOrMismatchedConfirmation(string? readerReply, string? ownerReply)
    {
        _settings.password_confirm = true;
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
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.LockAsync();

        var expected = new List<string> { PasswordPrompt(Localized.ConfirmReadingPasswordTitle, Localized.ConfirmReadingPassword) };
        if (readerReply == view.UserPassword)
        {
            expected.Add(PasswordPrompt(Localized.ConfirmOwnerPasswordTitle, Localized.OwnerPasswordSetConfirm));
            if (ownerReply != null)
            {
                expected.Add($"error:{Localized.OwnerPasswordMismatch}");
            }
        }
        else if (readerReply != null)
        {
            expected.Add($"error:{Localized.PasswordsMismatch}");
        }
        Assert.Equal(expected, calls);
        Assert.False(File.Exists(view.OutputFile));
    }

    [Theory]
    [InlineData("", false, false)]
    [InlineData("", true, true)]
    [InlineData("owner", false, false)]
    [InlineData("owner", true, true)]
    public async Task LockAsync_HonorsPasswordWarningDecision(string readerPassword, bool yes, bool writesOutput)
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
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.LockAsync();

        var warning = readerPassword.Length == 0 ? Localized.NoReadingPasswordWarning : Localized.MatchingPasswordsWarning;
        if (writesOutput)
        {
            Assert.Equal([$"warning:{warning}", Localized.StatusLocking, Localized.StatusCompleted], calls);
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
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.InitializeAsync();
        Assert.Equal(Path.Combine(_directory, $"first-{Localized.Locked}.pdf"), view.OutputFile);

        view.InputFile = second;
        await presenter.InputFileChangedAsync();
        Assert.Equal(Path.Combine(_directory, $"second-{Localized.Locked}.pdf"), view.OutputFile);

        var custom = Path.Combine(_directory, "custom.pdf");
        view.OutputFile = custom;
        view.InputFile = Path.Combine(_directory, "first.pdf");
        await presenter.InputFileChangedAsync();
        Assert.Equal(custom, view.OutputFile);

        view.OutputFile = view.InputFile;
        await presenter.InputFileChangedAsync();
        Assert.Equal(Path.Combine(_directory, $"first-{Localized.Locked}.pdf"), view.OutputFile);
        Assert.Equal(["refresh:False", "refresh:False", "refresh:False", "refresh:False"], calls);
    }

    [Fact]
    public async Task Presenters_UseTheirOwnLanguageForOutputSuggestions()
    {
        var input = Path.Combine(_directory, "report.pdf");
        WritePdf(input);
        var englishCalls = new List<string>();
        var finnishCalls = new List<string>();
        var englishView = new MainView(englishCalls) { InputFile = input };
        var finnishView = new MainView(finnishCalls) { InputFile = input };
        var otherLocalization = new LocalizationService("fi-FI");
        var englishPresenter = new MainPresenter(englishView, new MainModel(), englishView,
            new OutputShell(englishCalls), _settings, _localization, PdfOperations);
        var finnishPresenter = new MainPresenter(finnishView, new MainModel(), finnishView,
            new OutputShell(finnishCalls), _settings, otherLocalization, PdfOperations);

        await Task.WhenAll(englishPresenter.InitializeAsync(), finnishPresenter.InitializeAsync());

        Assert.Equal(Path.Combine(_directory, "report-locked.pdf"), englishView.OutputFile);
        Assert.Equal(Path.Combine(_directory, "report-lukittu.pdf"), finnishView.OutputFile);

        otherLocalization.SetLanguage("cs-CZ");
        await Task.WhenAll(englishPresenter.InputFileChangedAsync(), finnishPresenter.InputFileChangedAsync());

        Assert.Equal(Path.Combine(_directory, "report-locked.pdf"), englishView.OutputFile);
        Assert.Equal(Path.Combine(_directory, "report-uzamčený.pdf"), finnishView.OutputFile);
    }

    [Theory]
    [InlineData("en", "locked", "unlocked")]
    [InlineData("sk-SK", "uzamknutý", "odomknutý")]
    [InlineData("cs-CZ", "uzamčený", "odemčený")]
    [InlineData("fi-FI", "lukittu", "avattu")]
    public async Task InputFileChangedAsync_ReplacesTheLocalizedLockSuffix(
        string language, string lockedSuffix, string unlockedSuffix)
    {
        var source = Path.Combine(_directory, "source.pdf");
        WritePdf(source);
        var input = Path.Combine(_directory, $"report-{lockedSuffix}.pdf");
        var properties = PdfUtils.CreateLockWriterProperties(null, "owner", 0,
            EncryptionConstants.ENCRYPTION_AES_256);
        Pdf.WriteLockedPdf(source, input, properties, null);
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls), _settings,
            new LocalizationService(language), PdfOperations);

        await presenter.InputFileChangedAsync();

        Assert.Equal(Path.Combine(_directory, $"report-{unlockedSuffix}.pdf"), view.OutputFile);
    }

    [Fact]
    public async Task InputFileChangedAsync_OnlyReplacesACompleteLockSuffix()
    {
        var source = Path.Combine(_directory, "source.pdf");
        WritePdf(source);
        var name = $"report-un{Localized.Locked}";
        var input = Path.Combine(_directory, $"{name}.pdf");
        var properties = PdfUtils.CreateLockWriterProperties(null, "owner", 0,
            EncryptionConstants.ENCRYPTION_AES_256);
        Pdf.WriteLockedPdf(source, input, properties, null);
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.InputFileChangedAsync();

        Assert.Equal(Path.Combine(_directory, $"{name}-{Localized.Unlocked}.pdf"), view.OutputFile);
    }

    [Fact]
    public void PdfFileProcessors_UseTheirOwnLanguageForErrors()
    {
        var input = Path.Combine(_directory, "missing.pdf");
        var output = Path.Combine(_directory, "output.pdf");
        var english = new PdfFileProcessor(_settings, _localization, Pdf);
        var finnish = new PdfFileProcessor(_settings, new LocalizationService("fi-FI"), Pdf);

        Assert.Equal("Source file does not exist.", english.Unlock(input, output, "owner").Message);
        Assert.Equal("Lähdetiedostoa ei löydy.", finnish.Unlock(input, output, "owner").Message);
    }

    [Fact]
    public async Task InputFileChangedAsync_ReportsDamagedPdfAndClearsInput()
    {
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = Path.Combine(_directory, "damaged.pdf") };
        File.WriteAllText(view.InputFile, "Invalid PDF");
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.InputFileChangedAsync();

        Assert.Equal([$"error:{Localized.FileNotPdfOrDamaged}", "refresh:False"], calls);
        Assert.Empty(view.InputFile);
        Assert.Empty(view.OutputFile);
    }

    [Fact]
    public async Task Presenter_RoundTripsPdfThroughLockingAndUnlocking()
    {
        const string text = "Portable presentation round trip";
        const string readerPassword = "reader-ž";
        const string ownerPassword = "owner-密碼";
        var preferences = new MemorySettingsStore();
        preferences.Write("password_confirm", true);
        preferences.Write("confirmation_dialog_after", true);
        preferences.Write("open_after", true);
        _settings.Load(preferences);
        Assert.True(_settings.TryLoadOwnerPassword(new MemorySecretStore(ownerPassword)));

        var calls = new List<string>();
        var input = Path.Combine(_directory, "input.pdf");
        using (var document = new Document(new PdfDocument(new PdfWriter(input))))
        {
            document.Add(new Paragraph(text));
        }
        var view = new MainView(calls) { InputFile = input, UserPassword = readerPassword, LockOnStart = true };
        view.PasswordReplies.Enqueue(readerPassword);
        view.PasswordReplies.Enqueue(ownerPassword);
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.InitializeAsync();

        var locked = Path.Combine(_directory, $"input-{Localized.Locked}.pdf");
        Assert.Equal(locked, view.OutputFile);
        Assert.Equal(ownerPassword, view.OwnerPassword);
        Assert.Equal([
            "refresh:False",
            PasswordPrompt(Localized.ConfirmReadingPasswordTitle, Localized.ConfirmReadingPassword),
            PasswordPrompt(Localized.ConfirmOwnerPasswordTitle, Localized.OwnerPasswordSetConfirm),
            Localized.StatusLocking,
            Localized.StatusCompleted,
            $"info:{Localized.LockSuccessful}",
            $"open:{locked}"
        ], calls);
        Assert.Equal(PdfLockStatus.OpenPasswordRequired, PdfUtils.GetLockStatus(locked));

        calls.Clear();
        view.InputFile = locked;
        await presenter.InputFileChangedAsync();
        var unlocked = Path.Combine(_directory, $"input-{Localized.Unlocked}.pdf");
        Assert.Equal(unlocked, view.OutputFile);
        Assert.Equal(["refresh:True"], calls);

        calls.Clear();
        view.UserPassword = "wrong";
        await presenter.UnlockAsync();
        Assert.Equal([$"error:{Localized.IncorrectPassword}"], calls);
        Assert.False(File.Exists(unlocked));

        calls.Clear();
        view.UserPassword = readerPassword;
        await presenter.UnlockAsync();
        Assert.Equal([$"info:{Localized.OwnerPasswordRequired}"], calls);
        Assert.Equal(Localized.OwnerPasswordRequiredStatus, view.LastDialogStatus);
        Assert.False(File.Exists(unlocked));

        calls.Clear();
        view.UserPassword = ownerPassword;
        await presenter.UnlockAsync();
        Assert.Equal([Localized.StatusUnlocking, Localized.StatusCompleted, $"open:{unlocked}"], calls);

        using var pdf = new PdfDocument(new PdfReader(unlocked));
        Assert.Equal(PdfLockStatus.Unlocked, PdfUtils.GetLockStatus(unlocked));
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
        var properties = PdfUtils.CreateLockWriterProperties(openPassword, "owner-password", 0,
            EncryptionConstants.ENCRYPTION_AES_256);
        using (var document = new Document(new PdfDocument(new PdfWriter(input, properties))))
        {
            document.Add(new Paragraph(text));
        }
        var sourceBytes = File.ReadAllBytes(input);
        Assert.False(PdfUtils.IsPasswordWithFullPermissions(input, openPassword));
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input, OutputFile = output, UserPassword = "wrong" };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            _settings, _localization, PdfOperations);

        await presenter.UnlockAsync(recovery: true);

        Assert.Equal([$"error:{Localized.IncorrectPassword}"], calls);
        Assert.False(File.Exists(output));

        calls.Clear();
        view.UserPassword = openPassword;
        await presenter.UnlockAsync(recovery: true);

        Assert.Equal([Localized.StatusRecovering, Localized.StatusCompleted], calls);
        Assert.Equal(sourceBytes, File.ReadAllBytes(input));
        using var pdf = new PdfDocument(new PdfReader(output));
        Assert.False(pdf.GetReader().IsEncrypted());
        Assert.Equal(1, pdf.GetNumberOfPages());
        Assert.Equal(text, PdfTextExtractor.GetTextFromPage(pdf.GetPage(1)));
    }

    [Fact]
    public Task LockAsync_KeepsHostCallsOnUiThreadAndReleasesBusyAfterWorkerFailure() =>
        RunOnUiThreadAsync(async () =>
        {
            var uiThread = Environment.CurrentManagedThreadId;
            var calls = new List<string>();
            var input = Path.Combine(_directory, "input.pdf");
            var output = Path.Combine(_directory, "output.pdf");
            WritePdf(input);
            var enteredWorker = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseWorker = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var workerThreads = new ConcurrentQueue<int>();
            var writes = 0;
            var appliedSettings = new List<bool>();
            var pdf = new TestPdfOperations(workerThreads, options =>
            {
                var firstWrite = ++writes == 1;
                if (firstWrite)
                {
                    enteredWorker.SetResult();
                    releaseWorker.Task.WaitAsync(TestTimeout).GetAwaiter().GetResult();
                }
                appliedSettings.Add((options.Permissions & EncryptionConstants.ALLOW_PRINTING) != 0);
                if (firstWrite)
                    throw new IOException("fixture write failure");
            });
            var settings = new SettingsState { allow_printing = true, open_after = true };
            var view = new MainView(calls)
            {
                InputFile = input,
                OutputFile = output,
                UserPassword = "reader",
                ObserveCall = _ => Assert.Equal(uiThread, Environment.CurrentManagedThreadId)
            };
            var shell = new OutputShell(calls, () => Assert.Equal(uiThread, Environment.CurrentManagedThreadId));
            var presenter = new MainPresenter(view, new MainModel(), view, shell, settings, _localization, pdf);

            var firstWrite = presenter.LockAsync();
            try
            {
                await enteredWorker.Task.WaitAsync(TestTimeout);
                Assert.False(firstWrite.IsCompleted);
                Assert.Equal([true], view.BusyChanges);
                await Task.WhenAll(presenter.LockAsync(), presenter.UnlockAsync(), presenter.ShowSettingsAsync())
                    .WaitAsync(TestTimeout);
                Assert.Equal([Localized.StatusLocking], calls);
                settings.allow_printing = false;
            }
            finally
            {
                releaseWorker.TrySetResult();
                await firstWrite.WaitAsync(TestTimeout);
            }

            Assert.Equal([true, false], view.BusyChanges);
            Assert.Equal([Localized.StatusLocking, $"error:{Localized.UnknownError} fixture write failure"], calls);
            Assert.Single(appliedSettings);

            calls.Clear();
            await presenter.LockAsync().WaitAsync(TestTimeout);

            Assert.Equal([true, false, true, false], view.BusyChanges);
            Assert.Equal([true, false], appliedSettings);
            Assert.Equal([Localized.StatusLocking, Localized.StatusCompleted, $"open:{output}"], calls);
            Assert.NotEmpty(workerThreads);
            Assert.All(workerThreads, thread => Assert.NotEqual(uiThread, thread));
        });

    [Fact]
    public async Task LockAsync_PreservesDestinationCreatedAfterPreflight()
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "racing-output.pdf");
        WritePdf(input);
        var sourceBytes = File.ReadAllBytes(input);
        var calls = new List<string>();
        var view = new MainView(calls)
        {
            InputFile = input,
            OutputFile = output,
            UserPassword = "reader",
            ObserveCall = call =>
            {
                if (call == Localized.StatusLocking)
                    File.WriteAllText(output, "external write");
            }
        };
        var presenter = new MainPresenter(view, new MainModel(), view, new OutputShell(calls),
            new SettingsState { open_after = true }, _localization, PdfOperations);

        await presenter.LockAsync();

        Assert.Equal([true, false], view.BusyChanges);
        Assert.Collection(calls,
            call => Assert.Equal(Localized.StatusLocking, call),
            call => Assert.StartsWith($"error:{Localized.UnknownError}", call));
        Assert.Equal("external write", File.ReadAllText(output));
        Assert.Equal(sourceBytes, File.ReadAllBytes(input));
    }

    [Fact]
    public async Task LockAsync_ReportsShellFailureAndContinuesAfterPublishingOutput()
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "output.pdf");
        WritePdf(input);
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input, OutputFile = output, UserPassword = "reader" };
        var settings = new SettingsState { open_after = true, show_folder_after = true, close_after = true };
        var shell = new OutputShell(calls, () => throw new IOException("fixture shell failure"));
        var presenter = new MainPresenter(view, new MainModel(), view, shell,
            settings, _localization, PdfOperations);
        view.ObserveCall = call =>
        {
            if (call == "close")
            {
                Assert.False(presenter.IsBusy);
                Assert.Equal([true, false], view.BusyChanges);
            }
        };

        await presenter.LockAsync();

        Assert.Equal([true, false], view.BusyChanges);
        Assert.Collection(calls,
            call => Assert.Equal(Localized.StatusLocking, call),
            call => Assert.Equal(Localized.StatusCompleted, call),
            call => Assert.Equal($"open:{output}", call),
            call =>
            {
                Assert.StartsWith("error:", call);
                Assert.Contains("fixture shell failure", call);
            },
            call => Assert.Equal($"reveal:{output}", call),
            call => Assert.Equal("close", call));
        Assert.True(PdfUtils.IsPasswordCorrect(output, "reader"));
    }

    [Fact]
    public async Task LockAsync_WaitsForRevealAndReportsItsFailureBeforeClose()
    {
        var input = Path.Combine(_directory, "input.pdf");
        var output = Path.Combine(_directory, "output.pdf");
        WritePdf(input);
        var calls = new List<string>();
        var view = new MainView(calls) { InputFile = input, OutputFile = output, UserPassword = "reader" };
        var revealStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingReveal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shell = new OutputShell(calls, onReveal: () =>
        {
            revealStarted.SetResult();
            return pendingReveal.Task;
        });
        var presenter = new MainPresenter(view, new MainModel(), view, shell,
            new SettingsState { show_folder_after = true, close_after = true }, _localization, PdfOperations);

        var operation = presenter.LockAsync();
        try
        {
            await revealStarted.Task.WaitAsync(TestTimeout);
            Assert.True(presenter.IsBusy);
            Assert.Equal([Localized.StatusLocking, Localized.StatusCompleted, $"reveal:{output}"], calls);
            Assert.True(PdfUtils.IsPasswordCorrect(output, "reader"));
        }
        finally
        {
            pendingReveal.SetException(new IOException("fixture reveal failure"));
            await operation.WaitAsync(TestTimeout);
        }

        Assert.False(presenter.IsBusy);
        Assert.Equal($"error:{Localized.UnknownErrorShort} fixture reveal failure", calls[^2]);
        Assert.Equal("close", calls[^1]);
    }

    [Fact]
    public void SettingsState_KeepsPresenterDefaultsAndStoreWritesIndependent()
    {
        var firstStore = new MemorySettingsStore();
        var firstSecrets = new MemorySecretStore("first-default");
        firstStore.Write("open_after", 1);
        firstStore.Write("encryption_type", (int)LockAlgorithm.AES_128);
        var first = new SettingsState();
        first.Load(firstStore);
        Assert.True(first.TryLoadOwnerPassword(firstSecrets));

        var secondStore = new MemorySettingsStore();
        var secondSecrets = new MemorySecretStore("second-default");
        var second = new SettingsState();
        second.Load(secondStore);
        Assert.True(second.TryLoadOwnerPassword(secondSecrets));

        var calls = new List<string>();
        var firstView = new MainView(calls);
        var secondView = new MainView(calls);
        var firstPresenter = new MainPresenter(firstView, new MainModel(), firstView, new OutputShell(calls),
            first, _localization, PdfOperations);
        var secondPresenter = new MainPresenter(secondView, new MainModel(), secondView, new OutputShell(calls),
            second, _localization, PdfOperations);
        firstPresenter.UseDefaultOwnerPassword();
        secondPresenter.UseDefaultOwnerPassword();

        Assert.Equal("first-default", firstView.OwnerPassword);
        Assert.Equal("second-default", secondView.OwnerPassword);
        Assert.True(first.open_after);
        Assert.False(second.open_after);
        Assert.Equal(LockAlgorithm.AES_128, first.lock_algorithm);
        Assert.Equal(LockAlgorithm.AES_256, second.lock_algorithm);

        Assert.True(first.TrySaveOwnerPassword(firstSecrets, "updated-default"));
        first.Save(firstStore);
        first.SaveLanguage(firstStore, "fi-FI");

        Assert.Equal("updated-default", firstSecrets.ReadOwnerPassword());
        Assert.Equal("second-default", secondSecrets.ReadOwnerPassword());
        Assert.Equal("missing", firstStore.Read("owner_password", "missing"));
        Assert.Equal("fi-FI", firstStore.Read("language", "sk-SK"));
        Assert.Equal("sk-SK", second.language);
    }

    private static async Task RunOnUiThreadAsync(Func<Task> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            using var context = new TestUiContext();
            SynchronizationContext.SetSynchronizationContext(context);
            try
            {
                var testTask = test();
                _ = testTask.ContinueWith(_ => context.Complete(), TaskScheduler.Default);
                context.Run();
                testTask.GetAwaiter().GetResult();
                completion.SetResult();
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        }) { IsBackground = true };
        thread.Start();
        await completion.Task.WaitAsync(TestTimeout + TestTimeout);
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
        public bool LockOnStart { get; set; }

        public Task SettingsDialog { get; set; } = Task.CompletedTask;
        public Task<bool>? OverwriteDialog { get; set; }
        public TaskCompletionSource? OverwriteRequested { get; set; }
        public bool? WarningReply { get; set; }
        public Queue<string?> PasswordReplies { get; } = new();
        public List<bool> BusyChanges { get; } = new();
        public Action<string>? ObserveCall { get; set; }

        private void Record(string call)
        {
            ObserveCall?.Invoke(call);
            calls.Add(call);
        }

        public string? LastDialogStatus { get; private set; }

        public Task ShowErrorAsync(string message, string? statusMessage = null)
        {
            LastDialogStatus = statusMessage;
            Record($"error:{message}");
            return Task.CompletedTask;
        }
        public Task<bool> ShowWarningAsync(string message)
        {
            Record($"warning:{message}");
            return Task.FromResult(WarningReply ?? throw new InvalidOperationException("Unexpected warning."));
        }
        public Task ShowInfoAsync(string message, string? statusMessage = null)
        {
            LastDialogStatus = statusMessage;
            Record($"info:{message}");
            return Task.CompletedTask;
        }
        public Task ShowSettingsAsync()
        {
            Record("settings");
            return SettingsDialog;
        }

        public void SetStatus(string message) => Record(message);
        public void UpdateView(bool isInputLocked) => Record($"refresh:{isInputLocked}");
        public void Close() => Record("close");
        public void SetBusy(bool isBusy)
        {
            ObserveCall?.Invoke($"busy:{isBusy}");
            BusyChanges.Add(isBusy);
        }
        public Task<bool> ConfirmOverwriteAsync()
        {
            Record("overwrite");
            OverwriteRequested?.SetResult();
            return OverwriteDialog ?? throw new InvalidOperationException("Unexpected overwrite prompt.");
        }
        public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false)
        {
            Record(PasswordPrompt(title, prompt, allowPasswordReveal));
            return Task.FromResult(PasswordReplies.Dequeue());
        }
    }

    private sealed class OutputShell(List<string> calls, Action? onOpen = null, Func<Task>? onReveal = null) : IOutputShell
    {
        public void RunCommand(string fileName, string arguments) => throw new InvalidOperationException("Expected a separate output path.");

        public void RunCommand(string fileName, string arguments, string outputFile) =>
            calls.Add($"run:{fileName}:{arguments}:{outputFile}");
        public void OpenFile(string path)
        {
            calls.Add($"open:{path}");
            onOpen?.Invoke();
        }
        public void RevealFile(string path) => calls.Add($"reveal:{path}");

        public Task RevealFileAsync(string path)
        {
            RevealFile(path);
            return onReveal?.Invoke() ?? Task.CompletedTask;
        }
    }

    private sealed class TestPdfOperations(ConcurrentQueue<int> workerThreads, Action<PdfLockOptions> write) : IPdfOperations
    {
        public bool FileExists(string path)
        {
            workerThreads.Enqueue(Environment.CurrentManagedThreadId);
            return File.Exists(path);
        }

        public bool AreEquivalentPaths(string inputFile, string outputFile)
        {
            workerThreads.Enqueue(Environment.CurrentManagedThreadId);
            return Pdf.AreEquivalentPaths(inputFile, outputFile);
        }

        public void Lock(string inputFile, string outputFile, string userPassword, string? ownerPassword,
            PdfLockOptions options, string watermarkText, float watermarkOpacity, bool overwrite)
        {
            workerThreads.Enqueue(Environment.CurrentManagedThreadId);
            write(options);
        }

        public bool IsLocked(string inputFile) => throw new InvalidOperationException("Unexpected inspection.");
        public bool IsPasswordCorrect(string inputFile, string password) =>
            throw new InvalidOperationException("Unexpected password check.");
        public bool IsPasswordWithFullPermissions(string inputFile, string password) =>
            throw new InvalidOperationException("Unexpected permission check.");
        public void Unlock(string inputFile, string outputFile, string password, bool recovery, bool overwrite) =>
            throw new InvalidOperationException("Unexpected unlocking.");
    }

    private sealed class TestUiContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = new();

        public override void Post(SendOrPostCallback callback, object? state) => _queue.Add((callback, state));
        public void Complete() => _queue.CompleteAdding();

        public void Run()
        {
            foreach (var (callback, state) in _queue.GetConsumingEnumerable())
                callback(state);
        }

        public void Dispose() => _queue.Dispose();
    }

    private sealed class MemorySettingsStore : ISettingsStore
    {
        private readonly Dictionary<string, object> _values = new();

        public object Read(string name, object defaultValue) => _values.GetValueOrDefault(name, defaultValue);
        public void Write(string name, bool value) => _values[name] = value;
        public void Write(string name, int value) => _values[name] = value;
        public void Write(string name, string value) => _values[name] = value;
    }
}
