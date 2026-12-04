using System;
using System.IO;
using System.Threading.Tasks;
using PDFPass.Localization;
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
        private readonly Strings _strings;
        private readonly IPdfOperations _pdfOperations;
        private string? _lastGeneratedOutputFile;
        private bool _closeRequested;
        private const int PwLengthMin = 12;
        private const int PwLengthMax = 24;

        public MainPresenter(IMainView view, MainModel model, IMainDialogs dialogs, IOutputShell outputShell,
            SettingsState settings, LocalizationService localization, IPdfOperations pdfOperations)
        {
            ArgumentNullException.ThrowIfNull(localization);
            _view = view;
            _model = model;
            _dialogs = dialogs;
            _outputShell = outputShell;
            _settings = settings;
            _strings = localization.Strings;
            _pdfOperations = pdfOperations ?? throw new ArgumentNullException(nameof(pdfOperations));
        }

        public bool IsBusy { get; private set; }

        public Task InitializeAsync() => RunExclusiveAsync(InitializeCoreAsync);

        public Task InputFileChangedAsync() => RunExclusiveAsync(InputFileChangedCoreAsync);

        public Task ShowSettingsAsync() => RunExclusiveAsync(ShowSettingsCoreAsync);

        public Task UnlockAsync(bool recovery = false) => RunExclusiveAsync(basePath => UnlockCoreAsync(basePath, recovery));

        public Task LockAsync() => RunExclusiveAsync(LockCoreAsync);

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

            if (_view.LockOnStart)
            {
                await LockCoreAsync(basePath);
            }
        }

        private async Task InputFileChangedCoreAsync(string basePath)
        {
            var input = _model.InputFile = _view.InputFile;
            if (await GetInputLockStatusAsync(input, basePath) is not bool isLocked)
            {
                return;
            }

            if (IsNullOrEmpty(_view.OutputFile)
                || string.Equals(_view.OutputFile, _lastGeneratedOutputFile, StringComparison.OrdinalIgnoreCase)
                || string.Equals(_view.OutputFile, input, StringComparison.OrdinalIgnoreCase))
            {
                SetSuggestedOutputFile(input, isLocked);
            }

            _view.UpdateView(isLocked);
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

        private async Task UnlockCoreAsync(string basePath, bool recovery)
        {
            var settings = _settings.Snapshot();
            var userPassword = _view.UserPassword;
            if (await ValidateInputAsync(basePath) is not { } paths) return;

            if (!recovery && IsNullOrEmpty(userPassword))
            {
                await _dialogs.ShowErrorAsync(_strings.NoPasswordEntered);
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
                    await _dialogs.ShowErrorAsync(_strings.IncorrectPassword);
                    return;
                }

                if (!fullPermissions)
                {
                    await _dialogs.ShowInfoAsync(_strings.OwnerPasswordRequired, _strings.OwnerPasswordRequiredStatus);
                    return;
                }

                _view.SetStatus(recovery ? _strings.StatusRecovering : _strings.StatusUnlocking);
                await Task.Run(() =>
                    _pdfOperations.Unlock(paths.InputFile, paths.OutputFile, userPassword, recovery, paths.Overwrite));
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{_strings.UnknownErrorShort} {ex.Message}", _strings.UnknownErrorShort);
                return;
            }

            _view.SetStatus(_strings.StatusCompleted);
            await ExecuteAfterStepsAsync(paths.OutputFile, settings);
        }

        private async Task LockCoreAsync(string basePath)
        {
            var settings = _settings.Snapshot();
            var userPassword = _view.UserPassword;
            var ownerPassword = _view.OwnerPassword;
            var watermarkText = _view.WatermarkEnabled ? _view.WatermarkText : "";
            var watermarkOpacity = _view.WatermarkOpacityPercent / 100f;
            if (await ValidateInputAsync(basePath) is not { } paths) return;

            if (IsNullOrWhiteSpace(userPassword) && IsNullOrWhiteSpace(ownerPassword))
            {
                await _dialogs.ShowErrorAsync(_strings.NoPasswordEntered);
                return;
            }

            if (IsNullOrWhiteSpace(userPassword))
            {
                if (!await _dialogs.ShowWarningAsync(_strings.NoReadingPasswordWarning))
                {
                    return;
                }
            }
            else if (string.Equals(userPassword, ownerPassword, StringComparison.Ordinal)
                     && !await _dialogs.ShowWarningAsync(_strings.MatchingPasswordsWarning))
            {
                return;
            }

            if (settings.password_confirm)
            {
                var confirmedPassword =
                    await _dialogs.PromptForPasswordAsync(_strings.ConfirmReadingPasswordTitle, _strings.ConfirmReadingPassword);
                if (confirmedPassword == null)
                {
                    return; // User cancelled
                }

                if (confirmedPassword != userPassword)
                {
                    await _dialogs.ShowErrorAsync(_strings.PasswordsMismatch);
                    return;
                }

                if (!IsNullOrEmpty(ownerPassword))
                {
                    var confirmedOwnerPassword = await _dialogs.PromptForPasswordAsync(_strings.ConfirmOwnerPasswordTitle,
                        _strings.OwnerPasswordSetConfirm);
                    if (confirmedOwnerPassword == null)
                    {
                        return; // User cancelled
                    }

                    if (confirmedOwnerPassword != ownerPassword)
                    {
                        await _dialogs.ShowErrorAsync(_strings.OwnerPasswordMismatch);
                        return;
                    }
                }
            }

            try
            {
                _view.SetStatus(_strings.StatusLocking);
                var options = DesktopLock.GetOptions(settings);
                await Task.Run(() => _pdfOperations.Lock(paths.InputFile, paths.OutputFile, userPassword,
                    ownerPassword, options, watermarkText, watermarkOpacity, paths.Overwrite));
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{_strings.UnknownError} {ex.Message}", _strings.UnknownErrorShort);
                return;
            }

            _view.SetStatus(_strings.StatusCompleted);
            if (settings.confirmation_dialog_after)
            {
                await _dialogs.ShowInfoAsync(_strings.LockSuccessful);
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
                await _dialogs.ShowErrorAsync($"{_strings.UnknownErrorShort} {ex.Message}", _strings.UnknownErrorShort);
                return null;
            }

            if (paths.InputPath is null)
            {
                await _dialogs.ShowErrorAsync(_strings.SourceFileDoesNotExist);
                return null;
            }

            if (paths.OutputPath is null)
            {
                await _dialogs.ShowErrorAsync(_strings.SourceAndDestinationSame, _strings.InvalidFilePathsStatus);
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
                    _strings.CannotRunCommand);
            }

            if (settings.open_after)
            {
                await RunShellActionAsync(() => _outputShell.OpenFile(outputFile), _strings.UnknownErrorShort);
            }

            if (settings.show_folder_after)
            {
                await RunShellActionAsync(() => _outputShell.RevealFileAsync(outputFile), _strings.UnknownErrorShort);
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
                await _dialogs.ShowErrorAsync($"{errorPrefix} {ex.Message}", errorPrefix);
            }
        }

        private void SetSuggestedOutputFile(string fileName, bool isInputLocked)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            var lockedSuffix = $"-{_strings.Locked}";
            if (isInputLocked && name.EndsWith(lockedSuffix, StringComparison.OrdinalIgnoreCase))
                name = name[..^lockedSuffix.Length];

            var suffix = isInputLocked ? $"-{_strings.Unlocked}" : lockedSuffix;
            var newFileName = $"{name}{suffix}.pdf";
            _lastGeneratedOutputFile = Path.Combine(Path.GetDirectoryName(fileName)!, newFileName);
            _view.OutputFile = _lastGeneratedOutputFile;
        }

        private async Task RefreshViewAsync(string basePath, bool suggestOutputFile = false)
        {
            var input = _view.InputFile;
            if (await GetInputLockStatusAsync(input, basePath) is not bool isLocked)
            {
                return;
            }

            if (suggestOutputFile && IsNullOrEmpty(_view.OutputFile))
            {
                SetSuggestedOutputFile(input, isLocked);
            }

            _view.UpdateView(isLocked);
        }

        private async Task<bool?> GetInputLockStatusAsync(string input, string basePath)
        {
            bool? isLocked;
            try
            {
                isLocked = await Task.Run<bool?>(() =>
                {
                    var inputPath = ResolveInputPath(input, basePath);
                    return inputPath is not null && _pdfOperations.FileExists(inputPath)
                        ? _pdfOperations.IsLocked(inputPath)
                        : null;
                });
            }
            catch (Exception)
            {
                await _dialogs.ShowErrorAsync(_strings.FileNotPdfOrDamaged);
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

            if (isLocked == null)
            {
                _view.UpdateView(false);
            }

            return isLocked;
        }
    }
}
