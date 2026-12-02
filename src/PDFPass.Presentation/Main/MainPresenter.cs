using System;
using System.IO;
using System.Threading.Tasks;
using PDFPass.Pdf;
using PDFPass.Preferences;
using PDFPass.Resources;
using static System.String;

namespace PDFPass.Main
{
    public class MainPresenter
    {
        private readonly IMainView _view;
        private readonly MainModel _model;
        private readonly IMainDialogs _dialogs;
        private readonly IOutputShell _outputShell;
        private readonly SettingsState _settings;
        private readonly IPdfOperations _pdfOperations;
        private string? _lastGeneratedOutputFile;
        private bool _closeRequested;
        private const int PwLengthMin = 12;
        private const int PwLengthMax = 24;

        public MainPresenter(IMainView view, MainModel model, IMainDialogs dialogs, IOutputShell outputShell)
            : this(view, model, dialogs, outputShell, Settings.DefaultState)
        {
        }

        public MainPresenter(IMainView view, MainModel model, IMainDialogs dialogs, IOutputShell outputShell,
            SettingsState settings, IPdfOperations? pdfOperations = null)
        {
            _view = view;
            _model = model;
            _dialogs = dialogs;
            _outputShell = outputShell;
            _settings = settings;
            _pdfOperations = pdfOperations ?? new DesktopPdfOperations();
        }

        public bool IsBusy { get; private set; }

        public Task InitializeAsync() => RunExclusiveAsync(InitializeCoreAsync);

        public Task InputFileChangedAsync() => RunExclusiveAsync(InputFileChangedCoreAsync);

        public Task ShowSettingsAsync() => RunExclusiveAsync(ShowSettingsCoreAsync);

        public Task DecryptAsync(bool recovery = false) => RunExclusiveAsync(basePath => DecryptCoreAsync(basePath, recovery));

        public Task EncryptAsync() => RunExclusiveAsync(EncryptCoreAsync);

        private async Task RunExclusiveAsync(Func<string, Task> operation)
        {
            if (IsBusy)
            {
                return;
            }

            var basePath = Environment.CurrentDirectory;
            IsBusy = true;
            try
            {
                _view.SetBusy(true);
                await operation(basePath);
            }
            finally
            {
                var closeRequested = _closeRequested;
                _closeRequested = false;
                IsBusy = false;
                _view.SetBusy(false);
                if (closeRequested)
                {
                    _view.Close();
                }
            }
        }

        private async Task InitializeCoreAsync(string basePath)
        {
            if (_settings.always_default_owner_password)
            {
                _view.OwnerPassword = _settings.owner_password;
            }

            await RefreshViewAsync(basePath, suggestOutputFile: true);

            if (_view.EncryptOnStart)
            {
                await EncryptCoreAsync(basePath);
            }
        }

        private async Task InputFileChangedCoreAsync(string basePath)
        {
            var input = _model.InputFile = _view.InputFile;
            if (await GetInputEncryptionAsync(input, basePath) is not bool isEncrypted)
            {
                return;
            }

            if (IsNullOrEmpty(_view.OutputFile)
                || string.Equals(_view.OutputFile, _lastGeneratedOutputFile, StringComparison.OrdinalIgnoreCase)
                || string.Equals(_view.OutputFile, input, StringComparison.OrdinalIgnoreCase))
            {
                SetSuggestedOutputFile(input, isEncrypted);
            }

            _view.UpdateView(isEncrypted);
        }

        public void GeneratePassword()
        {
            if (!IsBusy)
            {
                _view.UserPassword = PdfUtils.GenerateRandomPassword(PwLengthMin, PwLengthMax);
            }
        }

        public void UseDefaultOwnerPassword()
        {
            if (!IsBusy)
            {
                _view.OwnerPassword = _settings.owner_password;
            }
        }

        private async Task ShowSettingsCoreAsync(string basePath)
        {
            await _dialogs.ShowSettingsAsync();
            await RefreshViewAsync(basePath);
        }

