using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PDFPass.Controls;
using PDFPass.Resources;

namespace PDFPass.Dialogs;

internal sealed partial class FrmMessageDialog : Form
{
    private const int NoCloseClassStyle = 0x0200; // CS_NOCLOSE
    private const string ApplicationTitle = "PDFPass";
    private static readonly Font PrimaryActionFont = new("Segoe UI", 12f, FontStyle.Bold);
    private static readonly Font SecondaryActionFont = new("Segoe UI", 12f);
    private static readonly Font MessageFont = new("Segoe UI", 11f, FontStyle.Bold);
    private static readonly Font HeadingFont = new("Segoe UI", 9f, FontStyle.Bold);

    private readonly MessageDialogOptions _options;
    private readonly Color _cardColor;
    private readonly (Color Foreground, Color Background) _severityColors;
    private readonly bool _hasMessageIcon;
    private readonly Rectangle? _ownerBounds;
    private readonly Rectangle _workingArea;
    private readonly Button _defaultButton;
    private readonly bool _disableClose;

    public static void ShowNotice(Form? owner, Strings strings, string heading, string message, MessageBoxIcon severity) =>
        Show(owner, new MessageDialogOptions(ApplicationTitle, message, [new(strings.DialogOk, DialogResult.OK)])
        {
            Heading = heading,
            Severity = severity,
            DismissResult = DialogResult.OK
        });

    public static bool Confirm(Form owner, Strings strings, string heading, string message, MessageBoxIcon severity) =>
        Show(owner, new MessageDialogOptions(ApplicationTitle, message,
            [new(strings.DialogYes, DialogResult.Yes), new(strings.DialogNo, DialogResult.No)])
        {
            Heading = heading,
            Severity = severity,
            DefaultResult = DialogResult.No
        }) == DialogResult.Yes;

    public static bool ConfirmOverwrite(Form owner, Strings strings) =>
        Show(owner, new MessageDialogOptions(ApplicationTitle, strings.ConfirmOverwriteFile,
            [new(strings.DialogCancel, DialogResult.No), new(strings.DialogReplace, DialogResult.Yes)])
        {
            Heading = strings.Warning,
            Severity = MessageBoxIcon.Warning,
            DefaultResult = DialogResult.Yes
        }) == DialogResult.Yes;

