using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace TodoListApp.Controls;

public enum ButtonKind { Primary, Secondary, Danger, Ghost, Nav }

/// <summary>A flat button with rounded corners and hover / pressed states.</summary>
internal sealed class RoundedButton : Button
{
    private bool _hover, _pressed;
    private ButtonKind _kind = ButtonKind.Secondary;
    private bool _selected;

    public RoundedButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.Font(9.5f, FontStyle.Regular);
        Size = new Size(Theme.S(96), Theme.S(36));
        UseVisualStyleBackColor = false;
    }

    [DefaultValue(ButtonKind.Secondary)]
    public ButtonKind Kind { get => _kind; set { _kind = value; Invalidate(); } }

    /// <summary>For navigation buttons: whether this is the current page.</summary>
    [DefaultValue(false)]
    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

    [DefaultValue(8)]
    public int CornerRadius { get; set; } = 8;

    [DefaultValue(false)]
    public bool LeftAligned { get; set; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? BackColor);

        Color back, fore, border = Color.Empty;
        switch (_kind)
        {
            case ButtonKind.Primary:
                back = _pressed ? Color.FromArgb(30, 64, 175) : _hover ? Theme.PrimaryHover : Theme.Primary;
                fore = Color.White;
                break;
            case ButtonKind.Danger:
                back = _pressed ? Color.FromArgb(185, 28, 28) : _hover ? Theme.Danger : Theme.Surface;
                fore = _hover || _pressed ? Color.White : Theme.Danger;
                border = Theme.Danger;
                break;
            case ButtonKind.Ghost:
                back = _pressed ? Color.FromArgb(203, 213, 225) : _hover ? Theme.Background : Theme.Surface;
                fore = Theme.TextPrimary;
                break;
            case ButtonKind.Nav:
                back = _selected ? Theme.SidebarActive : _hover ? Theme.SidebarHover : Theme.Sidebar;
                fore = Color.White;
                break;
            default: // Secondary
                back = _pressed ? Theme.PrimaryLight : _hover ? Color.FromArgb(239, 246, 255) : Theme.Surface;
                fore = Theme.Primary;
                border = Theme.Border;
                break;
        }

        if (!Enabled)
        {
            back = _kind == ButtonKind.Nav ? Theme.Sidebar : Color.FromArgb(226, 232, 240);
            fore = Color.FromArgb(148, 163, 184);
            border = Color.Empty;
        }

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.RoundedRect(rect, Theme.S(CornerRadius)))
        using (var brush = new SolidBrush(back))
        {
            g.FillPath(brush, path);
            if (border != Color.Empty)
            {
                using var pen = new Pen(border);
                g.DrawPath(pen, path);
            }
            if (Focused && ShowFocusCues)
            {
                var inner = Rectangle.Inflate(rect, -3, -3);
                using var focusPath = Theme.RoundedRect(inner, Math.Max(2, Theme.S(CornerRadius) - 2));
                using var focusPen = new Pen(Color.FromArgb(120, fore)) { DashStyle = DashStyle.Dot };
                g.DrawPath(focusPen, focusPath);
            }
        }

        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        flags |= LeftAligned ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        var textRect = LeftAligned ? new Rectangle(Theme.S(18), 0, Width - Theme.S(26), Height) : rect;
        var font = _kind == ButtonKind.Nav && _selected ? Theme.Font(Font.Size, FontStyle.Bold) : Font;
        TextRenderer.DrawText(g, Text, font, textRect, fore, flags);
    }
}
