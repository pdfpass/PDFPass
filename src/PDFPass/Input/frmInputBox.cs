using System;
using System.Drawing;
using System.Windows.Forms;
using PDFPass.Localization;
using PDFPass.Preferences;
using PDFPass.Resources;

namespace PDFPass.Input
{
    public partial class FrmInputBox : Form
    {
        public string Result = string.Empty; // The result of the input box action.
        public string? Prompt; // Prompt to be displayed.
        public string? Title; // Title of box
        public bool Password; // Is the input a password?
        public bool AllowPasswordReveal;

        public bool PwdChanged;

        public FrmInputBox()
        {
            InitializeComponent();
            ApplyColors();

            // Update UI text from resources
            UpdateUiText();

            // Subscribe to language change events
            EventHandler languageChanged = (_, _) => UpdateUiText();
            LocalizationManager.LanguageChanged += languageChanged;
            Disposed += (_, _) => LocalizationManager.LanguageChanged -= languageChanged;
        }

        private void ApplyColors()
        {
            var foreground = ColorTranslator.FromHtml("#15130f");
            BackColor = ColorTranslator.FromHtml("#f5f4f0");
            ForeColor = foreground;
            lblPrompt.BackColor = BackColor;
            lblPrompt.ForeColor = foreground;
            txtInput.ForeColor = foreground;

            foreach (var button in new[] { btnOK, btnCancel, btnClose, btnDefaultOwnerPassword })
            {
                button.UseVisualStyleBackColor = false;
                button.BackColor = Color.White;
                button.ForeColor = foreground;
            }

            btnOK.BackColor = ColorTranslator.FromHtml("#f2b829");
        }

        private void UpdateUiText()
        {
            // Update buttons
            btnOK.Text = Strings.Confirm;
            btnCancel.Text = Strings.Cancel;
            btnClose.Text = Strings.Close;
            txtInput.UpdateRevealText();
            btnDefaultOwnerPassword.Text = "🢤"; // Special character - don't localize

            // Update placeholders
            txtInput.PlaceholderText = Strings.EnterPassword;

            // Update tooltips
            toolTipDefaultOwnerPassword.SetToolTip(btnDefaultOwnerPassword, Strings.FillWithDefaultPassword);

            // Note: Don't update Title and Prompt here as they are set dynamically
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            Result = txtInput.Text;
            PwdChanged = true;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Result = string.Empty;
            PwdChanged = true;
            Close();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            PwdChanged = false;
            Close();
        }

        protected override void OnLoad(EventArgs e)
        {
            txtInput.SetPasswordMode(Password, AllowPasswordReveal);
            lblPrompt.Text = Prompt;
            Text = Title;
            base.OnLoad(e);
        }

        private void frmInputBox_Shown(object sender, EventArgs e)
        {
            txtInput.FocusInput();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            txtInput.Text = Settings.owner_password;
        }
    }
}