        private async Task DecryptCoreAsync(string basePath, bool recovery)
        {
            var settings = _settings.Snapshot();
            var userPassword = _view.UserPassword;
            if (await ValidateInputAsync(basePath) is not { } paths) return;

            if (!recovery && IsNullOrEmpty(userPassword))
            {
                await _dialogs.ShowErrorAsync(Strings.NoPasswordEntered);
                return;
            }

            try
            {
                var (correct, fullPermissions) = await Task.Run(() =>
                {
                    var passwordCorrect = _pdfOperations.IsPasswordCorrect(paths.InputFile, userPassword);
                    return (passwordCorrect, passwordCorrect && (recovery ||
                        _pdfOperations.IsPasswordWithFullPermissions(paths.InputFile, userPassword)));
                });

                if (!correct)
                {
                    await _dialogs.ShowErrorAsync(Strings.IncorrectPassword);
                    return;
                }

                if (!fullPermissions)
                {
                    await _dialogs.ShowInfoAsync(Strings.OwnerPasswordRequired);
                    return;
                }

                _view.SetStatus(recovery ? Strings.StatusRecovering : Strings.StatusDecrypting);
                await Task.Run(() =>
                    _pdfOperations.Decrypt(paths.InputFile, paths.OutputFile, userPassword, recovery, paths.Overwrite));
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownErrorShort} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            await ExecuteAfterStepsAsync(paths.OutputFile, settings);
        }

        private async Task EncryptCoreAsync(string basePath)
        {
            var settings = _settings.Snapshot();
            var userPassword = _view.UserPassword;
            var ownerPassword = _view.OwnerPassword;
            var watermarkText = _view.WatermarkEnabled ? _view.WatermarkText : "";
            var watermarkOpacity = _view.WatermarkOpacityPercent / 100f;
            if (await ValidateInputAsync(basePath) is not { } paths) return;

            if (IsNullOrWhiteSpace(userPassword) && IsNullOrWhiteSpace(ownerPassword))
            {
                await _dialogs.ShowErrorAsync(Strings.NoPasswordEntered);
                return;
            }

            if (IsNullOrWhiteSpace(userPassword))
            {
                if (await _dialogs.ShowWarningAsync(Strings.NoReadingPasswordWarning))
                {
                    return;
                }
            }
            else if (string.Equals(userPassword, ownerPassword, StringComparison.Ordinal)
                     && !await _dialogs.ShowWarningAsync(Strings.MatchingPasswordsWarning))
            {
                return;
            }

            if (settings.password_confirm)
            {
                var confirmedPassword =
                    await _dialogs.PromptForPasswordAsync(Strings.ConfirmReadingPasswordTitle, Strings.ConfirmReadingPassword);
                if (confirmedPassword == null)
                {
                    return; // User cancelled
                }

                if (confirmedPassword != userPassword)
                {
                    await _dialogs.ShowErrorAsync(Strings.PasswordsMismatch);
                    return;
                }

                if (!IsNullOrEmpty(ownerPassword))
                {
                    var confirmedOwnerPassword = await _dialogs.PromptForPasswordAsync(Strings.ConfirmOwnerPasswordTitle,
                        Strings.OwnerPasswordSetConfirm);
                    if (confirmedOwnerPassword == null)
                    {
                        return; // User cancelled
                    }

                    if (confirmedOwnerPassword != ownerPassword)
                    {
                        await _dialogs.ShowErrorAsync(Strings.OwnerPasswordMismatch);
                        return;
                    }
                }
            }

            try
            {
                _view.SetStatus(Strings.StatusEncrypting);
                var options = DesktopEncryption.GetOptions(settings);
                await Task.Run(() => _pdfOperations.Encrypt(paths.InputFile, paths.OutputFile, userPassword,
                    ownerPassword, options, watermarkText, watermarkOpacity, paths.Overwrite));
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownError} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            if (settings.confirmation_dialog_after)
            {
                await _dialogs.ShowInfoAsync(Strings.EncryptionSuccessful);
            }

            await ExecuteAfterStepsAsync(paths.OutputFile, settings);
        }

        private async Task<(string InputFile, string OutputFile, bool Overwrite)?> ValidateInputAsync(string basePath)
        {
            _view.InputFile = _view.InputFile.Trim();
            _view.OutputFile = _view.OutputFile.Trim();

            var inputFile = _view.InputFile;
            var outputFile = _view.OutputFile;

            (string? InputPath, string? OutputPath, bool Overwrite) paths;
            try
            {
                paths = await Task.Run(() =>
                {
                    var inputPath = ResolveInputPath(inputFile, basePath);
                    if (inputPath is null || !_pdfOperations.FileExists(inputPath))
                    {
                        return ((string?)null, (string?)null, false);
                    }

                    ArgumentException.ThrowIfNullOrEmpty(outputFile);
                    var outputPath = Path.GetFullPath(outputFile, basePath);
                    if (_pdfOperations.AreEquivalentPaths(inputPath, outputPath))
                    {
                        return (inputPath, (string?)null, false);
                    }

                    return (inputPath, outputPath, _pdfOperations.FileExists(outputPath));
                });
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownErrorShort} {ex.Message}");
                return null;
            }

