using TodoListApp.Events;
using TodoListApp.Models;
using TodoListApp.Services;

namespace TodoListApp.Controls;

public enum TaskListMode { All, Pending, Completed }

/// <summary>
/// A searchable, filterable, sortable list of tasks. One class serves the "My Tasks",
/// "Pending" and "Completed" screens; <see cref="TaskListMode"/> decides which controls are shown.
/// </summary>
internal sealed class TaskListView : LiveView
{
    private static readonly string[] StatusItems = { "All statuses", "Pending", "Completed", "Overdue" };
    private static readonly string[] PriorityItems = { "All priorities", "High", "Medium", "Low" };
    private static readonly string[] SortItems = { "Newest first", "Oldest first", "Due date (soonest)", "Due date (latest)" };

    private readonly TaskListMode _mode;
    private readonly TextBox _search = new();
    private readonly ComboBox _status = new();
    private readonly ComboBox _priority = new();
    private readonly ComboBox _category = new();
    private readonly ComboBox _sort = new();
    private readonly Label _countLabel = new();
    private readonly RoundedButton _clearCompleted = new();
    private readonly BufferedPanel _listHost = new();
    private readonly EmptyState _emptyState = new();
    private readonly List<TaskRowControl> _rows = new();
    private bool _updatingFilters;

    /// <summary>Raised for Details / Edit / Delete. Complete and Reopen are handled here.</summary>
    public event EventHandler<TaskActionEventArgs>? TaskActionRequested;

    /// <summary>Raised when the user presses "Clear completed" (the owner asks for confirmation).</summary>
    public event EventHandler? ClearCompletedRequested;

    public TaskListView(TaskService service, TaskListMode mode) : base(service)
    {
        _mode = mode;
        BuildLayout();
        PopulateFilters();

        // Live search + filter events. They are subscribed after the controls are filled so that
        // filling them does not trigger needless refreshes.
        _search.TextChanged += Filter_Changed;                  // TextChanged: live search
        _status.SelectedIndexChanged += Filter_Changed;         // SelectedIndexChanged: filters and sort
        _priority.SelectedIndexChanged += Filter_Changed;
        _category.SelectedIndexChanged += Filter_Changed;
        _sort.SelectedIndexChanged += Filter_Changed;
        _clearCompleted.Click += ClearCompleted_Click;
    }

    public void FocusSearch() => _search.Focus();

    // ---------- layout ----------