    public static DialogResult Show(Form? owner, MessageDialogOptions options)
    {
        using var dialog = new FrmMessageDialog(owner, options);
        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private FrmMessageDialog(Form? owner, MessageDialogOptions options)
    {
        _options = options;
        _hasMessageIcon = options.Icon is not null || options.Severity != MessageBoxIcon.None;
        _severityColors = options.Severity switch
        {
            MessageBoxIcon.Error => (Color.FromArgb(146, 44, 43), Color.FromArgb(246, 223, 221)),
            MessageBoxIcon.Information => (Color.FromArgb(34, 84, 125), Color.FromArgb(220, 235, 245)),
            _ => (ActionButtonStyle.BrassText, ControlPaint.LightLight(ActionButtonStyle.Brass))
        };
        _disableClose = options.DismissResult == DialogResult.None;
        if (options.Buttons.Count == 0 || options.Buttons.Any(button => button.Result == DialogResult.None) ||
            options.Buttons.Select(button => button.Result).Distinct().Count() != options.Buttons.Count)
        {
            throw new ArgumentException("Supply at least one button with a unique, non-empty dialog result.", nameof(options));
        }

        InitializeComponent();
        Text = options.Title;
        ShowInTaskbar = owner is null;
        AccessibleDescription = options.Message;
        if (options.Heading is not null && owner is not null)
        {
            Icon = owner.Owner?.Icon ?? owner.Icon;
            ShowIcon = true;
        }
        messageText.Text = options.Message;
        messageIcon.Visible = _hasMessageIcon;
        messageHeading.Visible = options.Heading is not null;
        messageHeading.Text = options.Heading?.ToUpper(System.Globalization.CultureInfo.CurrentUICulture);

        var style = options.Style;
        Font = style.Font ?? Font;
        BackColor = style.Background ?? ActionButtonStyle.WindowBackground;
        ForeColor = style.Foreground ?? ActionButtonStyle.Foreground;
        _cardColor = style.Background ?? ActionButtonStyle.Surface;
        messageIcon.BackColor = _cardColor;
        messageHeading.BackColor = _cardColor;
        messageHeading.ForeColor = style.Foreground ?? _severityColors.Foreground;
        messageHeading.Font = style.Font ?? HeadingFont;
        messageText.BackColor = _cardColor;
        messageText.ForeColor = ForeColor;
        messageText.Font = style.Font ?? MessageFont;

        var defaultResult = options.DefaultResult == DialogResult.None ? options.Buttons[0].Result : options.DefaultResult;
        var buttonFlatStyle = style.ButtonBackground.HasValue && style.ButtonFlatStyle == FlatStyle.System
            ? FlatStyle.Standard
            : style.ButtonFlatStyle;
        foreach (var spec in options.Buttons)
        {
            Button button;
            if (buttonFlatStyle is { } flatStyle)
                button = new Button { FlatStyle = flatStyle };
            else
            {
                var primary = spec.Result == defaultResult;
                var pill = new RoundedButton { Font = style.Font ?? (primary ? PrimaryActionFont : SecondaryActionFont) };
                ActionButtonStyle.Apply(pill, primary);
                button = pill;
            }
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.DialogResult = spec.Result;
            button.TabIndex = actions.Controls.Count;
            button.Text = spec.Text;
            if (style.ButtonBackground is { } background)
            {
                button.BackColor = background;
                button.UseVisualStyleBackColor = false;
            }
            if (style.ButtonForeground is { } foreground)
                button.ForeColor = foreground;
            actions.Controls.Add(button);
        }

        var buttons = actions.Controls.OfType<Button>().ToArray();
        _defaultButton = FindButton(defaultResult);
        AcceptButton = _defaultButton;
        if (options.DismissResult != DialogResult.None)
            CancelButton = FindButton(options.DismissResult);

        Button FindButton(DialogResult result) => buttons.SingleOrDefault(button => button.DialogResult == result)
            ?? throw new ArgumentException("The default and dismiss results must match dialog buttons.", nameof(options));

        _ownerBounds = owner?.WindowState == FormWindowState.Minimized ? owner.RestoreBounds : owner?.Bounds;
        var screen = options.Position == MessageDialogPosition.Manual
            ? Screen.FromPoint(options.ScreenLocation)
            : owner is null ? Screen.FromPoint(Cursor.Position) : Screen.FromControl(owner);
        _workingArea = screen.WorkingArea;
        // Create the handle on the destination display so layout uses its DPI.
        Location = GetLocation(options.Position, _workingArea, _ownerBounds, Size, options.ScreenLocation);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        LayoutContents(_workingArea);
        Location = GetLocation(_options.Position, _workingArea, _ownerBounds, Size, _options.ScreenLocation);
        ActiveControl = _defaultButton;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            if (_disableClose)
                parameters.ClassStyle |= NoCloseClassStyle;
            return parameters;
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (!e.Cancel && Visible)
        {
            // WinForms applies the suggested DPI bounds after raising the event.
            BeginInvoke(() =>
            {
                if (!Visible)
                    return;

                var area = Screen.FromControl(this).WorkingArea;
                LayoutContents(area);
                Location = GetLocation(MessageDialogPosition.Manual, area, null, Size, Location);
            });
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && DialogResult == DialogResult.Cancel)
        {
            if (_disableClose)
                e.Cancel = true;
            else
                DialogResult = _options.DismissResult;
        }
        base.OnFormClosing(e);
    }

    private void LayoutContents(Rectangle workingArea)
    {
        SuspendLayout();
        actions.SuspendLayout();

        var padding = LogicalToDeviceUnits(8);
        var actionGap = LogicalToDeviceUnits(8);
        var cardPadding = LogicalToDeviceUnits(16);
        var headingHeight = _options.Heading is null ? 0 : messageHeading.PreferredHeight + LogicalToDeviceUnits(6);
        var iconSize = _hasMessageIcon ? LogicalToDeviceUnits(48) : 0;
        var iconColumn = iconSize == 0 ? 0 : iconSize + LogicalToDeviceUnits(12);
        var messageInset = 2 * cardPadding + iconColumn;
        var frame = Size - ClientSize;
        var availableWidth = Math.Max(1, workingArea.Width - frame.Width - 2 * padding);
        var availableHeight = Math.Max(2, workingArea.Height - frame.Height - 2 * padding - actionGap);

        foreach (Button button in actions.Controls)
        {
            button.Margin = new Padding(LogicalToDeviceUnits(4));
            button.MinimumSize = new Size(LogicalToDeviceUnits(_options.Heading is null ? 84 : 112),
                LogicalToDeviceUnits(button is RoundedButton ? 37 : 30));
        }

        var naturalActions = actions.GetPreferredSize(Size.Empty);
        var minWidth = actions.Controls.OfType<Button>().Max(button => button.PreferredSize.Width + button.Margin.Horizontal);
        minWidth = Math.Min(availableWidth, Math.Max(minWidth, messageInset + LogicalToDeviceUnits(80)));
        var maximumTextWidth = LogicalToDeviceUnits(320);
        var preferredTextWidth = Math.Clamp(availableWidth - messageInset, 1, maximumTextWidth);
        var naturalTextWidth = Math.Min(MeasureMessage(preferredTextWidth).Width, preferredTextWidth);
        var width = _options.ClientSize.Width > 0
            ? LogicalToDeviceUnits(_options.ClientSize.Width) - 2 * padding
            : Math.Max(LogicalToDeviceUnits(296), Math.Max(naturalActions.Width, naturalTextWidth + messageInset));
        width = Math.Clamp(width, minWidth, availableWidth);

        var actionSize = actions.GetPreferredSize(new Size(width, 0));
        var minBodyHeight = Math.Min(availableHeight - 1,
            2 * cardPadding + Math.Max(iconSize, headingHeight + messageText.Font.Height));
        var actionHeight = Math.Min(actionSize.Height, availableHeight - minBodyHeight);
        var textWidth = Math.Clamp(width - messageInset, 1, maximumTextWidth);
        var measuredHeight = MeasureMessage(textWidth).Height + LogicalToDeviceUnits(4);
        var bodyHeight = 2 * cardPadding + Math.Max(iconSize, headingHeight + measuredHeight);
        var height = _options.ClientSize.Height > 0
            ? LogicalToDeviceUnits(_options.ClientSize.Height) - 2 * padding - actionGap
            : bodyHeight + actionHeight;
        height = Math.Clamp(height, actionHeight + minBodyHeight, availableHeight);
        bodyHeight = height - actionHeight;

        ClientSize = new Size(width + 2 * padding, height + 2 * padding + actionGap);
        messageCard.SetBounds(padding, padding, width, bodyHeight);
        messageIcon.SetBounds(cardPadding, cardPadding, iconSize, iconSize);
        messageHeading.SetBounds(cardPadding + iconColumn, cardPadding, textWidth, headingHeight);
        var messageHeight = Math.Max(1, bodyHeight - 2 * cardPadding - headingHeight);
        messageText.SetBounds(cardPadding + iconColumn, cardPadding + headingHeight, textWidth, messageHeight);
        var overflow = measuredHeight > messageHeight;
        messageText.ScrollBars = overflow ? ScrollBars.Vertical : ScrollBars.None;
        messageText.TabStop = overflow;

        var actionWidth = Math.Min(width, actionSize.Width);
        actions.SetBounds(ClientSize.Width - padding - actionWidth, padding + bodyHeight + actionGap, actionWidth, actionHeight);
        actions.ResumeLayout();
        ResumeLayout();
    }

    private Size MeasureMessage(int width) => TextRenderer.MeasureText(messageText.Text, messageText.Font,
        new Size(Math.Max(1, width), int.MaxValue),
        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);

    private void MessageCardPaint(object? sender, PaintEventArgs e) =>
        FillRounded(e.Graphics, messageCard.ClientRectangle, LogicalToDeviceUnits(16), _cardColor);

    private void MessageIconPaint(object? sender, PaintEventArgs e)
    {
        var bounds = messageIcon.ClientRectangle;
        if (_options.Icon is { } icon)
        {
            bounds.Inflate(-LogicalToDeviceUnits(8), -LogicalToDeviceUnits(8));
            e.Graphics.DrawIcon(icon, bounds);
            return;
        }

        FillRounded(e.Graphics, bounds, LogicalToDeviceUnits(12), _severityColors.Background);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var scale = bounds.Width / 48f;
        var state = e.Graphics.Save();
        e.Graphics.ScaleTransform(scale, scale);
        using var pen = new Pen(_severityColors.Foreground, 2.4f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var dot = new SolidBrush(pen.Color);
        switch (_options.Severity)
        {
            case MessageBoxIcon.Error:
                e.Graphics.DrawEllipse(pen, 11, 11, 26, 26);
                e.Graphics.DrawLine(pen, 19.5f, 19.5f, 28.5f, 28.5f);
                e.Graphics.DrawLine(pen, 28.5f, 19.5f, 19.5f, 28.5f);
                break;
            case MessageBoxIcon.Information:
                e.Graphics.DrawEllipse(pen, 11, 11, 26, 26);
                e.Graphics.FillEllipse(dot, 22.5f, 16.5f, 3f, 3f);
                e.Graphics.DrawLine(pen, 24, 23, 24, 30);
                break;
            case MessageBoxIcon.Question:
                e.Graphics.DrawEllipse(pen, 11, 11, 26, 26);
                e.Graphics.DrawArc(pen, 20, 17, 8, 8, 180, 270);
                e.Graphics.DrawLine(pen, 24, 25, 24, 27);
                e.Graphics.FillEllipse(dot, 22.7f, 29, 2.6f, 2.6f);
                break;
            case MessageBoxIcon.Warning:
                PointF[] triangle = [new(24, 12), new(37, 34), new(11, 34)];
                e.Graphics.DrawPolygon(pen, triangle);
                e.Graphics.DrawLine(pen, 24, 20, 24, 26);
                e.Graphics.FillEllipse(dot, 22.7f, 28.5f, 2.6f, 2.6f);
                break;
        }
        e.Graphics.Restore(state);
    }

    private static void FillRounded(Graphics graphics, Rectangle bounds, int radius, Color color)
    {
        if (bounds.Width < 2 * radius || bounds.Height < 2 * radius)
            return;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var outline = new GraphicsPath();
        outline.AddRoundedRectangle(bounds, new Size(radius, radius));
        using var brush = new SolidBrush(color);
        graphics.FillPath(brush, outline);
    }

    internal static Point GetLocation(MessageDialogPosition position, Rectangle workingArea, Rectangle? ownerBounds,
        Size dialogSize, Point screenLocation)
    {
        if (position != MessageDialogPosition.Manual)
        {
            var anchor = position == MessageDialogPosition.CenterOwner && ownerBounds is { } owner
                ? owner
                : workingArea;
            screenLocation = new Point(anchor.Left + (anchor.Width - dialogSize.Width) / 2,
                anchor.Top + (anchor.Height - dialogSize.Height) / 2);
        }

        return new Point(
            Math.Clamp(screenLocation.X, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - dialogSize.Width)),
            Math.Clamp(screenLocation.Y, workingArea.Top, Math.Max(workingArea.Top, workingArea.Bottom - dialogSize.Height)));
    }
}
