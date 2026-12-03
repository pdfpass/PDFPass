using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Windows.Forms;

namespace PDFPass.Controls;

internal sealed class PasswordTextBox : UserControl
{
    private static readonly Color OutlineColor = ColorTranslator.FromHtml("#d3d3d3");
    private static readonly Color FocusColor = ColorTranslator.FromHtml("#f2b829");

    private readonly TextBox _input = new() { BorderStyle = BorderStyle.None, PasswordChar = '*' };
    private readonly Font _eyeFont = new("Segoe MDL2 Assets", 10F);
    private readonly ToolTip _toolTip = new();
    private readonly Button _revealButton;
    private bool _allowReveal = true;
    private string _showPasswordLabel = string.Empty;
    private string _hidePasswordLabel = string.Empty;

    public PasswordTextBox()
    {
        BackColor = Color.White;
        _revealButton = new Button
        {
            FlatStyle = FlatStyle.Flat,
            Font = _eyeFont,
            Text = "\uE890", // View
            TabIndex = 1
        };
        _revealButton.FlatAppearance.BorderSize = 0;
        _revealButton.Click += (_, _) =>
        {
            _input.PasswordChar = _input.PasswordChar == '*' ? '\0' : '*';
            UpdateRevealText();
        };
        _input.TextChanged += (_, e) => OnTextChanged(e);
        _input.KeyDown += (_, e) => OnKeyDown(e);

        Controls.Add(_input);
        Controls.Add(_revealButton);
        Layout += (_, _) => LayoutField();
        Enter += (_, _) => Invalidate();
        Leave += (_, _) => Invalidate();
        LayoutField();
    }

    [AllowNull]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Text
    {
        get => _input.Text;
        set => _input.Text = value;
    }

    [DefaultValue(32767)]
    public int MaxLength
    {
        get => _input.MaxLength;
        set => _input.MaxLength = value;
    }

    [DefaultValue("")]
    public string PlaceholderText
    {
        get => _input.PlaceholderText;
        set => _input.PlaceholderText = value;
    }

    internal void SetPasswordMode(bool masked, bool allowReveal)
    {
        _input.PasswordChar = masked ? '*' : '\0';
        _allowReveal = masked && allowReveal;
        _revealButton.Visible = _allowReveal;
        LayoutField();
        UpdateRevealText();
    }

    internal void FocusInput() => _input.Focus();

    internal void SetInputAccessibleName(string name) => _input.AccessibleName = name;

    internal void SetRevealLabels(string showPassword, string hidePassword)
    {
        _showPasswordLabel = showPassword;
        _hidePasswordLabel = hidePassword;
        UpdateRevealText();
    }

    private void UpdateRevealText()
    {
        var label = _input.PasswordChar == '*' ? _showPasswordLabel : _hidePasswordLabel;
        _revealButton.AccessibleName = label;
        _toolTip.SetToolTip(_revealButton, label);
    }

    private void LayoutField()
    {
        var buttonWidth = _allowReveal ? LogicalToDeviceUnits(28) : 0;
        var textPadding = LogicalToDeviceUnits(3);
        _input.SetBounds(textPadding, (ClientSize.Height - _input.Height) / 2,
            ClientSize.Width - buttonWidth - 2 * textPadding, _input.Height);
        _revealButton.SetBounds(ClientSize.Width - buttonWidth - 1, 1, buttonWidth, ClientSize.Height - 3);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var outline = new Pen(OutlineColor);
        e.Graphics.DrawRectangle(outline, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        if (ContainsFocus)
        {
            using var focus = new SolidBrush(FocusColor);
            e.Graphics.FillRectangle(focus, 0, ClientSize.Height - 2, ClientSize.Width, 2);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _toolTip.Dispose();
            _eyeFont.Dispose();
        }
    }
}