    private void BuildLayout()
    {
        // Docking order: the Fill control is added first, edge controls after it (last added = outermost).
        _listHost.Dock = DockStyle.Fill;
        _listHost.AutoScroll = true;
        _listHost.BackColor = Theme.Background;
        _emptyState.Dock = DockStyle.Fill;
        _listHost.Controls.Add(_emptyState);

        // count bar
        var countBar = new BufferedPanel { Dock = DockStyle.Top, Height = Theme.S(46), BackColor = Theme.Background, Padding = new Padding(Theme.S(4), Theme.S(10), 0, Theme.S(4)) };
        _countLabel.Dock = DockStyle.Fill;
        _countLabel.TextAlign = ContentAlignment.MiddleLeft;
        _countLabel.Font = Theme.Font(9.5f);
        _countLabel.ForeColor = Theme.TextSecondary;
        _countLabel.BackColor = Theme.Background;
        countBar.Controls.Add(_countLabel);

        _clearCompleted.Text = "Clear completed";
        _clearCompleted.Kind = ButtonKind.Danger;
        _clearCompleted.Dock = DockStyle.Right;
        _clearCompleted.Width = Theme.S(140);
        _clearCompleted.BackColor = Theme.Background;
        _clearCompleted.Visible = _mode == TaskListMode.Completed;
        countBar.Controls.Add(_clearCompleted);

        // toolbar card
        var toolbar = new CardPanel
        {
            Dock = DockStyle.Top,
            Height = Theme.S(66),
            Padding = new Padding(Theme.S(14), Theme.S(10), Theme.S(14), Theme.S(10))
        };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Theme.Surface };
        bool showStatus = _mode == TaskListMode.All;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, showStatus ? Theme.S(130) : 0));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.S(130)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.S(140)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.S(160)));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _search.PlaceholderText = "Search tasks by title...";
        _search.Font = Theme.Font(10.5f);
        _search.BorderStyle = BorderStyle.FixedSingle;
        _search.MaxLength = TaskService.MaxTitleLength;
        _search.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _search.Margin = new Padding(0, 0, Theme.S(8), 0);
        table.Controls.Add(_search, 0, 0);

        foreach (var combo in new[] { _status, _priority, _category, _sort })
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Font = Theme.Font(10f);
            combo.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            combo.Margin = new Padding(Theme.S(4), 0, Theme.S(4), 0);
        }
        _status.Visible = showStatus;
        table.Controls.Add(_status, 1, 0);
        table.Controls.Add(_priority, 2, 0);
        table.Controls.Add(_category, 3, 0);
        table.Controls.Add(_sort, 4, 0);
        toolbar.Controls.Add(table);

        Controls.Add(_listHost);
        Controls.Add(countBar);
        Controls.Add(toolbar);
    }

    private void PopulateFilters()
    {
        _status.Items.AddRange(StatusItems);
        _priority.Items.AddRange(PriorityItems);
        _sort.Items.AddRange(SortItems);
        _category.Items.Add("All categories");
        foreach (var c in Service.GetCategories()) _category.Items.Add(c);
        _status.SelectedIndex = 0;
        _priority.SelectedIndex = 0;
        _category.SelectedIndex = 0;
        _sort.SelectedIndex = 0;
    }

    // ---------- events ----------

    private void Filter_Changed(object? sender, EventArgs e)
    {
        if (_updatingFilters) return;
        MarkDirty();
    }

    private void ClearCompleted_Click(object? sender, EventArgs e) =>
        ClearCompletedRequested?.Invoke(this, EventArgs.Empty);

    private void Row_ActionRequested(object? sender, TaskActionEventArgs e)
    {
        switch (e.Action)
        {
            case TaskAction.Complete:
            case TaskAction.Reopen:
                try { Service.SetCompleted(e.Task.Id, e.Action == TaskAction.Complete); }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show(FindForm(), ex.Message, "To-Do List", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    MarkDirty();   // rebuild the rows so the check circle matches the data again
                }
                break;
            default:
                TaskActionRequested?.Invoke(this, e);
                break;
        }
    }

    // ---------- content ----------

    protected override void RefreshContent()
    {
        UpdateCategoryFilter();
        var query = BuildQuery();
        var tasks = Service.Query(query);
        DateTime today = Service.Today;

        int scrollY = -_listHost.AutoScrollPosition.Y;
        _listHost.SuspendLayout();
        ClearRows();

        // Rows are docked to the top, so the one added LAST appears first: add in reverse order.
        for (int i = tasks.Count - 1; i >= 0; i--)
        {
            var row = new TaskRowControl(tasks[i], today, allowEdit: _mode != TaskListMode.Completed);
            row.ActionRequested += Row_ActionRequested;
            _rows.Add(row);
            _listHost.Controls.Add(row);
        }

        _emptyState.Visible = tasks.Count == 0;
        if (tasks.Count == 0) ShowEmptyState();
        _listHost.ResumeLayout(true);
        if (scrollY > 0) _listHost.AutoScrollPosition = new Point(0, scrollY);

        int inScope = _mode switch
        {
            TaskListMode.Pending => Service.Tasks.Count(t => !t.IsCompleted),
            TaskListMode.Completed => Service.Tasks.Count(t => t.IsCompleted),
            _ => Service.Tasks.Count
        };
        string noun = inScope == 1 ? "task" : "tasks";
        _countLabel.Text = tasks.Count == inScope
            ? $"{inScope} {noun}"
            : $"Showing {tasks.Count} of {inScope} {noun}";
        _clearCompleted.Enabled = inScope > 0;
    }

    private TaskQuery BuildQuery()
    {
        var query = new TaskQuery
        {
            SearchText = _search.Text,
            Sort = (TaskSortOrder)Math.Max(0, _sort.SelectedIndex),
            Priority = _priority.SelectedIndex switch
            {
                1 => TaskPriority.High,
                2 => TaskPriority.Medium,
                3 => TaskPriority.Low,
                _ => null
            },
            Category = _category.SelectedIndex > 0 ? _category.SelectedItem as string : null,
            Status = _mode switch
            {
                TaskListMode.Pending => TaskStatusFilter.Pending,
                TaskListMode.Completed => TaskStatusFilter.Completed,
                _ => (TaskStatusFilter)Math.Max(0, _status.SelectedIndex)
            }
        };
        return query;
    }

    /// <summary>Keeps the category drop-down in sync when a task introduces a new category.</summary>
    private void UpdateCategoryFilter()
    {
        var categories = Service.GetCategories();
        bool same = _category.Items.Count == categories.Count + 1;
        for (int i = 0; same && i < categories.Count; i++)
            same = string.Equals(_category.Items[i + 1] as string, categories[i], StringComparison.Ordinal);
        if (same) return;

        string? selected = _category.SelectedIndex > 0 ? _category.SelectedItem as string : null;
        _updatingFilters = true; // do not treat our own changes as user input
        try
        {
            _category.Items.Clear();
            _category.Items.Add("All categories");
            foreach (var c in categories) _category.Items.Add(c);
            int index = selected == null ? 0 : _category.Items.IndexOf(selected);
            _category.SelectedIndex = index < 0 ? 0 : index;
        }
        finally { _updatingFilters = false; }
    }

    private void ShowEmptyState()
    {
        bool filtering = _search.Text.Trim().Length > 0 || _priority.SelectedIndex > 0 ||
                         _category.SelectedIndex > 0 || (_mode == TaskListMode.All && _status.SelectedIndex > 0);
        bool anyInScope = _mode switch
        {
            TaskListMode.Pending => Service.Tasks.Any(t => !t.IsCompleted),
            TaskListMode.Completed => Service.Tasks.Any(t => t.IsCompleted),
            _ => Service.Tasks.Count > 0
        };

        if (anyInScope && filtering)
            _emptyState.SetText("No matching tasks", "Nothing matches your search or filters. Try different keywords or reset the filters.");
        else if (_mode == TaskListMode.Pending)
            _emptyState.SetText("You're all caught up", "There are no pending tasks right now. Use \"New Task\" to add one.");
        else if (_mode == TaskListMode.Completed)
            _emptyState.SetText("No completed tasks yet", "Tasks you complete will appear here.");
        else
            _emptyState.SetText("No tasks yet", "Click \"New Task\" to add your first task and start getting organised.");
    }

    private void ClearRows()
    {
        foreach (var row in _rows)
        {
            row.ActionRequested -= Row_ActionRequested; // unsubscribe before the row is thrown away
            _listHost.Controls.Remove(row);
            // Dispose after the current event finishes: this row's own Click handler may still be on the stack.
            if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(row.Dispose));
            else row.Dispose();
        }
        _rows.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _search.TextChanged -= Filter_Changed;
            _status.SelectedIndexChanged -= Filter_Changed;
            _priority.SelectedIndexChanged -= Filter_Changed;
            _category.SelectedIndexChanged -= Filter_Changed;
            _sort.SelectedIndexChanged -= Filter_Changed;
            _clearCompleted.Click -= ClearCompleted_Click;
            foreach (var row in _rows) row.ActionRequested -= Row_ActionRequested; // the rows themselves are disposed with their parent
            _rows.Clear();
        }
        base.Dispose(disposing);
    }
}
