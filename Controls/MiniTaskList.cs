using TodoListApp.Models;

namespace TodoListApp.Controls;

/// <summary>Read-only compact list used on the dashboard (recent tasks, tasks due today).</summary>
internal sealed class MiniTaskList : Control
{
    private IReadOnlyList<TaskItem> _items = Array.Empty<TaskItem>();
    private string _emptyTitle = "Nothing here";
    private string _emptyMessage = string.Empty;
    private DateTime _today = DateTime.Today;

    public MiniTaskList()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
    }

    public void SetContent(IReadOnlyList<TaskItem> items, DateTime today, string emptyTitle, string emptyMessage)
    {
        _items = items;
        _today = today;
        _emptyTitle = emptyTitle;
        _emptyMessage = emptyMessage;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Theme.Surface);

        if (_items.Count == 0)
        {
            DrawEmpty(g);
            return;
        }

        int rowHeight = Theme.S(54);
        int capacity = Math.Max(1, Height / rowHeight);
        bool truncated = _items.Count > capacity;
        int shown = truncated ? Math.Max(1, capacity - 1) : _items.Count;

        for (int i = 0; i < shown; i++)
            DrawRow(g, _items[i], new Rectangle(0, i * rowHeight, Width, rowHeight), i < shown - 1 || truncated);

        if (truncated)
        {
            TextRenderer.DrawText(g, $"+ {_items.Count - shown} more", Theme.Font(9f), new Rectangle(0, shown * rowHeight, Width, rowHeight),
                Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    private void DrawRow(Graphics g, TaskItem task, Rectangle row, bool divider)
    {
        int dot = Theme.S(10);
        using (var brush = new SolidBrush(task.IsCompleted ? Theme.Success : Theme.PriorityColor(task.Priority)))
            g.FillEllipse(brush, row.X + Theme.S(2), row.Y + (row.Height - dot) / 2, dot, dot);

        int textX = row.X + Theme.S(24);
        int textWidth = row.Width - textX - Theme.S(4);
        var titleFont = task.IsCompleted ? Theme.Font(10f, FontStyle.Strikeout) : Theme.Font(10f, FontStyle.Bold);
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

        TextRenderer.DrawText(g, task.Title, titleFont, new Rectangle(textX, row.Y + Theme.S(6), textWidth, Theme.S(22)),
            task.IsCompleted ? Theme.TextSecondary : Theme.TextPrimary, flags);

        string meta = task.Category;
        Color metaColor = Theme.TextSecondary;
        if (task.DueDate.HasValue)
        {
            meta += "  \u00B7  Due " + Theme.FormatDate(task.DueDate.Value);
            if (task.IsOverdue(_today)) { meta += "  \u00B7  Overdue"; metaColor = Theme.Danger; }
        }
        else meta += "  \u00B7  No due date";

        TextRenderer.DrawText(g, meta, Theme.Font(9f), new Rectangle(textX, row.Y + Theme.S(27), textWidth, Theme.S(20)), metaColor, flags);

        if (divider)
        {
            using var pen = new Pen(Theme.Border);
            g.DrawLine(pen, row.X, row.Bottom - 1, row.Right, row.Bottom - 1);
        }
    }

    private void DrawEmpty(Graphics g)
    {
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        int midY = Height / 2;
        TextRenderer.DrawText(g, _emptyTitle, Theme.Font(11f, FontStyle.Bold), new Rectangle(0, midY - Theme.S(34), Width, Theme.S(28)),
            Theme.TextPrimary, flags);
        TextRenderer.DrawText(g, _emptyMessage, Theme.Font(9.5f), new Rectangle(Theme.S(12), midY - Theme.S(4), Width - Theme.S(24), Theme.S(48)),
            Theme.TextSecondary, flags);
    }
}
