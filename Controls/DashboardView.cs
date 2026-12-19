using TodoListApp.Services;

namespace TodoListApp.Controls;

/// <summary>
/// The home screen: greeting, current date, statistics, recent tasks and tasks due today.
/// It is a subscriber of TaskService.TaskChanged (through <see cref="LiveView"/>), so the numbers
/// update by themselves whenever a task is added, edited, deleted, completed or reopened.
/// </summary>
internal sealed class DashboardView : LiveView
{
    private readonly Label _welcome = new();
    private readonly Label _date = new();
    private readonly Label _summary = new();
    private readonly StatCard _total = new("Total tasks", Theme.Primary);
    private readonly StatCard _pending = new("Pending", Color.FromArgb(245, 158, 11));
    private readonly StatCard _completed = new("Completed", Theme.Success);
    private readonly StatCard _overdue = new("Overdue", Theme.Danger);
    private readonly StatCard _completion = new("Completion rate", Color.FromArgb(14, 165, 233));
    private readonly MiniTaskList _recent = new();
    private readonly MiniTaskList _dueToday = new();

    public DashboardView(TaskService service) : base(service)
    {
        BuildLayout();
    }

    private void BuildLayout()
    {
        // Fill control first, then the Top panels (the last one added ends up highest).
        var lists = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(0, Theme.S(16), 0, 0)
        };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lists.Controls.Add(BuildListCard("Recent tasks", _recent, new Padding(0, 0, Theme.S(8), 0)), 0, 0);
        lists.Controls.Add(BuildListCard("Due today", _dueToday, new Padding(Theme.S(8), 0, 0, 0)), 1, 0);

        var stats = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Theme.S(124),
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Theme.Background
        };
        for (int i = 0; i < 5; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var cards = new[] { _total, _pending, _completed, _overdue, _completion };
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Dock = DockStyle.Fill;
            cards[i].Margin = new Padding(0, 0, i < cards.Length - 1 ? Theme.S(12) : 0, 0);
            stats.Controls.Add(cards[i], i, 0);
        }

        var header = new BufferedPanel { Dock = DockStyle.Top, Height = Theme.S(104), BackColor = Theme.Background };
        StyleLabel(_summary, 10.5f, FontStyle.Regular, Theme.TextSecondary, Theme.S(30));
        StyleLabel(_date, 11f, FontStyle.Regular, Theme.Primary, Theme.S(28));
        StyleLabel(_welcome, 22f, FontStyle.Bold, Theme.TextPrimary, Theme.S(44));
        _welcome.Text = "Welcome back!";
        header.Controls.Add(_summary);
        header.Controls.Add(_date);
        header.Controls.Add(_welcome);

        Controls.Add(lists);
        Controls.Add(stats);
        Controls.Add(header);
    }

    private static void StyleLabel(Label label, float size, FontStyle style, Color color, int height)
    {
        label.Dock = DockStyle.Top;
        label.Height = height;
        label.Font = Theme.Font(size, style);
        label.ForeColor = color;
        label.BackColor = Theme.Background;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.UseMnemonic = false;
    }

    private static CardPanel BuildListCard(string heading, MiniTaskList list, Padding margin)
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Margin = margin,
            Padding = new Padding(Theme.S(20), Theme.S(16), Theme.S(20), Theme.S(12))
        };
        list.Dock = DockStyle.Fill;
        var title = new Label
        {
            Text = heading,
            Dock = DockStyle.Top,
            Height = Theme.S(34),
            Font = Theme.Font(12.5f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.Surface,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        card.Controls.Add(list);
        card.Controls.Add(title);
        return card;
    }

    protected override void RefreshContent()
    {
        var stats = Service.GetStatistics();
        DateTime today = Service.Today;

        _total.Value = stats.Total.ToString();
        _pending.Value = stats.Pending.ToString();
        _completed.Value = stats.Completed.ToString();
        _overdue.Value = stats.Overdue.ToString();
        _completion.Value = stats.CompletionPercent + "%";
        _completion.Progress = stats.CompletionPercent;

        var dueToday = Service.GetDueToday();
        _date.Text = DateTime.Now.ToString("dddd, d MMMM yyyy");
        _summary.Text = BuildSummary(stats, dueToday.Count);

        _recent.SetContent(Service.GetRecent(8), today, "No tasks yet", "Tasks you create will show up here.");
        _dueToday.SetContent(dueToday, today, "Nothing due today", "Tasks with today's due date will be listed here.");
    }

    private static string BuildSummary(TaskStatistics s, int dueToday)
    {
        if (s.Total == 0) return "You have no tasks yet. Click \"New Task\" to get started.";
        if (s.Pending == 0) return "All tasks are completed. Great work!";
        string text = s.Pending == 1 ? "You have 1 pending task" : $"You have {s.Pending} pending tasks";
        if (dueToday > 0) text += dueToday == 1 ? ", 1 is due today" : $", {dueToday} are due today";
        if (s.Overdue > 0) text += s.Overdue == 1 ? " and 1 is overdue" : $" and {s.Overdue} are overdue";
        return text + ".";
    }
}
