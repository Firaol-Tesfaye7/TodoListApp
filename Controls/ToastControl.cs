using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

public enum ToastKind { Success, Error, Info }

/// <summary>
/// Small non-blocking notification shown at the bottom-right of its parent.
/// A one-shot timer hides it again, and the timer is stopped as soon as it is not needed.
/// </summary>
internal sealed class ToastControl : Control
{
    private readonly System.Windows.Forms.Timer _hideTimer = new() { Interval = 3500 };
    private ToastKind _kind;

    public ToastControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Visible = false;
        Cursor = Cursors.Hand;
        _hideTimer.Tick += HideTimer_Tick;
    }

    private void HideTimer_Tick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        Visible = false;
    }

    protected override void OnClick(EventArgs e)
    {
        _hideTimer.Stop();
        Visible = false;
        base.OnClick(e);
    }

    public void ShowMessage(string message, ToastKind kind)
    {
        _kind = kind;
        Text = message;
        var size = TextRenderer.MeasureText(message, Theme.Font(10f, FontStyle.Bold),
            new Size(Theme.S(420), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        Size = new Size(size.Width + Theme.S(56), size.Height + Theme.S(28));
        using (var path = Theme.RoundedRect(new Rectangle(0, 0, Width, Height), Theme.S(10)))
            Region = new Region(path);   // clip to rounded corners so no square corners show over the cards
        PositionInParent();
        Visible = true;
        BringToFront();
        Invalidate();
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    public void PositionInParent()
    {
        if (Parent == null) return;
        Location = new Point(Parent.ClientSize.Width - Width - Theme.S(24), Parent.ClientSize.Height - Height - Theme.S(24));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Background);

        Color accent = _kind switch { ToastKind.Success => Theme.Success, ToastKind.Error => Theme.Danger, _ => Theme.Primary };
        Color back = _kind switch { ToastKind.Success => Color.FromArgb(240, 253, 244), ToastKind.Error => Color.FromArgb(254, 242, 242), _ => Color.FromArgb(239, 246, 255) };

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.RoundedRect(rect, Theme.S(10)))
        using (var fill = new SolidBrush(back))
        using (var pen = new Pen(accent))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        using (var dot = new SolidBrush(accent))
            g.FillEllipse(dot, Theme.S(16), (Height - Theme.S(12)) / 2, Theme.S(12), Theme.S(12));

        TextRenderer.DrawText(g, Text, Theme.Font(10f, FontStyle.Bold),
            new Rectangle(Theme.S(38), 0, Width - Theme.S(48), Height), Theme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideTimer.Tick -= HideTimer_Tick;
            _hideTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
