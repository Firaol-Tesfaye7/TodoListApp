using TodoListApp.Events;
using TodoListApp.Models;

namespace TodoListApp.Controls;

/// <summary>
/// One task shown as a card: check circle, title, details, badges and action buttons.
/// The row does not change data itself. It raises <see cref="ActionRequested"/> and the owner decides what to do.
/// </summary>
internal sealed class TaskRowControl : Panel
{
    private readonly TaskItem _task;
    private readonly RoundCheckBox _check;

    /// <summary>Raised for every button click and for the check circle being toggled.</summary>
    public event EventHandler<TaskActionEventArgs>? ActionRequested;

    public TaskRowControl(TaskItem task, DateTime today, bool allowEdit)
    {
        _task = task;
        Dock = DockStyle.Top;
        Height = Theme.S(84);
        Padding = new Padding(0, 0, 0, Theme.S(8)); // the gap between cards
        BackColor = Theme.Background;

        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = 10,
            Padding = new Padding(Theme.S(12), Theme.S(6), Theme.S(12), Theme.S(6))
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.S(42)));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Column 0: check circle. Checked is set BEFORE subscribing so building the row never raises the event.
        _check = new RoundCheckBox { Size = new Size(Theme.S(28), Theme.S(28)), Anchor = AnchorStyles.None, Margin = Padding.Empty, BackColor = Theme.Surface };
        _check.Checked = task.IsCompleted;
        _check.CheckedChanged += Check_CheckedChanged;
        layout.Controls.Add(_check, 0, 0);

        // Column 1: title + details
        var text = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Surface, Margin = Padding.Empty };
        text.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        text.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var title = new Label
        {
            Dock = DockStyle.Fill,
            Text = task.Title,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.BottomLeft,
            Font = task.IsCompleted ? Theme.Font(10.5f, FontStyle.Strikeout) : Theme.Font(10.5f, FontStyle.Bold),
            ForeColor = task.IsCompleted ? Theme.TextSecondary : Theme.TextPrimary,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };

        bool overdue = task.IsOverdue(today);
        var meta = new Label
        {
            Dock = DockStyle.Fill,
            Text = BuildMeta(task),
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.TopLeft,
            Font = Theme.Font(9f),
            ForeColor = overdue ? Theme.Danger : Theme.TextSecondary,
            BackColor = Theme.Surface,
            Margin = Padding.Empty
        };
        text.Controls.Add(title, 0, 0);
        text.Controls.Add(meta, 0, 1);
        layout.Controls.Add(text, 1, 0);

        // Column 2: badges
        var badges = NewFlow();
        badges.Margin = new Padding(Theme.S(8), 0, Theme.S(8), 0);
        badges.Controls.Add(new BadgeLabel(task.Priority.ToString(), Theme.PriorityColor(task.Priority), Theme.PriorityBack(task.Priority)));
        if (task.IsCompleted) badges.Controls.Add(new BadgeLabel("Done", Theme.Success, Theme.SuccessLight));
        else if (overdue) badges.Controls.Add(new BadgeLabel("Overdue", Theme.Danger, Theme.DangerLight));
        else if (task.IsDueToday(today)) badges.Controls.Add(new BadgeLabel("Due today", Theme.Primary, Theme.PrimaryLight));
        layout.Controls.Add(badges, 2, 0);

        // Column 3: buttons
        var buttons = NewFlow();
        if (task.IsCompleted) buttons.Controls.Add(NewButton("Reopen", ButtonKind.Secondary, 76, TaskAction.Reopen));
        else buttons.Controls.Add(NewButton("Complete", ButtonKind.Primary, 88, TaskAction.Complete));
        buttons.Controls.Add(NewButton("Details", ButtonKind.Secondary, 68, TaskAction.Details));
        if (allowEdit) buttons.Controls.Add(NewButton("Edit", ButtonKind.Secondary, 54, TaskAction.Edit));
        buttons.Controls.Add(NewButton("Delete", ButtonKind.Danger, 64, TaskAction.Delete));
        layout.Controls.Add(buttons, 3, 0);

        card.Controls.Add(layout);
        Controls.Add(card);
    }

    private static string BuildMeta(TaskItem task)
    {
        const string sep = "  \u00B7  ";
        string meta = task.Category;
        meta += task.DueDate.HasValue ? sep + "Due " + Theme.FormatDate(task.DueDate.Value) : sep + "No due date";
        meta += task.IsCompleted && task.CompletedAt.HasValue
            ? sep + "Completed " + task.CompletedAt.Value.ToString("d MMM yyyy")
            : sep + "Created " + task.CreatedAt.ToString("d MMM yyyy");
        return meta;
    }

    private static FlowLayoutPanel NewFlow() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = false,
        FlowDirection = FlowDirection.LeftToRight,
        Anchor = AnchorStyles.Left,   // vertically centred in its cell
        Margin = Padding.Empty,
        BackColor = Theme.Surface
    };

    private RoundedButton NewButton(string text, ButtonKind kind, int width, TaskAction action)
    {
        var button = new RoundedButton
        {
            Text = text,
            Kind = kind,
            Size = new Size(Theme.S(width), Theme.S(32)),
            Margin = new Padding(Theme.S(4), 0, 0, 0),
            Font = Theme.Font(9f),
            BackColor = Theme.Surface
        };
        button.Click += (_, _) => Raise(action);   // Button Click event
        return button;
    }

    // CheckedChanged event: toggling the circle completes or reopens the task.
    private void Check_CheckedChanged(object? sender, EventArgs e) =>
        Raise(_check.Checked ? TaskAction.Complete : TaskAction.Reopen);

    private void Raise(TaskAction action) => ActionRequested?.Invoke(this, new TaskActionEventArgs(_task, action));

    protected override void Dispose(bool disposing)
    {
        if (disposing) _check.CheckedChanged -= Check_CheckedChanged;
        base.Dispose(disposing);
    }
}
