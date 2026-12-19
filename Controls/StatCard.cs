using System.Drawing.Drawing2D;

namespace TodoListApp.Controls;

/// <summary>Dashboard statistic tile: caption, big number, coloured accent and an optional progress bar.</summary>
internal sealed class StatCard : CardPanel
{
    private string _caption = string.Empty;
    private string _value = "0";
    private Color _accent = Theme.Primary;
    private int? _progress;

    public StatCard(string caption, Color accent)
    {
        _caption = caption;
        _accent = accent;
        Padding = new Padding(0);
        MinimumSize = new Size(Theme.S(120), Theme.S(100));
    }

    public string Value
    {
        get => _value;
        set { if (_value != value) { _value = value; Invalidate(); } }
    }

    /// <summary>0-100 to show a progress bar, or null for none.</summary>
    public int? Progress
    {
        get => _progress;
        set { if (_progress != value) { _progress = value; Invalidate(); } }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int pad = Theme.S(18);

        // accent marker
        using (var accent = new SolidBrush(_accent))
        using (var path = Theme.RoundedRect(new Rectangle(pad, pad, Theme.S(28), Theme.S(5)), Theme.S(2)))
            g.FillPath(accent, path);

        TextRenderer.DrawText(g, _caption, Theme.Font(9.5f), new Rectangle(pad, pad + Theme.S(12), Width - pad * 2, Theme.S(22)),
            Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, _value, Theme.Font(24f, FontStyle.Bold), new Rectangle(pad, pad + Theme.S(34), Width - pad * 2, Theme.S(44)),
            Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        if (_progress.HasValue)
        {
            int barHeight = Theme.S(8);
            var track = new Rectangle(pad, Height - pad - barHeight + Theme.S(2), Width - pad * 2, barHeight);
            using (var trackPath = Theme.RoundedRect(track, barHeight / 2))
            using (var trackBrush = new SolidBrush(Theme.Border))
                g.FillPath(trackBrush, trackPath);

            int fillWidth = (int)(track.Width * Math.Clamp(_progress.Value, 0, 100) / 100.0);
            if (fillWidth > 0)
            {
                var fill = new Rectangle(track.X, track.Y, Math.Max(fillWidth, barHeight), track.Height);
                using var fillPath = Theme.RoundedRect(fill, barHeight / 2);
                using var fillBrush = new SolidBrush(_accent);
                g.FillPath(fillBrush, fillPath);
            }
        }
    }
}
