using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

/// <summary>Friendly illustration + message shown when a list has nothing to display.</summary>
internal sealed class EmptyState : Control
{
    private string _title = string.Empty;
    private string _message = string.Empty;

    public EmptyState()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
    }

    public void SetText(string title, string message)
    {
        _title = title;
        _message = message;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Background);

        int iconSize = Theme.S(84);
        int blockHeight = iconSize + Theme.S(20) + Theme.S(32) + Theme.S(56);
        int top = Math.Max(Theme.S(10), (Height - blockHeight) / 2);
        var icon = new Rectangle((Width - iconSize) / 2, top, iconSize, iconSize);

        using (var fill = new SolidBrush(Theme.PrimaryLight))
            g.FillEllipse(fill, icon);
        using (var pen = new Pen(Theme.Primary, Theme.S(5)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            float x = icon.X, y = icon.Y, s = icon.Width;
            g.DrawLines(pen, new[]
            {
                new PointF(x + s * 0.30f, y + s * 0.52f),
                new PointF(x + s * 0.45f, y + s * 0.67f),
                new PointF(x + s * 0.72f, y + s * 0.36f)
            });
        }

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        int textTop = icon.Bottom + Theme.S(20);
        TextRenderer.DrawText(g, _title, Theme.Font(14f, FontStyle.Bold),
            new Rectangle(0, textTop, Width, Theme.S(32)), Theme.TextPrimary, flags);
        TextRenderer.DrawText(g, _message, Theme.Font(10f),
            new Rectangle(Theme.S(30), textTop + Theme.S(34), Math.Max(10, Width - Theme.S(60)), Theme.S(56)), Theme.TextSecondary, flags);
    }
}
