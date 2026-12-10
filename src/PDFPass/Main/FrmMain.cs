using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using PDFPass.Dialogs;
using PDFPass.Controls;
using PDFPass.Input;
using PDFPass.Localization;
using PDFPass.Preferences;
using static System.String;
using Clipboard = System.Windows.Forms.Clipboard;
using Point = System.Drawing.Point;

namespace PDFPass.Main
{
    public partial class FrmMain : Form, IMainView, IMainDialogs
    {
        private MainPresenter? _presenter;
        private readonly SettingsState _settings;
        private readonly WindowsSettings _persistence;
        private readonly LocalizationService _localization;
        private bool _isInputLocked;
        private bool _initializingSettings;
        private readonly Image _passwordLockImage;
        private readonly Image _passwordUnlockImage;

        internal FrmMain(SettingsState settings, WindowsSettings persistence, LocalizationService localization)
        {
            _settings = settings;
            _persistence = persistence;
            _localization = localization;
            InitializeComponent();
            _passwordLockImage = pbPasswordLock.Image!;
            var resources = new ComponentResourceManager(typeof(FrmMain));
            _passwordUnlockImage = (Image)resources.GetObject("PasswordUnlockImage", CultureInfo.InvariantCulture)!;
            ApplyColors();
            InitializeLanguageButtons();
            txtInputFile.TextChanged += (_, _) => UpdatePasswordButtons();
            txtOutputFile.TextChanged += (_, _) => UpdatePasswordButtons();
            txtOwnerPassword.TextChanged += (_, _) => UpdatePasswordButtons();
            UpdatePasswordButtons();
            labelPassword.SizeChanged += (_, _) => PositionPasswordIcon(pbPasswordLock, labelPassword);
            labelOwnerPassword.SizeChanged += (_, _) => PositionPasswordIcon(pbOwnerPasswordKey, labelOwnerPassword);
            PositionPasswordIcon(pbPasswordLock, labelPassword);
            PositionPasswordIcon(pbOwnerPasswordKey, labelOwnerPassword);

            RegisterOpacityTooltip(nudWatermarkOpacity);
            RegisterOpacityTooltip(lblWatermarkPercent);
            foreach (Control child in nudWatermarkOpacity.Controls)
                RegisterOpacityTooltip(child);

            UpdateUiText();
            LanguageHelper.RefreshOnLanguageChanged(this, _localization, UpdateUiText);
        }

        private void ApplyColors()
        {
            var surface = ActionButtonStyle.Surface;
            var foreground = ActionButtonStyle.Foreground;
            var brass = ActionButtonStyle.Brass;
            var brassText = ActionButtonStyle.BrassText;

            BackColor = ActionButtonStyle.WindowBackground;
            ForeColor = foreground;
            var legendFont = CreateLegendFont();
            foreach (var group in new[] { groupBox1, groupBox2, groupBox3, gbWatermark, gbUnlockMode })
            {
                group.BackColor = surface;
                group.ForeColor = brassText;
                group.Font = legendFont;
            }

            foreach (var label in new[] { label1, label2, label4, labelPassword, labelOwnerPassword, lblWatermarkPercent })
                label.ForeColor = foreground;
            cbWatermark.ForeColor = foreground;
            rbStandard.ForeColor = foreground;
            rbRecovery.ForeColor = foreground;
            cbRecoveryPermission.BackColor = ColorTranslator.FromHtml("#fae2df");
            cbRecoveryPermission.ForeColor = foreground;
            cbWatermark.Paint += CheckboxColors.PaintCheckedBox;
            txtOwnerPassword.ForeColor = foreground;
            foreach (var input in new[] { txtInputFile, txtOutputFile, txtPassword })
            {
                input.BackColor = Color.White;
                input.ForeColor = foreground;
                input.BorderStyle = BorderStyle.FixedSingle;
                var focusLine = new Label
                {
                    BackColor = brass,
                    AutoSize = false,
                    Height = 2,
                    Visible = false
                };
                input.Parent!.Controls.Add(focusLine);

                void UpdateFocusLine()
                {
                    focusLine.SetBounds(input.Left, input.Bottom - focusLine.Height, input.Width, focusLine.Height);
                    focusLine.Visible = input.Focused;
                    focusLine.BringToFront();
                }

                input.GotFocus += (_, _) => UpdateFocusLine();
                input.LostFocus += (_, _) => UpdateFocusLine();
                input.LocationChanged += (_, _) => UpdateFocusLine();
                input.SizeChanged += (_, _) => UpdateFocusLine();
            }

            cmbWatermark.BackColor = Color.White;
            cmbWatermark.ForeColor = foreground;
            nudWatermarkOpacity.BackColor = Color.White;
            nudWatermarkOpacity.ForeColor = foreground;
            foreach (var button in new[]
                     {
                         btnInputBrowse, btnOutputBrowse, btnDefaultOwnerPassword, btnClearOwnerPassword,
                         btnPasswordGenerate, btnPaste, btnCopy
                     })
            {
                button.UseVisualStyleBackColor = false;
                button.BackColor = Color.White;
                button.ForeColor = foreground;
            }

            ActionButtonStyle.Apply(btnSettings, primary: false);
            ActionButtonStyle.Apply(btnClose, primary: false);
            ActionButtonStyle.Apply(btnLock, primary: true);
            lblCopied.ForeColor = brassText;
            lblPasswordLength.ForeColor = brassText;
            linkPasswordHelp.BackColor = surface;
            linkPasswordHelp.LinkColor = brassText;
            linkPasswordHelp.VisitedLinkColor = brassText;
            linkPasswordHelp.ActiveLinkColor = ColorTranslator.FromHtml("#b42e20");
            statusStrip.BackColor = surface;
            statusStrip.ForeColor = foreground;
        }

