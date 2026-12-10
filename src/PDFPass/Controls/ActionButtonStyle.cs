using System.Drawing;
using System.Windows.Forms;

namespace PDFPass.Controls;

internal static class ActionButtonStyle
{
    public static readonly Color WindowBackground = ColorTranslator.FromHtml("#f5f4f0");
    public static readonly Color Foreground = ColorTranslator.FromHtml("#15130f");
    public static readonly Color Brass = ColorTranslator.FromHtml("#f2b829");
    public static readonly Color BrassText = ColorTranslator.FromHtml("#7a5800");
    public static readonly Color Surface = ColorTranslator.FromHtml("#e8e6e1");
    private static readonly Color Border = ColorTranslator.FromHtml("#795037");
    private static readonly Color RecoveryRed = ColorTranslator.FromHtml("#ae3033");

    public static void Apply(Button button, bool primary)
    {
        button.BackColor = primary ? Brass : Color.White;
        button.ForeColor = Foreground;
        button.FlatAppearance.BorderColor = Border;
        button.UseVisualStyleBackColor = false;
    }

    public static void ApplyUnlock(RoundedButton button, bool recovery)
    {
        Apply(button, primary: true);
        button.ImageTint = recovery ? Color.White : Color.Empty;
        if (recovery)
        {
            button.BackColor = RecoveryRed;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = RecoveryRed;
        }
    }
}
