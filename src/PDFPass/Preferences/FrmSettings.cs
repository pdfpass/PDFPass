using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using PDFPass.Controls;
using PDFPass.Localization;
using PDFPass.Main;
using PDFPass.Resources;

namespace PDFPass.Preferences
{
    public partial class FrmSettings : Form
    {
        private readonly SettingsState _settings;
        private readonly WindowsSettings _persistence;

        public FrmSettings() : this(Settings.DefaultState, WindowsSettings.Create())
        {
        }

        internal FrmSettings(SettingsState settings, WindowsSettings persistence)
        {
            _settings = settings;
            _persistence = persistence;
            InitializeComponent();
            ApplyColors();

            // Update UI text from resources
            UpdateUiText();
        }

        private void ApplyColors()
        {
            var foreground = ColorTranslator.FromHtml("#15130f");
            var brassText = ColorTranslator.FromHtml("#7a5800");
            BackColor = ColorTranslator.FromHtml("#f5f4f0");
            ForeColor = foreground;

            var legendFont = FrmMain.CreateLegendFont();
            foreach (var group in new[] { groupBox1, groupBox2 })
            {
                group.BackColor = ColorTranslator.FromHtml("#e8e6e1");
                group.ForeColor = brassText;
                group.Font = legendFont;
                foreach (Control control in group.Controls)
                {
                    if (control is Label or CheckBox)
                        control.ForeColor = foreground;
                    if (control is CheckBox checkBox)
                        checkBox.Paint += CheckboxColors.PaintCheckedBox;
                }
            }

            label4.ForeColor = brassText;
            label6.ForeColor = brassText;
            linkDonate.LinkColor = brassText;
            linkDonate.VisitedLinkColor = brassText;
            linkDonate.ActiveLinkColor = ColorTranslator.FromHtml("#b42e20");

            txtOwnerPassword.ForeColor = foreground;
            foreach (var input in new[] { txtArguments, txtRun })
            {
                input.BackColor = Color.White;
                input.ForeColor = foreground;
                input.BorderStyle = BorderStyle.FixedSingle;
                var focusLine = new Label
                {
                    BackColor = ColorTranslator.FromHtml("#f2b829"),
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

            cboEncryptionType.BackColor = Color.White;
            cboEncryptionType.ForeColor = foreground;

            foreach (var button in new[] { btnOK, btnCancel, btnRunBrowse })
            {
                button.UseVisualStyleBackColor = false;
                button.BackColor = Color.White;
                button.ForeColor = foreground;
            }

            btnOK.BackColor = ColorTranslator.FromHtml("#f2b829");
        }


        private void UpdateUiText()
        {
            // Update form title
            this.Text = Strings.SettingsTitle;

            // Update labels
            label1.Text = Strings.Copyright;
            label2.Text = Strings.PermissionsForOutputFile;
            label3.Text = Strings.Algorithm;
            var permissionsWarning = Strings.PermissionsIgnoredWarning;
            var learnMore = Strings.LearnMore;
            label4.Text = $"{permissionsWarning} {learnMore}";
            label4.Links.Clear();
            label4.Links.Add(permissionsWarning.Length + 1, learnMore.Length);
            label5.Text = Strings.Parameters;
            label6.Text = Strings.OutputFilePathAdded;
            lblOwnerPassword.Text = Strings.OwnerPassword;
            txtOwnerPassword.UpdateRevealText();

            // Update buttons
            btnOK.Text = Strings.Confirm;
            btnCancel.Text = Strings.Cancel;
            // ReSharper disable once LocalizableElement
            btnRunBrowse.Text = "..."; // This is not a text to localize

            // Update group boxes
            groupBox1.Text = Strings.AfterSuccessfulEncryption.ToUpper();
            groupBox2.Text = Strings.EncryptionOptions.ToUpper();

            // Update checkboxes
            chkOpen.Text = Strings.OpenOutputFile;
            chkShowFolder.Text = Strings.OpenFileInExplorer;
            chkCloseAfterCompletion.Text = Strings.ClosePDFPass;
            chkConfirmationDialog.Text = Strings.OpenEncryptionSuccessDialog;
            chkRun.Text = Strings.RunProgram;
            chkAlwaysDefaultOwnerPassword.Text = Strings.SetAutomatically;
            chkDegradedPrinting.Text = Strings.AllowPrintingLowRes;
            chkAssembly.Text = Strings.AllowPageArrangement;
            chkScreenreaders.Text = Strings.AllowAccessTechnologies;
            chkForms.Text = Strings.AllowFillForm;
            chkNotations.Text = Strings.AllowAddAnnotations;
            chkModifying.Text = Strings.AllowDocumentModification;
            chkCopying.Text = Strings.AllowContentCopy;
            chkPrinting.Text = Strings.AllowPrintingHighRes;
            chkEncryptMetadata.Text = Strings.EncryptMetadata;
            chkPasswordConfirmation.Text = Strings.ConfirmPassword;

            // Update placeholders and tooltips
            txtArguments.PlaceholderText = Strings.ParametersPlaceholder;
            txtRun.PlaceholderText = Strings.ProgramPathPlaceholder;
            txtOwnerPassword.PlaceholderText = Strings.PermanentOwnerPassword;

            // Update link label
            linkDonate.Text = Strings.SupportDeveloper;

            // Update dialog filter
            dlgOpen.Filter = new StringBuilder().Append(Strings.ExecutableFiles)
                .Append("|*.exe;*.bat;*.com|")
                .Append(Strings.AllFiles)
                .Append("|*.*")
                .ToString();

            // Load encryption types with localized descriptions
            var encryptionTypes = new Dictionary<int, string>
            {
                { (int)Settings.EncryptionType.AES_256, Strings.AES256Recommended },
                { (int)Settings.EncryptionType.AES_128, Strings.AES128 },
                { (int)Settings.EncryptionType.RC4_128, Strings.RC4128 }
            };

            // Attach datasource to combo box.
            cboEncryptionType.DataSource = new BindingSource(encryptionTypes, string.Empty);
            cboEncryptionType.DisplayMember = "Value";
            cboEncryptionType.ValueMember = "Key";

            // Select the configured encryption type.
            cboEncryptionType.SelectedIndex =
                cboEncryptionType.FindStringExact(encryptionTypes[(int)_settings.encryption_type]);
        }

        private void frmSettings_Load(object sender, EventArgs e)
        {
            _persistence.Load(_settings);

            // Populate settings to form controls
            chkRun.Checked = _settings.run_after;
            txtRun.Text = _settings.run_after_file;
            txtArguments.Text = _settings.run_after_arguments;
            chkPasswordConfirmation.Checked = _settings.password_confirm;
            chkCloseAfterCompletion.Checked = _settings.close_after;
            chkShowFolder.Checked = _settings.show_folder_after;
            chkOpen.Checked = _settings.open_after;
            chkConfirmationDialog.Checked = _settings.confirmation_dialog_after;

            // Encryption options:
            chkEncryptMetadata.Checked = _settings.encrypt_metadata;
            chkPrinting.Checked = _settings.allow_printing;
            chkDegradedPrinting.Checked = _settings.allow_degraded_printing;
            chkModifying.Checked = _settings.allow_modifying;
            chkNotations.Checked = _settings.allow_modifying_annotations;
            chkCopying.Checked = _settings.allow_copying;
            chkForms.Checked = _settings.allow_form_fill;
            chkAssembly.Checked = _settings.allow_assembly;
            chkScreenreaders.Checked = _settings.allow_screenreaders;
            txtOwnerPassword.Text = _settings.owner_password;
            chkAlwaysDefaultOwnerPassword.Checked = _settings.always_default_owner_password;
        }

        private void btnRunBrowse_Click(object sender, EventArgs e)
        {
            var result = dlgOpen.ShowDialog();
            if (result == DialogResult.Cancel)
            {
                return;
            }

            txtRun.Text = dlgOpen.FileName;
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            // Validate RUN file
            if (chkRun.Checked)
            {
                if (!File.Exists(txtRun.Text))
                {
                    MessageBox.Show(Strings.RunFileNotExists, Strings.ErrorTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtRun.Focus();
                    txtRun.SelectAll();
                    return;
                }
            }

            var edited = _settings.Snapshot();
            edited.run_after = chkRun.Checked;
            edited.run_after_file = txtRun.Text;
            edited.run_after_arguments = txtArguments.Text;
            edited.password_confirm = chkPasswordConfirmation.Checked;
            edited.close_after = chkCloseAfterCompletion.Checked;
            edited.show_folder_after = chkShowFolder.Checked;
            edited.open_after = chkOpen.Checked;
            edited.confirmation_dialog_after = chkConfirmationDialog.Checked;

            // Encryption options
            if (cboEncryptionType.SelectedValue != null)
                edited.encryption_type = (Settings.EncryptionType)cboEncryptionType.SelectedValue;
            edited.encrypt_metadata = chkEncryptMetadata.Checked;
            edited.allow_printing = chkPrinting.Checked;
            edited.allow_degraded_printing = chkDegradedPrinting.Checked;
            edited.allow_modifying = chkModifying.Checked;
            edited.allow_modifying_annotations = chkNotations.Checked;
            edited.allow_copying = chkCopying.Checked;
            edited.allow_form_fill = chkForms.Checked;
            edited.allow_assembly = chkAssembly.Checked;
            edited.allow_screenreaders = chkScreenreaders.Checked;
            edited.always_default_owner_password = chkAlwaysDefaultOwnerPassword.Checked;

            if (!_persistence.TrySavePreferences(_settings, edited))
            {
                MessageBox.Show(this, Strings.PreferencesSaveFailed, Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var passwordSaved = txtOwnerPassword.Text == _settings.owner_password ||
                _persistence.TrySaveOwnerPassword(_settings, txtOwnerPassword.Text);
            if (ReferenceEquals(_settings, Settings.DefaultState))
                Settings.CallNotify();

            if (!passwordSaved)
            {
                MessageBox.Show(this, Strings.OwnerPasswordStorageUnavailable, Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Close settings window
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void linkDonate_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenWebSite("https://ko-fi.com/pdfpass");
        }

        private void label4_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            LanguageHelper.OpenDocumentation("permissions");
        }

        private static void OpenWebSite(string urlToOpen)
        {
            var startInfo = new ProcessStartInfo(urlToOpen)
            {
                UseShellExecute = true // Essential for opening in default browser
            };
            Process.Start(startInfo);
        }
    }
}