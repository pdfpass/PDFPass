using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PDFPass.Controls;
using PDFPass.Input;
using PDFPass.Localization;
using PDFPass.Preferences;
using PDFPass.Resources;
using static System.String;
using Clipboard = System.Windows.Forms.Clipboard;
using MessageBox = System.Windows.Forms.MessageBox;
using Point = System.Drawing.Point;

namespace PDFPass.Main
{
    public partial class FrmMain : Form, IMainView
    {
        private MainPresenter? _presenter;
        private bool _isInputEncrypted;

        public FrmMain()
        {
            InitializeComponent();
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

            // Update UI with localized text
            UpdateUiText();

            // Subscribe to language change events
            LocalizationManager.LanguageChanged += (sender, e) => UpdateUiText();
        }

        private void ApplyColors()
        {
            var background = ColorTranslator.FromHtml("#f5f4f0");
            var surface = ColorTranslator.FromHtml("#e8e6e1");
            var foreground = ColorTranslator.FromHtml("#15130f");
            var brass = ColorTranslator.FromHtml("#f2b829");
            var brassText = ColorTranslator.FromHtml("#7a5800");

            BackColor = background;
            ForeColor = foreground;
            var legendFont = CreateLegendFont();
            foreach (var group in new[] { groupBox1, groupBox2, groupBox3, gbWatermark })
            {
                group.BackColor = surface;
                group.ForeColor = brassText;
                group.Font = legendFont;
            }

            foreach (var label in new[] { label1, label2, label4, labelPassword, labelOwnerPassword, lblWatermarkPercent })
                label.ForeColor = foreground;
            cbWatermark.ForeColor = foreground;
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
                         btnPasswordGenerate, btnPaste, btnCopy,
                         btnClose, btnSettings, btnEncrypt, btnDecrypt
                     })
            {
                button.UseVisualStyleBackColor = false;
                button.BackColor = Color.White;
                button.ForeColor = foreground;
            }

            var borderColor = ColorTranslator.FromHtml("#795037");
            btnSettings.FlatAppearance.BorderColor = borderColor;
            btnClose.FlatAppearance.BorderColor = borderColor;
            btnEncrypt.FlatAppearance.BorderColor = borderColor;

            btnEncrypt.BackColor = brass;
            btnDecrypt.BackColor = brass;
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
        public bool EncryptOnStart { get; set; }

        #endregion

        #region Events

        public event EventHandler? EncryptClick;
        public event EventHandler? DecryptClick;
        public event EventHandler? SettingsClick;
        public event EventHandler? DefaultOwnerPasswordClick;
        public event EventHandler? GeneratePasswordClick;
        public event EventHandler? InputFileChanged;
        public event EventHandler? CloseClick;

        #endregion

        #region Methods

