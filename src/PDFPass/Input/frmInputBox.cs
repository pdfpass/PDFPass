using System;
using System.Drawing;
using System.Windows.Forms;
using PDFPass.Localization;

namespace PDFPass.Input
{
    public partial class FrmInputBox : Form
    {
        private readonly LocalizationService _localization;

        public string Result => txtInput.Text;
        public string? Prompt; // Prompt to be displayed.
        public string? Title; // Title of box
        public bool Password; // Is the input a password?
        public bool AllowPasswordReveal;

        public FrmInputBox(LocalizationService localization)
        {
            _localization = localization;
            InitializeComponent();
            ApplyColors();

            UpdateUiText();
            LanguageHelper.RefreshOnLanguageChanged(this, _localization, UpdateUiText);
        }

        private void ApplyColors()
        {
            var foreground = ColorTranslator.FromHtml("#15130f");
            BackColor = ColorTranslator.FromHtml("#f5f4f0");
            ForeColor = foreground;
            lblPrompt.BackColor = BackColor;
            lblPrompt.ForeColor = foreground;
            txtInput.ForeColor = foreground;

            foreach (var button in new[] { btnOK, btnCancel })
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
            btnOK.Text = strings.Confirm;
            btnCancel.Text = strings.Cancel;
            txtInput.SetRevealLabels(strings.ShowPassword, strings.HidePassword);
            txtInput.PlaceholderText = strings.EnterPassword;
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
    }
}