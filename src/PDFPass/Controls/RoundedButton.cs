using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace PDFPass.Controls;

internal sealed class RoundedButton : Button
{
    private bool _hovered;
    private bool _pressed;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ImageTint { get; set; }

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                                         | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = base.GetPreferredSize(proposedSize);
        return new Size(Math.Max(size.Width, size.Height), size.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var fill = !Enabled ? SystemColors.Control
            : _pressed ? ControlPaint.Dark(BackColor, 0.08f)
            : _hovered ? ControlPaint.Light(BackColor, 0.08f) : BackColor;
        var borderColor = FlatAppearance.BorderColor;
        var hasCustomBorder = !borderColor.IsEmpty;
        var previousPixelOffset = graphics.PixelOffsetMode;
        if (hasCustomBorder)
            graphics.PixelOffsetMode = PixelOffsetMode.Half;

        var bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        // A short straight segment keeps the left and right edges aligned to whole pixels.
        using var outline = CreateOutline(bounds, hasCustomBorder ? 2f : 0f);
        using var brush = new SolidBrush(fill);
        using var border = new Pen(hasCustomBorder ? borderColor : ColorTranslator.FromHtml("#dcd9d2"));
        graphics.FillPath(brush, outline);
        graphics.DrawPath(border, outline);
        if (hasCustomBorder)
            graphics.PixelOffsetMode = previousPixelOffset;

        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        if (!ShowKeyboardCues)
            flags |= TextFormatFlags.HidePrefix;
        var textSize = TextRenderer.MeasureText(graphics, Text, Font, Size.Empty, flags);
        var gap = Image == null || string.IsNullOrEmpty(Text) ? 0 : 4;
        var imageWidth = Image?.Width ?? 0;
        var left = (Width - textSize.Width - imageWidth - gap) / 2;
        if (Image is { } image)
            DrawButtonImage(graphics, image, left, (Height - image.Height) / 2, fill);

        var textBounds = new Rectangle(left + imageWidth + gap, 0, textSize.Width, Height);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, Enabled ? ForeColor : SystemColors.GrayText, flags);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(ClientRectangle, -8, -8), ForeColor, fill);
    }

    private void DrawButtonImage(Graphics graphics, Image image, int left, int top, Color fill)
    {
        if (!Enabled)
        {
            ControlPaint.DrawImageDisabled(graphics, image, left, top, fill);
            return;
        }

        if (ImageTint.IsEmpty)
        {
            graphics.DrawImageUnscaled(image, left, top);
            return;
        }

        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix
        {
            Matrix00 = 0,
            Matrix11 = 0,
            Matrix22 = 0,
            Matrix40 = ImageTint.R / 255f,
            Matrix41 = ImageTint.G / 255f,
            Matrix42 = ImageTint.B / 255f
        });
        graphics.DrawImage(image, new Rectangle(left, top, image.Width, image.Height),
            0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }

    private static GraphicsPath CreateOutline(RectangleF bounds, float straightSide)
    {
        var outline = new GraphicsPath();
        var diameter = bounds.Height - straightSide;
        if (straightSide == 0f)
        {
            outline.AddArc(bounds.Left, bounds.Top, diameter, diameter, 90, 180);
            outline.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 180);
        }
        else
        {
            outline.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            outline.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            outline.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            outline.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        }
        outline.CloseFigure();
        return outline;
    }

    protected override void OnMouseEnter(System.EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(System.EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space)
        {
            _pressed = true;
            Invalidate();
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space)
        {
            _pressed = false;
            Invalidate();
        }

        base.OnKeyUp(e);
    }

    protected override void OnLostFocus(System.EventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnLostFocus(e);
    }
}