using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using iText.Kernel.Pdf;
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
        private string? _lastGeneratedOutputFile;
        private const int PwLengthMin = 12;
        private const int PwLengthMax = 24;

        public MainPresenter(IMainView view, MainModel model)
        {
            _view = view;
            _model = model;
            _view.SetPresenter(this);

            _view.EncryptClick += OnEncryptClick;
            _view.DecryptClick += OnDecryptClick;
            _view.SettingsClick += OnSettingsClick;
            _view.DefaultOwnerPasswordClick += OnDefaultOwnerPasswordClick;
            _view.GeneratePasswordClick += OnGeneratePasswordClick;
            _view.InputFileChanged += OnInputFileChanged;
            _view.CloseClick += OnCloseClick;
        }

        public void OnFormLoad()
        {
            Settings.Load();
            if (Settings.always_default_owner_password)
            {
                _view.OwnerPassword = Settings.owner_password;
            }

            UpdateView(suggestOutputFile: true);

            if (_view.EncryptOnStart)
            {
                OnEncryptClick(this, EventArgs.Empty);
            }
        }

        private void OnCloseClick(object? sender, EventArgs e)
        {
            _view.CloseForm();
        }

        private void OnInputFileChanged(object? sender, EventArgs e)
        {
            _model.InputFile = _view.InputFile;
            if (!TryGetInputEncryption(out var isEncrypted))
            {
                _view.UpdateView(false);
                return;
            }

            if (IsNullOrEmpty(_view.OutputFile)
                || string.Equals(_view.OutputFile, _lastGeneratedOutputFile, StringComparison.OrdinalIgnoreCase)
                || string.Equals(_view.OutputFile, _model.InputFile, StringComparison.OrdinalIgnoreCase))
            {
                SetSuggestedOutputFile(_model.InputFile, isEncrypted);
            }

            _view.UpdateView(isEncrypted);
        }

        private void OnGeneratePasswordClick(object? sender, EventArgs e)
        {
            _view.UserPassword = PdfUtils.GenerateRandomPassword(PwLengthMin, PwLengthMax);
        }

        private void OnDefaultOwnerPasswordClick(object? sender, EventArgs e)
        {
            _view.OwnerPassword = Settings.owner_password;
        }

        private void OnSettingsClick(object? sender, EventArgs e)
        {
            var settings = new FrmSettings();
            settings.ShowDialog(_view as System.Windows.Forms.IWin32Window);
            UpdateView();
        }

        private void OnDecryptClick(object? sender, EventArgs e)
        {
            if (!ValidateInput(out var overwrite)) return;

            if (IsNullOrEmpty(_view.UserPassword))
            {
                _view.ShowError(Strings.NoPasswordEntered);
                return;
            }

            try
            {
                if (!PdfUtils.IsPasswordCorrect(_view.InputFile, _view.UserPassword))
                {
                    _view.ShowError(Strings.IncorrectPassword);
                    return;
                }

                if (!PdfUtils.IsPasswordWithFullPermissions(_view.InputFile, _view.UserPassword))
                {
                    _view.ShowInfo(Strings.OwnerPasswordRequired);
                    return;
                }

                _view.SetStatus(Strings.StatusDecrypting);
                PdfUtils.WriteDecryptedPdf(_view.InputFile, _view.OutputFile, _view.UserPassword, overwrite);
            }
            catch (Exception ex)
            {
                _view.ShowError($"{Strings.UnknownErrorShort} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            ExecuteAfterSteps();
        }

        private void OnEncryptClick(object? sender, EventArgs e)
        {
            if (!ValidateInput(out var overwrite)) return;

            if (IsNullOrWhiteSpace(_view.UserPassword) && IsNullOrWhiteSpace(_view.OwnerPassword))
            {
                _view.ShowError(Strings.NoPasswordEntered);
                return;
            }

            if (IsNullOrWhiteSpace(_view.UserPassword))
            {
                if (_view.ShowWarning(Strings.NoReadingPasswordWarning))
                {
                    return;
                }
            }
            else if (string.Equals(_view.UserPassword, _view.OwnerPassword, StringComparison.Ordinal)
                     && !_view.ShowWarning(Strings.MatchingPasswordsWarning))
            {
                return;
            }

            if (Settings.password_confirm)
            {
                var confirmedPassword =
                    _view.PromptForPassword(Strings.ConfirmReadingPasswordTitle, Strings.ConfirmReadingPassword);
                if (confirmedPassword == null)
                {
                    return; // User cancelled
                }

                if (confirmedPassword != _view.UserPassword)
                {
                    _view.ShowError(Strings.PasswordsMismatch);
                    return;
                }

                if (!IsNullOrEmpty(_view.OwnerPassword))
                {
                    var confirmedOwnerPassword = _view.PromptForPassword(Strings.ConfirmOwnerPasswordTitle,
                        Strings.OwnerPasswordSetConfirm);
                    if (confirmedOwnerPassword == null)
                    {
                        return; // User cancelled
                    }

                    if (confirmedOwnerPassword != _view.OwnerPassword)
                    {
                        _view.ShowError(Strings.OwnerPasswordMismatch);
                        return;
                    }
                }
            }

            try
            {
                _view.SetStatus(Strings.StatusEncrypting);
                var writerProperties = GetWriterProperties();
                var waterMarkText = _view.WatermarkEnabled ? _view.WatermarkText : "";
                PdfUtils.WriteEncryptedPdf(_view.InputFile, _view.OutputFile, writerProperties, waterMarkText,
                    _view.WatermarkOpacityPercent / 100f, overwrite);
            }
            catch (Exception ex)
            {
                _view.ShowError($"{Strings.UnknownError} {ex.Message}");
                return;
            }

            _view.SetStatus(Strings.StatusCompleted);
            if (Settings.confirmation_dialog_after)
            {
                _view.ShowInfo(Strings.EncryptionSuccessful);
            }

            ExecuteAfterSteps();
        }

        private bool ValidateInput(out bool overwrite)
        {
            overwrite = false;
            _view.InputFile = _view.InputFile.Trim();
            _view.OutputFile = _view.OutputFile.Trim();

            if (!File.Exists(_view.InputFile))
            {
                _view.ShowError(Strings.SourceFileDoesNotExist);
                return false;
            }

            try
            {
                if (PdfUtils.AreEquivalentPaths(_view.InputFile, _view.OutputFile))
                {
                    _view.ShowError(Strings.SourceAndDestinationSame);
                    return false;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                _view.ShowError($"{Strings.UnknownErrorShort} {ex.Message}");
                return false;
            }

            overwrite = File.Exists(_view.OutputFile);
            return !overwrite || _view.ConfirmOverwrite();
        }

        private WriterProperties GetWriterProperties()
        {
            var encryptionProperties = (int)Settings.encryption_type;
            if (!Settings.encrypt_metadata)
            {
                encryptionProperties |= EncryptionConstants.DO_NOT_ENCRYPT_METADATA;
            }

            var documentOptions = 0;
            if (Settings.allow_printing) documentOptions |= EncryptionConstants.ALLOW_PRINTING;
            if (Settings.allow_degraded_printing) documentOptions |= EncryptionConstants.ALLOW_DEGRADED_PRINTING;
            if (Settings.allow_modifying) documentOptions |= EncryptionConstants.ALLOW_MODIFY_CONTENTS;
            if (Settings.allow_modifying_annotations) documentOptions |= EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS;
            if (Settings.allow_copying) documentOptions |= EncryptionConstants.ALLOW_COPY;
            if (Settings.allow_form_fill) documentOptions |= EncryptionConstants.ALLOW_FILL_IN;
            if (Settings.allow_assembly) documentOptions |= EncryptionConstants.ALLOW_ASSEMBLY;
            if (Settings.allow_screenreaders) documentOptions |= EncryptionConstants.ALLOW_SCREENREADERS;

            var writerProperties = new WriterProperties();
            var userPassword = Encoding.UTF8.GetBytes(_view.UserPassword);
            var ownerPassword = Encoding.UTF8.GetBytes(_view.OwnerPassword ?? Empty);

            writerProperties.SetStandardEncryption(userPassword,
                IsNullOrEmpty(_view.OwnerPassword) ? userPassword : ownerPassword,
                documentOptions,
                encryptionProperties);

            return writerProperties;
        }

        private void ExecuteAfterSteps()
        {
            if (Settings.run_after)
            {
                try
                {
                    Process.Start(Settings.run_after_file, Settings.run_after_arguments + " " + _view.OutputFile);
                }
                catch (Exception ex)
                {
                    _view.ShowError($"{Strings.CannotRunCommand} {ex.Message}");
                }
            }

            if (Settings.open_after)
            {
                var psi = new ProcessStartInfo
                {
                    FileName = _view.OutputFile,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }

            if (Settings.show_folder_after)
            {
                Process.Start("explorer.exe", $"/select, \"{_view.OutputFile}\"");
            }

            if (Settings.close_after)
            {
                _view.CloseForm();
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

        private void UpdateView(bool suggestOutputFile = false)
        {
            if (!TryGetInputEncryption(out var isEncrypted))
            {
                _view.UpdateView(false);
                return;
            }

            if (suggestOutputFile && IsNullOrEmpty(_view.OutputFile))
            {
                SetSuggestedOutputFile(_view.InputFile, isEncrypted);
            }

            _view.UpdateView(isEncrypted);
        }

        private bool TryGetInputEncryption(out bool isEncrypted)
        {
            isEncrypted = false;
            var input = _view.InputFile;
            if (!File.Exists(input))
            {
                return false;
            }

            try
            {
                isEncrypted = PdfUtils.GetEncryption(input) != PdfEncryptionStatus.Unencrypted;
                return true;
            }
            catch (Exception)
            {
                _view.ShowError(Strings.FileNotPdfOrDamaged);
                _view.InputFile = "";
                return false;
            }
        }
    }
}