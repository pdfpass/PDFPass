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
        private string? _lastGeneratedOutputFile;
        private const int PwLengthMin = 12;
        private const int PwLengthMax = 24;

        public MainPresenter(IMainView view, MainModel model, IMainDialogs dialogs, IOutputShell outputShell)
        {
            _view = view;
            _model = model;
            _dialogs = dialogs;
            _outputShell = outputShell;
        }

        public async Task InitializeAsync()
        {
            if (Settings.always_default_owner_password)
            {
                _view.OwnerPassword = Settings.owner_password;
            }

            await RefreshViewAsync(suggestOutputFile: true);

            if (_view.EncryptOnStart)
            {
                await EncryptAsync();
            }
        }

        public async Task InputFileChangedAsync()
        {
            var input = _model.InputFile = _view.InputFile;
            if (await GetInputEncryptionAsync(input) is not bool isEncrypted)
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
            _view.UserPassword = PdfUtils.GenerateRandomPassword(PwLengthMin, PwLengthMax);
        }

        public void UseDefaultOwnerPassword()
        {
            _view.OwnerPassword = Settings.owner_password;
        }

        public async Task ShowSettingsAsync()
        {
            await _dialogs.ShowSettingsAsync();
            await RefreshViewAsync();
        }

        public async Task DecryptAsync(bool recovery = false)
        {
            if (await ValidateInputAsync() is not { } paths) return;

            var userPassword = _view.UserPassword;
            if (!recovery && IsNullOrEmpty(userPassword))
            {
                await _dialogs.ShowErrorAsync(Strings.NoPasswordEntered);
                return;
            }

            try
            {
                if (!PdfUtils.IsPasswordCorrect(paths.InputFile, userPassword))
                {
                    await _dialogs.ShowErrorAsync(Strings.IncorrectPassword);
                    return;
                }

                if (!recovery && !PdfUtils.IsPasswordWithFullPermissions(paths.InputFile, userPassword))
                {
                    await _dialogs.ShowInfoAsync(Strings.OwnerPasswordRequired);
                    return;
                }

                _view.SetStatus(recovery ? Strings.StatusRecovering : Strings.StatusDecrypting);
                if (recovery)
                {
                    PdfUtils.WriteRecoveredPdf(paths.InputFile, paths.OutputFile, userPassword, paths.Overwrite);
                }
                else
                {
                    PdfUtils.WriteDecryptedPdf(paths.InputFile, paths.OutputFile, userPassword, paths.Overwrite);
                }
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownErrorShort} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            await ExecuteAfterStepsAsync(paths.OutputFile);
        }

        public async Task EncryptAsync()
        {
            if (await ValidateInputAsync() is not { } paths) return;

            var userPassword = _view.UserPassword;
            var ownerPassword = _view.OwnerPassword;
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

            if (Settings.password_confirm)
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
                var writerProperties = DesktopEncryption.CreateWriterProperties(userPassword, ownerPassword);
                var waterMarkText = _view.WatermarkEnabled ? _view.WatermarkText : "";
                PdfUtils.WriteEncryptedPdf(paths.InputFile, paths.OutputFile, writerProperties, waterMarkText,
                    _view.WatermarkOpacityPercent / 100f, paths.Overwrite);
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownError} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            if (Settings.confirmation_dialog_after)
            {
                await _dialogs.ShowInfoAsync(Strings.EncryptionSuccessful);
            }

            await ExecuteAfterStepsAsync(paths.OutputFile);
        }

        private async Task<(string InputFile, string OutputFile, bool Overwrite)?> ValidateInputAsync()
        {
            _view.InputFile = _view.InputFile.Trim();
            _view.OutputFile = _view.OutputFile.Trim();

            var inputFile = _view.InputFile;
            var outputFile = _view.OutputFile;

            if (!File.Exists(inputFile))
            {
                await _dialogs.ShowErrorAsync(Strings.SourceFileDoesNotExist);
                return null;
            }

            try
            {
                if (PdfUtils.AreEquivalentPaths(inputFile, outputFile))
                {
                    await _dialogs.ShowErrorAsync(Strings.SourceAndDestinationSame);
                    return null;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                await _dialogs.ShowErrorAsync($"{Strings.UnknownErrorShort} {ex.Message}");
                return null;
            }

            var overwrite = File.Exists(outputFile);
            if (overwrite && !await _dialogs.ConfirmOverwriteAsync())
            {
                return null;
            }

            return (inputFile, outputFile, overwrite);
        }

        private async Task ExecuteAfterStepsAsync(string outputFile)
        {
            if (Settings.run_after)
            {
                try
                {
                    _outputShell.RunCommand(Settings.run_after_file, Settings.run_after_arguments + " " + outputFile);
                }
                catch (Exception ex)
                {
                    await _dialogs.ShowErrorAsync($"{Strings.CannotRunCommand} {ex.Message}");
                }
            }

            if (Settings.open_after)
            {
                _outputShell.OpenFile(outputFile);
            }

            if (Settings.show_folder_after)
            {
                _outputShell.RevealFile(outputFile);
            }

            if (Settings.close_after)
            {
                _view.Close();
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

        private async Task RefreshViewAsync(bool suggestOutputFile = false)
        {
            var input = _view.InputFile;
            if (await GetInputEncryptionAsync(input) is not bool isEncrypted)
            {
                return;
            }

            if (suggestOutputFile && IsNullOrEmpty(_view.OutputFile))
            {
                SetSuggestedOutputFile(input, isEncrypted);
            }

            _view.UpdateView(isEncrypted);
        }

        private async Task<bool?> GetInputEncryptionAsync(string input)
        {
            if (!File.Exists(input))
            {
                _view.UpdateView(false);
                return null;
            }

            try
            {
                return PdfUtils.GetEncryption(input) != PdfEncryptionStatus.Unencrypted;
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
        }
    }
}