            if (paths.InputPath is null)
            {
                await _dialogs.ShowErrorAsync(Strings.SourceFileDoesNotExist);
                return null;
            }

            if (paths.OutputPath is null)
            {
                await _dialogs.ShowErrorAsync(Strings.SourceAndDestinationSame);
                return null;
            }

            if (paths.Overwrite && !await _dialogs.ConfirmOverwriteAsync())
            {
                return null;
            }

            return (paths.InputPath, paths.OutputPath, paths.Overwrite);
        }

        private static string? ResolveInputPath(string inputFile, string basePath)
        {
            if (IsNullOrEmpty(inputFile))
            {
                return null;
            }

            try
            {
                return Path.GetFullPath(inputFile, basePath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Preserve the missing-source result that File.Exists produces for invalid paths.
                return null;
            }
        }

        private async Task ExecuteAfterStepsAsync(string outputFile, SettingsState settings)
        {
            if (settings.run_after)
            {
                await RunShellActionAsync(
                    () => _outputShell.RunCommand(settings.run_after_file, settings.run_after_arguments, outputFile),
                    Strings.CannotRunCommand);
            }

            if (settings.open_after)
            {
                await RunShellActionAsync(() => _outputShell.OpenFile(outputFile), Strings.UnknownErrorShort);
            }

            if (settings.show_folder_after)
            {
                await RunShellActionAsync(() => _outputShell.RevealFileAsync(outputFile), Strings.UnknownErrorShort);
            }

            _closeRequested = settings.close_after;
        }

        private Task RunShellActionAsync(Action action, string errorPrefix) =>
            RunShellActionAsync(() =>
            {
                action();
                return Task.CompletedTask;
            }, errorPrefix);

        private async Task RunShellActionAsync(Func<Task> action, string errorPrefix)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{errorPrefix} {ex.Message}");
            }
        }

        private void SetSuggestedOutputFile(string fileName, bool isInputEncrypted)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            var newFileName = isInputEncrypted
                ? name.EndsWith(Strings.Encrypted, StringComparison.OrdinalIgnoreCase)
                    ? $"{name[..^Strings.Encrypted.Length]}{Strings.Decrypted}.pdf"
                    : $"{name}-{Strings.Decrypted}.pdf"
                : $"{name}-{Strings.Encrypted}.pdf";
            _lastGeneratedOutputFile = Path.Combine(Path.GetDirectoryName(fileName)!, newFileName);
            _view.OutputFile = _lastGeneratedOutputFile;
        }

        private async Task RefreshViewAsync(string basePath, bool suggestOutputFile = false)
        {
            var input = _view.InputFile;
            if (await GetInputEncryptionAsync(input, basePath) is not bool isEncrypted)
            {
                return;
            }

            if (suggestOutputFile && IsNullOrEmpty(_view.OutputFile))
            {
                SetSuggestedOutputFile(input, isEncrypted);
            }

            _view.UpdateView(isEncrypted);
        }

        private async Task<bool?> GetInputEncryptionAsync(string input, string basePath)
        {
            bool? isEncrypted;
            try
            {
                isEncrypted = await Task.Run<bool?>(() =>
                {
                    var inputPath = ResolveInputPath(input, basePath);
                    return inputPath is not null && _pdfOperations.FileExists(inputPath)
                        ? _pdfOperations.IsEncrypted(inputPath)
                        : null;
                });
            }
            catch (Exception)
            {
                await _dialogs.ShowErrorAsync(Strings.FileNotPdfOrDamaged);
                if (_view.InputFile == input)
                {
                    _view.InputFile = "";
                    _view.UpdateView(false);
                }
                return null;
            }

            if (_view.InputFile != input)
            {
                return null;
            }

            if (isEncrypted == null)
            {
                _view.UpdateView(false);
            }

            return isEncrypted;
        }
    }
}
