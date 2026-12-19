using TodoListApp.Controls;
using TodoListApp.Events;
using TodoListApp.Models;
using TodoListApp.Services;

namespace TodoListApp.Forms;

/// <summary>
/// Main window: sidebar navigation, page header and the four screens.
/// It wires the user-interface events (clicks, timer, load, closing) to the TaskService,
/// and listens to the service's TaskChanged / StorageError events to show notifications.
/// </summary>
internal sealed class MainForm : Form
{
    private enum Page { Dashboard, MyTasks, Pending, Completed }

    private readonly TaskService _service;
    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };

    private readonly DashboardView _dashboard;
    private readonly TaskListView _myTasks;
    private readonly TaskListView _pending;
    private readonly TaskListView _completed;

    private readonly Dictionary<Page, RoundedButton> _navButtons = new();
    private readonly Dictionary<Page, (string Title, Control View)> _pages = new();
    private readonly Label _pageTitle = new();
    private readonly RoundedButton _newTask = new();
    private readonly Label _clockTime = new();
    private readonly Label _clockDate = new();
    private readonly ToastControl _toast = new();
    private readonly Panel _main = new();

    private DateTime _lastDay = DateTime.Today;
    private bool _storageErrorShown;

    public MainForm(TaskService service)
    {
        _service = service;
        _dashboard = new DashboardView(service);
        _myTasks = new TaskListView(service, TaskListMode.All);
        _pending = new TaskListView(service, TaskListMode.Pending);
        _completed = new TaskListView(service, TaskListMode.Completed);

        BuildUi();
        TrySetIcon();

        // ----- event subscriptions (all removed again in OnFormClosed) -----
        Load += MainForm_Load;                              // Form Load: read the saved tasks
        FormClosing += MainForm_FormClosing;                // Form Closing: make sure data is saved
        _clockTimer.Tick += ClockTimer_Tick;                // Timer: clock and day rollover
        _newTask.Click += NewTask_Click;                    // Button Click: add task
        foreach (var (page, button) in _navButtons)
        {
            button.Tag = page;
            button.Click += NavButton_Click;                // Button Click: navigation
        }
        foreach (var list in AllLists)
        {
            list.TaskActionRequested += TaskList_TaskActionRequested;
        }
        _completed.ClearCompletedRequested += Completed_ClearCompletedRequested;
        _service.TaskChanged += Service_TaskChanged;        // custom event: task data changed
        _service.StorageError += Service_StorageError;      // custom event: saving failed
    }

    private IEnumerable<TaskListView> AllLists => new[] { _myTasks, _pending, _completed };

    // ---------- UI construction ----------

    private void BuildUi()
    {
        Text = "To-Do List";
        AutoScaleMode = AutoScaleMode.None;   // all sizes go through Theme.S(), which handles DPI
        // Keep the window inside the screen's work area (important on small, high-DPI screens).
        var work = Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize = new Size(Math.Min(Theme.S(1000), work.Width - Theme.S(20)), Math.Min(Theme.S(640), work.Height - Theme.S(60)));
        ClientSize = new Size(Math.Min(Theme.S(1240), work.Width - Theme.S(40)), Math.Min(Theme.S(760), work.Height - Theme.S(90)));
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        Font = Theme.Font(9.5f);
        KeyPreview = false;

        // ----- page area (Fill) -----
        _main.Dock = DockStyle.Fill;
        _main.BackColor = Theme.Background;
        _main.Padding = new Padding(Theme.S(28), Theme.S(20), Theme.S(28), Theme.S(20));

        var viewHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        _pages[Page.Dashboard] = ("Dashboard", _dashboard);
        _pages[Page.MyTasks] = ("My Tasks", _myTasks);
        _pages[Page.Pending] = ("Pending Tasks", _pending);
        _pages[Page.Completed] = ("Completed Tasks", _completed);
        foreach (var (_, view) in _pages.Values)
        {
            view.Visible = false;
            viewHost.Controls.Add(view);
        }

        var header = new Panel { Dock = DockStyle.Top, Height = Theme.S(64), BackColor = Theme.Background };
        _pageTitle.Dock = DockStyle.Fill;
        _pageTitle.Font = Theme.Font(20f, FontStyle.Bold);
        _pageTitle.ForeColor = Theme.TextPrimary;
        _pageTitle.BackColor = Theme.Background;
        _pageTitle.TextAlign = ContentAlignment.MiddleLeft;
        _pageTitle.UseMnemonic = false;
        _newTask.Text = "+  New Task";
        _newTask.Kind = ButtonKind.Primary;
        _newTask.Font = Theme.Font(10f, FontStyle.Bold);
        _newTask.Dock = DockStyle.Right;
        _newTask.Width = Theme.S(150);
        _newTask.BackColor = Theme.Background;
        header.Controls.Add(_pageTitle);
        header.Controls.Add(_newTask);

        _main.Controls.Add(viewHost);
        _main.Controls.Add(header);
        _main.Controls.Add(_toast);

        // ----- sidebar (Left) -----
        var sidebar = new Panel { Dock = DockStyle.Left, Width = Theme.S(240), BackColor = Theme.Sidebar, Padding = new Padding(Theme.S(16), 0, Theme.S(16), 0) };

        var brand = new Panel { Dock = DockStyle.Top, Height = Theme.S(96), BackColor = Theme.Sidebar };
        var brandSub = new Label
        {
            Text = "Plan. Focus. Finish.", Dock = DockStyle.Top, Height = Theme.S(24), ForeColor = Color.FromArgb(191, 219, 254),
            Font = Theme.Font(9.5f), BackColor = Theme.Sidebar, TextAlign = ContentAlignment.TopLeft, UseMnemonic = false
        };
        var brandTitle = new Label
        {
            Text = "To-Do List", Dock = DockStyle.Top, Height = Theme.S(48), ForeColor = Color.White,
            Font = Theme.Font(19f, FontStyle.Bold), BackColor = Theme.Sidebar, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false
        };
        brand.Controls.Add(brandSub);
        brand.Controls.Add(brandTitle);

        var clock = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(92), BackColor = Theme.Sidebar };
        _clockDate.Dock = DockStyle.Top;
        _clockDate.Height = Theme.S(26);
        _clockDate.Font = Theme.Font(9.5f);
        _clockDate.ForeColor = Color.FromArgb(191, 219, 254);
        _clockDate.BackColor = Theme.Sidebar;
        _clockDate.UseMnemonic = false;
        _clockTime.Dock = DockStyle.Top;
        _clockTime.Height = Theme.S(40);
        _clockTime.Font = Theme.Font(20f, FontStyle.Bold);
        _clockTime.ForeColor = Color.White;
        _clockTime.BackColor = Theme.Sidebar;
        _clockTime.TextAlign = ContentAlignment.BottomLeft;
        _clockTime.UseMnemonic = false;
        clock.Controls.Add(_clockDate);
        clock.Controls.Add(_clockTime);

        // Top-docked items: the last one added is shown first, so build the list in visual order and add reversed.
        var topItems = new List<Control> { brand };
        foreach (var (page, text) in new[] { (Page.Dashboard, "Dashboard"), (Page.MyTasks, "My Tasks"), (Page.Pending, "Pending"), (Page.Completed, "Completed") })
        {
            var button = new RoundedButton
            {
                Text = text, Kind = ButtonKind.Nav, LeftAligned = true, Dock = DockStyle.Top,
                Height = Theme.S(46), Font = Theme.Font(10.5f), BackColor = Theme.Sidebar, CornerRadius = 10
            };
            _navButtons[page] = button;
            topItems.Add(button);
            topItems.Add(new Panel { Dock = DockStyle.Top, Height = Theme.S(6), BackColor = Theme.Sidebar });
        }
        sidebar.Controls.Add(clock);
        for (int i = topItems.Count - 1; i >= 0; i--) sidebar.Controls.Add(topItems[i]);

        Controls.Add(_main);
        Controls.Add(sidebar);

        _main.Resize += (_, _) => _toast.PositionInParent();
    }

    private void TrySetIcon()
    {
        try
        {
            string iconFile = Path.Combine(AppContext.BaseDirectory, "Resources", "app.ico");
            if (File.Exists(iconFile)) Icon = new Icon(iconFile);
            else if (Environment.ProcessPath is { } path) Icon = Icon.ExtractAssociatedIcon(path);
        }
        catch { /* the default icon is fine */ }
    }

    // ---------- Form events ----------

    private void MainForm_Load(object? sender, EventArgs e)
    {
        string? warning = _service.Load();   // raises TaskChanged(Loaded) -> screens refresh themselves
        if (warning != null)
            MessageBox.Show(this, warning, "Task file", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        Navigate(Page.Dashboard);
        UpdateClock();
        _clockTimer.Start();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _clockTimer.Stop();
        // Every change is already saved. This is a final safety save, and it never closes silently on failure.
        while (!_service.Save(out string? error))
        {
            if (e.CloseReason == CloseReason.WindowsShutDown) return;
            var answer = MessageBox.Show(this,
                $"{error}\n\nYes: try again\nNo: close without saving the latest changes\nCancel: keep the application open",
                "Could not save tasks", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (answer == DialogResult.Yes) continue;
            if (answer == DialogResult.No) return;
            e.Cancel = true;
            _clockTimer.Start();
            return;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // Unsubscribe everything so nothing keeps the form alive.
        Load -= MainForm_Load;
        FormClosing -= MainForm_FormClosing;
        _clockTimer.Tick -= ClockTimer_Tick;
        _clockTimer.Dispose();
        _newTask.Click -= NewTask_Click;
        foreach (var button in _navButtons.Values) button.Click -= NavButton_Click;
        foreach (var list in AllLists) list.TaskActionRequested -= TaskList_TaskActionRequested;
        _completed.ClearCompletedRequested -= Completed_ClearCompletedRequested;
        _service.TaskChanged -= Service_TaskChanged;
        _service.StorageError -= Service_StorageError;
        base.OnFormClosed(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.N)) { AddTask(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------- timer ----------

    private void ClockTimer_Tick(object? sender, EventArgs e)
    {
        UpdateClock();
        if (DateTime.Today != _lastDay)
        {
            _lastDay = DateTime.Today;
            _service.NotifyDayChanged();   // overdue / due-today may have changed
        }
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        string time = now.ToString("HH:mm:ss");
        string date = now.ToString("ddd, d MMM yyyy");
        if (_clockTime.Text != time) _clockTime.Text = time;
        if (_clockDate.Text != date) _clockDate.Text = date;
    }

    // ---------- navigation ----------

    private void NavButton_Click(object? sender, EventArgs e)
    {
        if (sender is RoundedButton { Tag: Page page }) Navigate(page);
    }

    private void Navigate(Page target)
    {
        _pages[target].View.Visible = true;
        foreach (var (page, entry) in _pages)
        {
            if (page != target) entry.View.Visible = false;
            _navButtons[page].Selected = page == target;
        }
        _pageTitle.Text = _pages[target].Title;
    }

    // ---------- task actions ----------

    private void NewTask_Click(object? sender, EventArgs e) => AddTask();

    private void AddTask()
    {
        using var dialog = new TaskDialogForm(_service.GetCategories(), _service.Today);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _service.Add(dialog.TaskTitle, dialog.TaskDescription, dialog.SelectedPriority, dialog.TaskCategory, dialog.TaskDueDate);
        }
        catch (ArgumentException ex) { ShowError(ex.Message); }
    }

    private void EditTask(TaskItem task)
    {
        using var dialog = new TaskDialogForm(_service.GetCategories(), _service.Today, task);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _service.Update(task.Id, dialog.TaskTitle, dialog.TaskDescription, dialog.SelectedPriority, dialog.TaskCategory, dialog.TaskDueDate);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ShowError(ex.Message); }
    }

    private void DeleteTask(TaskItem task)
    {
        var answer = MessageBox.Show(this,
            $"Permanently delete \"{task.Title}\"?\n\nThis cannot be undone.",
            "Delete task", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;
        try { _service.Delete(task.Id); }
        catch (InvalidOperationException ex) { ShowError(ex.Message); }
    }

    private void TaskList_TaskActionRequested(object? sender, TaskActionEventArgs e)
    {
        switch (e.Action)
        {
            case TaskAction.Edit: EditTask(e.Task); break;
            case TaskAction.Delete: DeleteTask(e.Task); break;
            case TaskAction.Details:
                using (var details = new TaskDetailsForm(e.Task, _service.Today)) details.ShowDialog(this);
                break;
        }
    }

    private void Completed_ClearCompletedRequested(object? sender, EventArgs e)
    {
        int count = _service.Tasks.Count(t => t.IsCompleted);
        if (count == 0)
        {
            _toast.ShowMessage("There are no completed tasks to clear.", ToastKind.Info);
            return;
        }
        var answer = MessageBox.Show(this,
            $"Permanently delete {count} completed {(count == 1 ? "task" : "tasks")}?\n\nThis cannot be undone.",
            "Clear completed tasks", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer == DialogResult.Yes) _service.ClearCompleted();
    }

    // ---------- reacting to service events ----------

    private void Service_TaskChanged(object? sender, TaskChangedEventArgs e)
    {
        // Keep the counters in the sidebar current.
        var stats = _service.GetStatistics();
        _navButtons[Page.MyTasks].Text = $"My Tasks  ({stats.Total})";
        _navButtons[Page.Pending].Text = $"Pending  ({stats.Pending})";
        _navButtons[Page.Completed].Text = $"Completed  ({stats.Completed})";

        string? message = e.ChangeType switch
        {
            TaskChangeType.Added => $"Task added: {Shorten(e.Task?.Title)}",
            TaskChangeType.Edited => $"Task updated: {Shorten(e.Task?.Title)}",
            TaskChangeType.Deleted => "Task deleted.",
            TaskChangeType.Completed => $"Task completed: {Shorten(e.Task?.Title)}",
            TaskChangeType.Reopened => $"Task reopened: {Shorten(e.Task?.Title)}",
            TaskChangeType.CompletedCleared => $"{e.AffectedCount} completed {(e.AffectedCount == 1 ? "task" : "tasks")} cleared.",
            _ => null   // Loaded and DayChanged are silent
        };
        if (message != null) _toast.ShowMessage(message, ToastKind.Success);
    }

    private void Service_StorageError(object? sender, StorageErrorEventArgs e)
    {
        _toast.ShowMessage("Could not save your tasks. Changes are kept in memory.", ToastKind.Error);
        if (_storageErrorShown) return;   // the dialog is shown once; later failures only show the toast
        _storageErrorShown = true;
        MessageBox.Show(this, e.Message + "\n\nYour changes are still in memory. The application will try to save again after the next change and when you close it.",
            "Could not save tasks", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static string Shorten(string? text)
    {
        text ??= string.Empty;
        return text.Length <= 40 ? text : text[..37] + "...";
    }

    private void ShowError(string message) =>
        MessageBox.Show(this, message, "To-Do List", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
