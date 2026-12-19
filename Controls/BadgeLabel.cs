using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

/// <summary>A small rounded "pill" used for priority and status labels.</summary>
internal sealed class BadgeLabel : Control
{
    private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public BadgeLabel(string text, Color foreground, Color background)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = Theme.Font(8.5f, FontStyle.Bold);
        Text = text;
        ForeColor = foreground;
        BackColor = background;
        AutoSize = true;
        Margin = new Padding(0, 0, Theme.S(6), 0);
        Size = GetPreferredSize(Size.Empty);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, new Size(int.MaxValue, int.MaxValue), Flags);
        return new Size(text.Width + Theme.S(20), text.Height + Theme.S(8));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Surface);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundedRect(rect, Height / 2);
        using var fill = new SolidBrush(BackColor);
        g.FillPath(fill, path);
        TextRenderer.DrawText(g, Text, Font, rect, ForeColor,
            Flags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
