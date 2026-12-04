using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using PDFPass.Controls;
using PDFPass.Dialogs;
using PDFPass.Localization;
using PDFPass.Main;

namespace PDFPass.Preferences
{
    public partial class FrmSettings : Form
    {
        private readonly SettingsState _settings;
        private readonly WindowsSettings _persistence;
        private readonly LocalizationService _localization;
        private bool _credentialWritePending;
        private bool _dialogClosing;

        internal FrmSettings(SettingsState settings, WindowsSettings persistence, LocalizationService localization)
        {
            _settings = settings;
            _persistence = persistence;
            _localization = localization;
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
            foreach (var group in new[] { groupBox1, groupBox2, grpPermissions })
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

            cboLockAlgorithm.BackColor = Color.White;
            cboLockAlgorithm.ForeColor = foreground;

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
            var strings = _localization.Strings;
            var culture = _localization.Culture;

            // Update form title
            this.Text = strings.SettingsTitle;

            // Update labels
            label1.Text = strings.Copyright;
            label3.Text = strings.Algorithm;
            var permissionsWarning = strings.PermissionsIgnoredWarning;
            var learnMore = strings.LearnMore;
            label4.Text = $"{permissionsWarning} {learnMore}";
            label4.Links.Clear();
            label4.Links.Add(permissionsWarning.Length + 1, learnMore.Length);
            label5.Text = strings.Parameters;
            label6.Text = strings.OutputFilePathAdded;
            lblOwnerPassword.Text = strings.OwnerPassword;
            txtOwnerPassword.SetRevealLabels(strings.ShowPassword, strings.HidePassword);

            // Update buttons
            btnOK.Text = strings.Confirm;
            btnCancel.Text = strings.Cancel;
            // ReSharper disable once LocalizableElement
            btnRunBrowse.Text = "..."; // This is not a text to localize

            // Update group boxes
            groupBox1.Text = strings.AfterLocking.ToUpper(culture);
            groupBox2.Text = strings.LockOptions.ToUpper(culture);
            grpPermissions.Text = strings.Permissions.ToUpper(culture);

            // Update checkboxes
            chkOpen.Text = strings.OpenOutputFile;
            chkShowFolder.Text = strings.OpenFileInExplorer;
            chkCloseAfterCompletion.Text = strings.ClosePDFPass;
            chkConfirmationDialog.Text = strings.ShowLockSuccessDialog;
            chkRun.Text = strings.RunProgram;
            chkAlwaysDefaultOwnerPassword.Text = strings.SetAutomatically;
            chkDegradedPrinting.Text = strings.AllowPrintingLowRes;
            chkAssembly.Text = strings.AllowPageArrangement;
            chkScreenreaders.Text = strings.AllowAccessTechnologies;
            chkForms.Text = strings.AllowFillForm;
            chkNotations.Text = strings.AllowAddAnnotations;
            chkModifying.Text = strings.AllowDocumentModification;
            chkCopying.Text = strings.AllowContentCopy;
            chkPrinting.Text = strings.AllowPrintingHighRes;
            chkLockMetadata.Text = strings.LockMetadata;
            chkPasswordConfirmation.Text = strings.ConfirmPassword;

            // Update placeholders and tooltips
            txtArguments.PlaceholderText = strings.ParametersPlaceholder;
            txtRun.PlaceholderText = strings.ProgramPathPlaceholder;
            txtOwnerPassword.PlaceholderText = strings.PermanentOwnerPassword;

            // Update link label
            linkDonate.Text = strings.SupportDeveloper;

            // Update dialog filter
            dlgOpen.Filter = new StringBuilder().Append(strings.ExecutableFiles)
                .Append("|*.exe;*.bat;*.com|")
                .Append(strings.AllFiles)
                .Append("|*.*")
                .ToString();

            // Load locking types with localized descriptions
            var lockAlgorithms = new Dictionary<int, string>
            {
                { (int)LockAlgorithm.AES_256, strings.AES256Recommended },
                { (int)LockAlgorithm.AES_128, strings.AES128 },
                { (int)LockAlgorithm.RC4_128, strings.RC4128 }
            };

            // Attach datasource to combo box.
            cboLockAlgorithm.DataSource = new BindingSource(lockAlgorithms, string.Empty);
            cboLockAlgorithm.DisplayMember = "Value";
            cboLockAlgorithm.ValueMember = "Key";

            // Select the configured locking type.
            cboLockAlgorithm.SelectedIndex =
                cboLockAlgorithm.FindStringExact(lockAlgorithms[(int)_settings.lock_algorithm]);
        }