        public void ShowError(string message)
        {
            SetStatus(message);
            MessageBox.Show(message, Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public bool ShowWarning(string message)
        {
            return MessageBox.Show(message, Strings.Warning, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) ==
                   DialogResult.Yes;
        }

        public void ShowInfo(string message)
        {
            SetStatus(message);
            MessageBox.Show(message, Strings.Information, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void SetStatus(string message)
        {
            statusLabel.Text = message;
            statusStrip.Update();
        }

        public void UpdateView(bool isInputEncrypted)
        {
            _isInputEncrypted = isInputEncrypted;
            UpdateClipboardButtons();
            UpdatePasswordLabel();
            btnEncrypt.Visible = !isInputEncrypted;
            btnDecrypt.Visible = isInputEncrypted;
            btnSettings.Visible = !isInputEncrypted;
            btnPasswordGenerate.Enabled = !isInputEncrypted;
            labelOwnerPassword.Visible = !isInputEncrypted;
            pbOwnerPasswordKey.Visible = !isInputEncrypted;
            txtOwnerPassword.Visible = !isInputEncrypted;
            btnDefaultOwnerPassword.Visible = !isInputEncrypted;
            btnClearOwnerPassword.Visible = !isInputEncrypted;
            gbWatermark.Visible = !isInputEncrypted;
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
            btnEncrypt.Enabled = !IsNullOrWhiteSpace(InputFile) && !IsNullOrWhiteSpace(OutputFile)
                && (!IsNullOrWhiteSpace(UserPassword) || !IsNullOrWhiteSpace(OwnerPassword));
        }

        private void UpdatePasswordLabel()
        {
            labelPassword.Text = _isInputEncrypted ? Strings.PasswordForUnlocking : Strings.UserPassword;
            txtPassword.PlaceholderText = _isInputEncrypted ? Strings.EnterPassword : Strings.EnterUserPassword;
            txtPassword.AccessibleName = labelPassword.Text;
            pbPasswordLock.Visible = !_isInputEncrypted;
        }

        private void PositionPasswordIcon(PictureBox icon, Label label)
        {
            icon.Location = new Point(label.Left - icon.Width - LogicalToDeviceUnits(2),
                label.Top + (label.Height - icon.Height) / 2);
        }

        private void UpdatePasswordLayout()
        {
            var gap = LogicalToDeviceUnits(6);
            var bottom = _isInputEncrypted ? btnPasswordGenerate.Bottom : btnClearOwnerPassword.Bottom;
            foreach (var label in new[] { lblCopied, lblPasswordLength })
            {
                label.Top = bottom + gap;
                if (label.Visible)
                    bottom = label.Bottom;
            }

            groupBox3.Height = bottom + gap + LogicalToDeviceUnits(2);
            gbWatermark.Top = groupBox3.Bottom + gap;
            var actionAreaTop = _isInputEncrypted ? groupBox3.Bottom : gbWatermark.Bottom;
            var actionPadding = LogicalToDeviceUnits(25);
            var actionTop = actionAreaTop + actionPadding / 2;
            btnClose.Top = btnEncrypt.Top = btnDecrypt.Top = btnSettings.Top = actionTop;
            ClientSize = new Size(ClientSize.Width, actionAreaTop + btnClose.Height + actionPadding + statusStrip.Height);
        }

        public void CloseForm()
        {
            Close();
        }

        public void ShowSettings()
        {
            using var dialog = new FrmSettings();
            dialog.ShowDialog(this);
        }

        public bool ConfirmOverwrite()
        {
            return MessageBox.Show(this, Strings.ConfirmOverwriteFile, Strings.OverwriteFile,
                MessageBoxButtons.YesNo) == DialogResult.Yes;
        }

        public string? PromptForPassword(string title, string prompt, bool allowPasswordReveal = false)
        {
            using var input = new FrmInputBox
            {
                Title = title,
                Prompt = prompt,
                Password = true,
                AllowPasswordReveal = allowPasswordReveal
            };
            return input.ShowDialog() == DialogResult.OK ? input.Result : null;
        }

        #endregion

        private void UpdateUiText()
        {
            // Update form title
            this.Text = Strings.ApplicationTitle;
            SetStatus(Strings.StatusReady);

            // Update group boxes
            groupBox1.Text = Strings.InputFile.ToUpper();
            groupBox2.Text = Strings.OutputFile.ToUpper();
            groupBox3.Text = Strings.Passwords.ToUpper();
            gbWatermark.Text = Strings.Watermark.ToUpper();

            // Update labels
            label1.Text = Strings.Text;
            label2.Text = Strings.SelectPathForEncryptedFile;
            label4.Text = Strings.SelectFileForEncryption;
            UpdatePasswordLabel();
            labelOwnerPassword.Text = Strings.OwnerPassword.TrimEnd(':');
            linkPasswordHelp.Text = Strings.LearnMore;
            linkPasswordHelp.Left = btnPaste.Right - linkPasswordHelp.Width;
            txtOwnerPassword.SetInputAccessibleName(labelOwnerPassword.Text);
            txtOwnerPassword.UpdateRevealText();
            lblCopied.Text = Strings.CopiedToClipboard;
            lblPasswordLength.Text = Strings.PasswordLengthWarning;
            // Show program version
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
            lblVersion.Text = $"{Strings.Version}{Join(".", (version ?? "1.0.0").Split('.').Take(3))}";

            // Update buttons
            btnDefaultOwnerPassword.Text = Strings.DefaultPassword;
            btnClearOwnerPassword.Text = Strings.ClearPassword;
            btnClose.Text = Strings.Close;
            btnCopy.Text = Strings.Copy;
            btnDecrypt.Text = Strings.Decrypt;
            btnEncrypt.Text = Strings.Encrypt;
            btnPasswordGenerate.Text = Strings.Generate;
            btnPaste.Text = Strings.Paste;
            btnSettings.Text = Strings.Settings;

            // Update checkbox
            cbWatermark.Text = Strings.UseWatermark;
            nudWatermarkOpacity.AccessibleName = Strings.WatermarkOpacity;

            // Update placeholders
            txtOwnerPassword.PlaceholderText = Strings.EnterOwnerPassword;

            // Update combobox items - only if not already populated
            if (cmbWatermark.Items.Count == 0 || cmbWatermark.Items[0]?.ToString() != Strings.Sample)
            {
                var selectedIndex = cmbWatermark.SelectedIndex;
                var text = cmbWatermark.Text;
                var hadPresets = cmbWatermark.Items.Count > 0;
                cmbWatermark.Items.Clear();
                cmbWatermark.Items.Add(Strings.Sample);
                cmbWatermark.Items.Add(Strings.WCopy);
                cmbWatermark.Items.Add(Strings.Confidential);
                cmbWatermark.Items.Add(Strings.Draft);
                if (hadPresets && selectedIndex < 0)
                    cmbWatermark.Text = text;
                else
                    cmbWatermark.SelectedIndex = Math.Max(0, selectedIndex);
            }

            var fileFilter = $"{Strings.PDFFiles}|*.pdf|{Strings.AllFiles}|*.*";
            dlgOpen.Filter = fileFilter;
            dlgSave.Filter = fileFilter;
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            if (_presenter == null)
            {
                throw new InvalidOperationException("Presenter is not set.");
            }

            Settings.Load();
            _presenter.OnFormLoad();
        }

        private void btnInputBrowse_Click(object sender, EventArgs e)
        {
            if (dlgOpen.ShowDialog() != DialogResult.OK) return;
            InputFile = dlgOpen.FileName;
            InputFileChanged?.Invoke(this, EventArgs.Empty);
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
            CloseClick?.Invoke(this, EventArgs.Empty);
        }

        private void btnPasswordGenerate_Click(object sender, EventArgs e)
        {
            GeneratePasswordClick?.Invoke(this, EventArgs.Empty);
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

        private void BtnEncryptClick(object sender, EventArgs e)
        {
            EncryptClick?.Invoke(this, EventArgs.Empty);
        }

        private void BtnDecryptClick(object sender, EventArgs e)
        {
            DecryptClick?.Invoke(this, EventArgs.Empty);
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            SettingsClick?.Invoke(this, EventArgs.Empty);
        }

        private void btnDefaultOwnerPassword_Click(object sender, EventArgs e)
        {
            DefaultOwnerPasswordClick?.Invoke(this, EventArgs.Empty);
        }

        private void linkPasswordHelp_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            LanguageHelper.OpenDocumentation("passwords");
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
                watermarkOpacityTooltip.Show(Strings.Opacity, nudWatermarkOpacity,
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

        private void FrmMain_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data is ITypedDataObject data &&
                data.TryGetData(DataFormats.FileDrop, out string[]? files) &&
                files is { Length: > 0 })
            {
                InputFile = files[0];
                InputFileChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void FrmMain_DragEnter(object? sender, DragEventArgs e)
        {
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

        private void txtInputFile_TextChanged(object sender, EventArgs e)
        {
            InputFileChanged?.Invoke(this, EventArgs.Empty);
        }

        private void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // Trigger the visible primary action and suppress the default beep.
                if (btnEncrypt.Visible && btnEncrypt.Enabled)
                {
                    BtnEncryptClick(btnEncrypt, EventArgs.Empty);
                }
                else if (btnDecrypt.Visible && btnDecrypt.Enabled)
                {
                    BtnDecryptClick(btnDecrypt, EventArgs.Empty);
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
            using var flags = (Bitmap)resources.GetObject("LanguageFlags")!;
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
                    if (code == Settings.language) return;

                    Settings.SaveLanguage(code);
                    LocalizationManager.SetLanguage(code);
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