using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PDFPass.Dialogs;

internal enum MessageDialogPosition
{
    CenterOwner,
    CenterScreen,
    Manual
}

internal sealed record MessageDialogButton(string Text, DialogResult Result);

internal sealed record MessageDialogStyle
{
    public Font? Font { get; init; }
    public Color? Background { get; init; }
    public Color? Foreground { get; init; }
    // When set, the custom background takes precedence over System button rendering.
    public Color? ButtonBackground { get; init; }
    public Color? ButtonForeground { get; init; }
    // Null uses PDFPass pill buttons. System uses native rendering unless ButtonBackground is set.
    // With a custom background, System falls back to Standard so WinForms can draw the color.
    public FlatStyle? ButtonFlatStyle { get; init; }
}

internal sealed record MessageDialogOptions(string Title, string Message, IReadOnlyList<MessageDialogButton> Buttons)
{
    public Icon? Icon { get; init; }
    public MessageBoxIcon Severity { get; init; }
    public string? Heading { get; init; }
    public MessageDialogPosition Position { get; init; } = MessageDialogPosition.CenterOwner;
    // Screen pixels, including negative coordinates on secondary displays.
    public Point ScreenLocation { get; init; }
    // Client dimensions at 96 DPI. Zero uses the measured content size for that dimension.
    public Size ClientSize { get; init; }
    // None selects the first button as the default action.
    public DialogResult DefaultResult { get; init; }
    // None disables Escape and the title-bar close action.
    public DialogResult DismissResult { get; init; }
    public MessageDialogStyle Style { get; init; } = new();
}
