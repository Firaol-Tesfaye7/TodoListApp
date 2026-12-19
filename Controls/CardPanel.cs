using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace TodoListApp.Controls;

/// <summary>A white panel with a thin border and rounded corners.</summary>
internal class CardPanel : Panel
{
    public CardPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.Surface;
        Padding = new Padding(Theme.S(16));
    }

    [DefaultValue(12)]
    public int CornerRadius { get; set; } = 12;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundedRect(rect, Theme.S(CornerRadius));
        using var fill = new SolidBrush(BackColor);
        using var pen = new Pen(Theme.Border);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}