        internal static Font CreateLegendFont(float emSize = 9.75f)
        {
            foreach (var name in new[] { "Martian Mono Variable", "Martian Mono", "Cascadia Mono", "Consolas" })
            {
                var family = Array.Find(FontFamily.Families,
                    f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
                if (family != null && family.IsStyleAvailable(FontStyle.Regular))
                    return new Font(family, emSize, FontStyle.Regular);
            }

            return new Font(FontFamily.GenericMonospace, emSize, FontStyle.Regular);
        }

        public void SetPresenter(MainPresenter presenter)
        {
            _presenter = presenter;
        }

        #region Properties

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string InputFile
        {
            get => txtInputFile.Text;
            set => txtInputFile.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string OutputFile
        {
            get => txtOutputFile.Text;
            set => txtOutputFile.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string UserPassword
        {
            get => txtPassword.Text;
            set => txtPassword.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? OwnerPassword
        {
            get => txtOwnerPassword.Text;
            set => txtOwnerPassword.Text = value ?? Empty;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool WatermarkEnabled
        {
            get => cbWatermark.Checked;
            set => cbWatermark.Checked = value;
        }

        public int WatermarkOpacityPercent => (int)nudWatermarkOpacity.Value;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string WatermarkText
        {
            get => cmbWatermark.Text;
            set => cmbWatermark.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool LockOnStart { get; set; }

        #endregion

        #region Methods

        public Task ShowErrorAsync(string message, string? statusMessage = null)
        {
            SetStatus(statusMessage ?? message);
            FrmMessageDialog.ShowNotice(this, _localization.Strings, _localization.Strings.ErrorTitle,
                message, MessageBoxIcon.Error);
            return Task.CompletedTask;
        }

        public Task<bool> ShowWarningAsync(string message)
        {
            return Task.FromResult(FrmMessageDialog.Confirm(this, _localization.Strings,
                _localization.Strings.Warning, message, MessageBoxIcon.Warning));
        }

        public Task ShowInfoAsync(string message, string? statusMessage = null)
        {
            SetStatus(statusMessage ?? message);
            FrmMessageDialog.ShowNotice(this, _localization.Strings, _localization.Strings.Information,
                message, MessageBoxIcon.Information);
            return Task.CompletedTask;
        }

        public void SetStatus(string message)
        {
            statusLabel.Text = message;
            statusStrip.Update();
        }

        void IMainView.SetBusy(bool isBusy)
        {
            var enabled = !isBusy;
            groupBox1.Enabled = groupBox2.Enabled = groupBox3.Enabled = enabled;
            gbWatermark.Enabled = gbUnlockMode.Enabled = languagePanel.Enabled = enabled;
            btnClose.Enabled = btnSettings.Enabled = enabled;
            UpdatePasswordButtons();
            UpdateUnlockButton();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (_presenter?.IsBusy == true)
            {
                e.Cancel = true;
            }
        }

        public void UpdateView(bool isInputLocked)
        {
            if (isInputLocked && !_isInputLocked)
            {
                SetStatus(_localization.Strings.StatusReadyOriginalPreserved);
            }
            else if (!isInputLocked && statusLabel.Text == _localization.Strings.StatusReadyOriginalPreserved)
            {
                SetStatus(_localization.Strings.StatusReady);
            }
            _isInputLocked = isInputLocked;
            UpdateClipboardButtons();
            UpdateModeLabels();
            btnLock.Visible = !isInputLocked;
            btnUnlock.Visible = isInputLocked;
            btnSettings.Visible = !isInputLocked;
            btnPasswordGenerate.Visible = !isInputLocked;
            labelOwnerPassword.Visible = !isInputLocked;
            pbOwnerPasswordKey.Visible = !isInputLocked;
            txtOwnerPassword.Visible = !isInputLocked;
            btnDefaultOwnerPassword.Visible = !isInputLocked;
            btnClearOwnerPassword.Visible = !isInputLocked;
            gbWatermark.Visible = !isInputLocked;
            gbUnlockMode.Visible = isInputLocked;
            AcceptButton = isInputLocked ? btnUnlock : btnLock;
            UpdatePasswordLayout();
        }

        private void UpdateClipboardButtons()
        {
            var passwordEmpty = IsNullOrEmpty(txtPassword.Text);
            btnPaste.Visible = passwordEmpty;
            btnCopy.Visible = !passwordEmpty;
            btnPaste.Enabled = !IsNullOrWhiteSpace(Clipboard.GetText());
        }

        private void UpdatePasswordButtons()
        {
            btnClearOwnerPassword.Enabled = !IsNullOrEmpty(OwnerPassword);
            btnLock.Enabled = !_initializingSettings && _presenter?.IsBusy != true
                && !IsNullOrWhiteSpace(InputFile) && !IsNullOrWhiteSpace(OutputFile)
                && (!IsNullOrWhiteSpace(UserPassword) || !IsNullOrWhiteSpace(OwnerPassword));
        }

        private void UpdateModeLabels()
        {
            label4.Text = _isInputLocked ? _localization.Strings.SelectFileToUnlock : _localization.Strings.SelectFileToLock;
            label2.Text = _isInputLocked ? _localization.Strings.SelectPathForUnlockedFile : _localization.Strings.SelectPathForLockedFile;
            labelPassword.Text = _isInputLocked ? _localization.Strings.Password : _localization.Strings.UserPassword;
            txtPassword.PlaceholderText = _isInputLocked ? _localization.Strings.EnterPassword : _localization.Strings.EnterUserPassword;
            txtPassword.AccessibleName = labelPassword.Text;
            txtPassword.UseSystemPasswordChar = _isInputLocked;
            txtPassword.Width = _isInputLocked
                ? btnPaste.Left - txtPassword.Left - LogicalToDeviceUnits(6)
                : btnPasswordGenerate.Left - txtPassword.Left - LogicalToDeviceUnits(6);
            pbPasswordLock.Image = _isInputLocked ? _passwordUnlockImage : _passwordLockImage;
        }

        private void UpdateUnlockModeText()
        {
            var recovery = rbRecovery.Checked;
            btnUnlock.Text = recovery ? _localization.Strings.Recover : _localization.Strings.Unlock;
            ActionButtonStyle.ApplyUnlock(btnUnlock, recovery);
            lblUnlockMode.Text = recovery ? $"⚠  {_localization.Strings.RecoveryModeDescription}" : _localization.Strings.StandardModeDescription;
            lblUnlockMode.BackColor = recovery ? ColorTranslator.FromHtml("#faedcc") : gbUnlockMode.BackColor;
            lblUnlockMode.ForeColor = recovery ? ForeColor : ColorTranslator.FromHtml("#5e5a54");
            cbRecoveryPermission.Visible = recovery;
        }

        private void UpdateUnlockButton()
        {
            btnUnlock.Enabled = gbUnlockMode.Enabled && (!rbRecovery.Checked || cbRecoveryPermission.Checked);
        }

        private void RecoveryPermissionChanged(object? sender, EventArgs e)
        {
            UpdateUnlockButton();
        }

        private void RecoveryModeChanged(object? sender, EventArgs e)
        {
            cbRecoveryPermission.Checked = false;
            UpdateUnlockModeText();
            UpdateUnlockButton();
            UpdatePasswordLayout();
            if (_isInputLocked)
                SetStatus(_localization.Strings.StatusReadyOriginalPreserved);
        }

        private void PositionPasswordIcon(PictureBox icon, Label label)
        {
            icon.Location = new Point(label.Left - icon.Width - LogicalToDeviceUnits(2),
                label.Top + (label.Height - icon.Height) / 2);
        }

        private void UpdatePasswordLayout()
        {
            var gap = LogicalToDeviceUnits(6);
            var bottom = _isInputLocked ? btnPasswordGenerate.Bottom : btnClearOwnerPassword.Bottom;
            foreach (var label in new[] { lblCopied, lblPasswordLength })
            {
                label.Top = bottom + gap;
                if (label.Visible)
                    bottom = label.Bottom;
            }

            groupBox3.Height = bottom + gap + LogicalToDeviceUnits(2);
            gbWatermark.Top = groupBox3.Bottom + gap;
            gbUnlockMode.Top = gbWatermark.Top;
            gbUnlockMode.Height = (rbRecovery.Checked ? cbRecoveryPermission.Bottom : lblUnlockMode.Bottom)
                + LogicalToDeviceUnits(9);
            var actionAreaTop = _isInputLocked ? gbUnlockMode.Bottom : gbWatermark.Bottom;
            var actionPadding = LogicalToDeviceUnits(25);
            var actionTop = actionAreaTop + actionPadding / 2;
            btnClose.Top = btnLock.Top = btnUnlock.Top = btnSettings.Top = actionTop;
            ClientSize = new Size(ClientSize.Width, actionAreaTop + btnClose.Height + actionPadding + statusStrip.Height);
        }

        public Task ShowSettingsAsync()
        {
            using var dialog = new FrmSettings(_settings, _persistence, _localization);
            dialog.ShowDialog(this);
            return Task.CompletedTask;
        }

        public Task<bool> ConfirmOverwriteAsync()
        {
            return Task.FromResult(FrmMessageDialog.ConfirmOverwrite(this, _localization.Strings));
        }

        public Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false)
        {
            using var input = new FrmInputBox(_localization)
            {
                Title = title,
                Prompt = prompt,
                Password = true,
                AllowPasswordReveal = allowPasswordReveal
            };
            return Task.FromResult(input.ShowDialog() == DialogResult.OK ? input.Result : null);
        }

        #endregion

        private void UpdateUiText()
        {
            var strings = _localization.Strings;
            var culture = _localization.Culture;

            // Update form title
            this.Text = strings.ApplicationTitle;
            SetStatus(_isInputLocked ? strings.StatusReadyOriginalPreserved : strings.StatusReady);

            // Update group boxes
            groupBox1.Text = strings.InputFile.ToUpper(culture);
            groupBox2.Text = strings.OutputFile.ToUpper(culture);
            groupBox3.Text = strings.Passwords.ToUpper(culture);
            gbWatermark.Text = strings.Watermark.ToUpper(culture);
            gbUnlockMode.Text = strings.UnlockMode.ToUpper(culture);
            rbStandard.Text = strings.StandardMode;
            rbRecovery.Text = strings.RecoveryMode;
            cbRecoveryPermission.Text = strings.RecoveryPermission;
            UpdateUnlockModeText();

            // Update labels
            label1.Text = strings.Text;
            UpdateModeLabels();
            labelOwnerPassword.Text = strings.OwnerPassword.TrimEnd(':');
            linkPasswordHelp.Text = strings.LearnMore;
            linkPasswordHelp.Left = btnPaste.Right - linkPasswordHelp.Width;
            txtOwnerPassword.SetInputAccessibleName(labelOwnerPassword.Text);
            txtOwnerPassword.SetRevealLabels(strings.ShowPassword, strings.HidePassword);
            lblCopied.Text = strings.CopiedToClipboard;
            lblPasswordLength.Text = strings.PasswordLengthWarning;
            // Show program version
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
            lblVersion.Text = $"{strings.Version}{Join(".", (version ?? "1.0.0").Split('.').Take(3))}";

            // Update buttons
            btnDefaultOwnerPassword.Text = strings.DefaultPassword;
            btnClearOwnerPassword.Text = strings.ClearPassword;
            btnClose.Text = strings.Close;
            btnCopy.Text = strings.Copy;
            btnLock.Text = strings.Lock;
            btnPasswordGenerate.Text = strings.Generate;
            btnPaste.Text = strings.Paste;
            btnSettings.Text = strings.Settings;

            // Update checkbox
            cbWatermark.Text = strings.UseWatermark;
            nudWatermarkOpacity.AccessibleName = strings.WatermarkOpacity;

            // Update placeholders
            txtOwnerPassword.PlaceholderText = strings.EnterOwnerPassword;

            // Keep the selected preset or custom watermark when translating the list.
            var selectedIndex = cmbWatermark.SelectedIndex;
            var text = cmbWatermark.Text;
            var hadPresets = cmbWatermark.Items.Count > 0;
            cmbWatermark.Items.Clear();
            cmbWatermark.Items.AddRange([strings.Sample, strings.WCopy, strings.Confidential, strings.Draft]);
            if (hadPresets && selectedIndex < 0)
                cmbWatermark.Text = text;
            else
                cmbWatermark.SelectedIndex = Math.Max(0, selectedIndex);

            var fileFilter = $"{strings.PDFFiles}|*.pdf|{strings.AllFiles}|*.*";
            dlgOpen.Filter = fileFilter;
            dlgSave.Filter = fileFilter;
        }

        private async void frmMain_Load(object sender, EventArgs e)
        {
            if (_presenter == null)
            {
                throw new InvalidOperationException("Presenter is not set.");
            }

            _initializingSettings = true;
            ((IMainView)this).SetBusy(true);
            var (migrated, passwordLoaded) = await _persistence.InitializeAsync(_settings);
            if (IsDisposed)
                return;

            _localization.SetLanguage(_settings.language);
            if (!LockOnStart && (!migrated || !passwordLoaded))
            {
                var strings = _localization.Strings;
                FrmMessageDialog.ShowNotice(this, strings, strings.ErrorTitle,
                    !migrated ? strings.SettingsMigrationPending : strings.OwnerPasswordStorageUnavailable, MessageBoxIcon.Warning);
            }

            _initializingSettings = false;
            ((IMainView)this).SetBusy(false);
            await _presenter.InitializeAsync();
        }

        private async void btnInputBrowse_Click(object sender, EventArgs e)
        {
            if (dlgOpen.ShowDialog() != DialogResult.OK) return;
            InputFile = dlgOpen.FileName;
            if (_presenter != null) await _presenter.InputFileChangedAsync();
        }

        private void btnOutputBrowse_Click(object sender, EventArgs e)
        {
            if (dlgSave.ShowDialog() == DialogResult.OK)
            {
                OutputFile = dlgSave.FileName;
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnPasswordGenerate_Click(object sender, EventArgs e)
        {
            _presenter?.GeneratePassword();
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            if (!IsNullOrEmpty(txtPassword.Text))
            {
                Clipboard.SetText(txtPassword.Text);
                lblCopied.Visible = true;
                UpdatePasswordLayout();
            }
        }

        private void txtPassword_TextChanged(object sender, EventArgs e)
        {
            lblCopied.Visible = false;
            lblPasswordLength.Visible = txtPassword.Text.Length > 32;
            UpdatePasswordButtons();
            UpdateClipboardButtons();
            UpdatePasswordLayout();
        }

        private async void BtnLockClick(object sender, EventArgs e)
        {
            if (_presenter != null) await _presenter.LockAsync();
        }

        private async void BtnUnlockClick(object sender, EventArgs e)
        {
            if (btnUnlock.Enabled && _presenter != null) await _presenter.UnlockAsync(rbRecovery.Checked);
        }

        private async void btnSettings_Click(object sender, EventArgs e)
        {
            if (_presenter != null) await _presenter.ShowSettingsAsync();
        }

        private void btnDefaultOwnerPassword_Click(object sender, EventArgs e)
        {
            _presenter?.UseDefaultOwnerPassword();
        }

        private void linkPasswordHelp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            LanguageHelper.OpenDocumentation("passwords", _localization.Culture);
        }

        private void btnClearOwnerPassword_Click(object sender, EventArgs e)
        {
            txtOwnerPassword.Text = Empty;
        }

        private void cbWatermark_CheckedChanged(object sender, EventArgs e)
        {
            cmbWatermark.Enabled = cbWatermark.Checked;
            nudWatermarkOpacity.Enabled = cbWatermark.Checked;
        }

        private void RegisterOpacityTooltip(Control control)
        {
            control.MouseHover += (sender, e) =>
                watermarkOpacityTooltip.Show(_localization.Strings.Opacity, nudWatermarkOpacity,
                    new Point(0, nudWatermarkOpacity.ClientSize.Height + 4), watermarkOpacityTooltip.AutoPopDelay);
            control.MouseLeave += (sender, e) => watermarkOpacityTooltip.Hide(nudWatermarkOpacity);
        }

        private void btnPaste_Click(object sender, EventArgs e)
        {
            txtPassword.Text = Clipboard.GetText();
        }

        private void btnPaste_MouseHover(object sender, EventArgs e)
        {
            // Keep the Paste button state in sync with the clipboard content when hovering.
            btnPaste.Enabled = !IsNullOrWhiteSpace(Clipboard.GetText());
            // Provide a simple tooltip hint.
            btnPasteTooltip.SetToolTip(btnPaste, btnPaste.Enabled ? btnPaste.Text : "Clipboard is empty");
        }

        private async void FrmMain_DragDrop(object? sender, DragEventArgs e)
        {
            if (_initializingSettings || _presenter?.IsBusy == true) return;

            if (e.Data is ITypedDataObject data &&
                data.TryGetData(DataFormats.FileDrop, out string[]? files) &&
                files is { Length: > 0 })
            {
                InputFile = files[0];
                if (_presenter != null) await _presenter.InputFileChangedAsync();
            }
        }

        private void FrmMain_DragEnter(object? sender, DragEventArgs e)
        {
            if (_initializingSettings || _presenter?.IsBusy == true)
            {
                e.Effect = DragDropEffects.None;
                return;
            }

            if (e.Data is ITypedDataObject data &&
                data.TryGetData(DataFormats.FileDrop, out string[]? files) &&
                files is not null)
            {
                if (files.Length == 1 && Path.GetExtension(files[0]).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    e.Effect = DragDropEffects.Copy; // Allow dropping the file
                }
                else
                {
                    e.Effect = DragDropEffects.None; // Don't allow dropping other files or multiple files
                }
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private async void txtInputFile_TextChanged(object sender, EventArgs e)
        {
            cbRecoveryPermission.Checked = false;
            if (_presenter != null) await _presenter.InputFileChangedAsync();
        }

        private void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // Trigger the visible primary action and suppress the default beep.
                if (btnLock.Visible && btnLock.Enabled)
                {
                    BtnLockClick(btnLock, EventArgs.Empty);
                }
                else if (btnUnlock.Visible && btnUnlock.Enabled)
                {
                    BtnUnlockClick(btnUnlock, EventArgs.Empty);
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void InitializeLanguageButtons()
        {
            // Match the left-to-right order of the flags in the resource.
            var languages = new[]
            {
                (Code: "sk-SK", Name: "Slovenčina"),
                (Code: LanguageHelper.DefaultLanguage, Name: "English"),
                (Code: "cs-CZ", Name: "Čeština"),
                (Code: "fi-FI", Name: "Suomi")
            };
            var resources = new ComponentResourceManager(typeof(FrmMain));
            using var flags = (Bitmap)resources.GetObject("LanguageFlags", CultureInfo.InvariantCulture)!;
            var flagWidth = flags.Width / languages.Length;
            var buttonWidth = languagePanel.Width / languages.Length;
            languagePanel.Left = groupBox1.Right - languagePanel.Width;

            for (var i = 0; i < languages.Length; i++)
            {
                var (code, name) = languages[i];
                var image = flags.Clone(new Rectangle(i * flagWidth, 0, flagWidth, flags.Height), flags.PixelFormat);
                var button = new Button
                {
                    AccessibleName = name,
                    BackgroundImage = image,
                    BackgroundImageLayout = ImageLayout.Zoom,
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat,
                    Margin = Padding.Empty,
                    Size = new Size(buttonWidth, languagePanel.Height),
                    TabIndex = i
                };
                button.FlatAppearance.BorderSize = 0;
                button.Disposed += (_, _) => image.Dispose();
                button.Click += (_, _) =>
                {
                    if (code == _settings.language && code == _localization.Culture.Name) return;

                    var saved = code == _settings.language || _persistence.TrySaveLanguage(_settings, code);
                    _localization.SetLanguage(code);
                    if (!saved)
                    {
                        var strings = _localization.Strings;
                        FrmMessageDialog.ShowNotice(this, strings, strings.ErrorTitle, strings.PreferencesSaveFailed,
                            MessageBoxIcon.Warning);
                    }
                };
                languageToolTip.SetToolTip(button, name);
                languagePanel.Controls.Add(button);
            }
        }
    }

    internal enum FileStatus
    {
        Notexists,
        NotPdf,
        Empty,
        Ok
    }
}
