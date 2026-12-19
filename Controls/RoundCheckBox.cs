using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

/// <summary>A circular check box. It is a real CheckBox, so the CheckedChanged event works as usual.</summary>
internal sealed class RoundCheckBox : CheckBox
{
    public RoundCheckBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        Size = new Size(Theme.S(28), Theme.S(28));
        Cursor = Cursors.Hand;
        Text = string.Empty;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? BackColor);

        int size = Math.Min(Width, Height) - 6;
        var circle = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
        bool hover = ClientRectangle.Contains(PointToClient(Cursor.Position));

        if (Checked)
        {
            using var fill = new SolidBrush(Theme.Success);
            g.FillEllipse(fill, circle);
            using var tick = new Pen(Color.White, Math.Max(2f, size / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            float x = circle.X, y = circle.Y, s = circle.Width;
            g.DrawLines(tick, new[]
            {
                new PointF(x + s * 0.28f, y + s * 0.52f),
                new PointF(x + s * 0.44f, y + s * 0.68f),
                new PointF(x + s * 0.74f, y + s * 0.34f)
            });
        }
        else
        {
            if (hover)
            {
                using var fill = new SolidBrush(Theme.SuccessLight);
                g.FillEllipse(fill, circle);
            }
            using var pen = new Pen(hover ? Theme.Success : Color.FromArgb(148, 163, 184), 2f);
            g.DrawEllipse(pen, circle);
        }

        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(Theme.Primary) { DashStyle = DashStyle.Dot };
            g.DrawEllipse(focus, Rectangle.Inflate(circle, 3, 3));
        }
    }
}