        private async void frmSettings_Load(object sender, EventArgs e)
        {
            var loaded = _settings.Snapshot();
            SetCredentialOperationPending(true, writing: false);
            try
            {
                await _persistence.LoadAsync(loaded);
            }
            finally
            {
                if (!IsDisposed && !_dialogClosing)
                    SetCredentialOperationPending(false, writing: false);
            }
            if (IsDisposed || _dialogClosing)
                return;

            _settings.ApplyPreferences(loaded.SnapshotPreferences());
            _settings.owner_password = loaded.owner_password;

            // Populate settings to form controls
            chkRun.Checked = _settings.run_after;
            txtRun.Text = _settings.run_after_file;
            txtArguments.Text = _settings.run_after_arguments;
            chkPasswordConfirmation.Checked = _settings.password_confirm;
            chkCloseAfterCompletion.Checked = _settings.close_after;
            chkShowFolder.Checked = _settings.show_folder_after;
            chkOpen.Checked = _settings.open_after;
            chkConfirmationDialog.Checked = _settings.confirmation_dialog_after;

            // Locking options:
            chkLockMetadata.Checked = _settings.lock_metadata;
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

        private async void btnOK_Click(object sender, EventArgs e)
        {
            // Validate RUN file
            if (chkRun.Checked)
            {
                if (!File.Exists(txtRun.Text))
                {
                    var strings = _localization.Strings;
                    FrmMessageDialog.ShowNotice(this, strings, strings.ErrorTitle, strings.RunFileNotExists, MessageBoxIcon.Error);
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

            // Locking options
            if (cboLockAlgorithm.SelectedValue != null)
                edited.lock_algorithm = (LockAlgorithm)cboLockAlgorithm.SelectedValue;
            edited.lock_metadata = chkLockMetadata.Checked;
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
                var strings = _localization.Strings;
                FrmMessageDialog.ShowNotice(this, strings, strings.ErrorTitle, strings.PreferencesSaveFailed, MessageBoxIcon.Warning);
                return;
            }

            var passwordSaved = true;
            var password = txtOwnerPassword.Text;
            if (password != _settings.owner_password)
            {
                SetCredentialOperationPending(true, writing: true);
                try
                {
                    passwordSaved = await _persistence.TrySaveOwnerPasswordAsync(_settings, password);
                }
                finally
                {
                    SetCredentialOperationPending(false, writing: true);
                }
            }

            if (!passwordSaved)
            {
                var strings = _localization.Strings;
                FrmMessageDialog.ShowNotice(this, strings, strings.ErrorTitle, strings.OwnerPasswordStorageUnavailable,
                    MessageBoxIcon.Warning);
                return;
            }

            // Close settings window
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_credentialWritePending && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;

            base.OnFormClosing(e);
            if (!e.Cancel)
                _dialogClosing = true;
        }

        private void SetCredentialOperationPending(bool pending, bool writing)
        {
            _credentialWritePending = pending && writing;
            UseWaitCursor = pending;
            groupBox1.Enabled = groupBox2.Enabled = grpPermissions.Enabled = !pending;
            btnOK.Enabled = !pending;
            btnCancel.Enabled = !_credentialWritePending;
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
            LanguageHelper.OpenDocumentation("permissions", _localization.Culture);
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
