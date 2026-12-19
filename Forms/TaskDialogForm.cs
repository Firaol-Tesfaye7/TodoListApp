using TodoListApp.Controls;
using TodoListApp.Models;
using TodoListApp.Services;

namespace TodoListApp.Forms;

/// <summary>Dialog used both for adding a new task and for editing an existing one.</summary>
internal sealed class TaskDialogForm : Form
{
    private readonly DateTime _today;
    private readonly TaskItem? _original;

    private readonly TextBox _title = new();
    private readonly Label _titleError = new();
    private readonly TextBox _description = new();
    private readonly ComboBox _priority = new();
    private readonly ComboBox _category = new();
    private readonly CheckBox _hasDueDate = new();
    private readonly DateTimePicker _dueDate = new();
    private readonly Label _dueHint = new();
    private readonly RoundedButton _save = new();
    private readonly RoundedButton _cancel = new();

    /// <param name="existing">The task to edit, or null to create a new one.</param>
    public TaskDialogForm(IReadOnlyList<string> categories, DateTime today, TaskItem? existing = null)
    {
        _today = today.Date;
        _original = existing;
        BuildUi(categories);
        LoadValues();

        // Subscribe after the initial values are in place.
        _title.TextChanged += Title_TextChanged;
        _hasDueDate.CheckedChanged += HasDueDate_CheckedChanged;
        _dueDate.ValueChanged += DueDate_ValueChanged;     // date selection event
        _save.Click += Save_Click;
        UpdateDueHint();
    }

    // ----- results (valid when DialogResult == OK) -----
    public string TaskTitle { get; private set; } = string.Empty;
    public string TaskDescription { get; private set; } = string.Empty;
    public TaskPriority SelectedPriority { get; private set; } = TaskPriority.Medium;
    public string TaskCategory { get; private set; } = "General";
    public DateTime? TaskDueDate { get; private set; }

    private void BuildUi(IReadOnlyList<string> categories)
    {
        bool editing = _original != null;
        Text = editing ? "Edit task" : "New task";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Surface;
        Font = Theme.Font(9.5f);
        ClientSize = new Size(Theme.S(500), Theme.S(520));

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(Theme.S(24), Theme.S(18), Theme.S(24), Theme.S(18)),
            BackColor = Theme.Surface
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void Row(Control control, int height)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(height)));
            control.Margin = Padding.Empty;
            table.Controls.Add(control, 0, table.RowStyles.Count - 1);
        }

        Row(MakeLabel(editing ? "Edit task" : "New task", 16f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.MiddleLeft), 44);

        Row(MakeLabel("Title *", 9.5f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.BottomLeft), 24);
        _title.Dock = DockStyle.Fill;
        _title.Font = Theme.Font(10.5f);
        _title.MaxLength = TaskService.MaxTitleLength;
        _title.PlaceholderText = "What needs to be done?";
        Row(_title, 34);

        _titleError.Dock = DockStyle.Fill;
        _titleError.ForeColor = Theme.Danger;
        _titleError.Font = Theme.Font(9f);
        _titleError.TextAlign = ContentAlignment.MiddleLeft;
        _titleError.UseMnemonic = false;
        Row(_titleError, 24);

        Row(MakeLabel("Description", 9.5f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.BottomLeft), 24);
        _description.Dock = DockStyle.Fill;
        _description.Multiline = true;
        _description.AcceptsReturn = true;
        _description.ScrollBars = ScrollBars.Vertical;
        _description.MaxLength = TaskService.MaxDescriptionLength;
        _description.Font = Theme.Font(10f);
        Row(_description, 96);

        // priority and category side by side
        var pair = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Surface };
        pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        pair.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(28)));
        pair.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var priorityLabel = MakeLabel("Priority", 9.5f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.BottomLeft);
        var categoryLabel = MakeLabel("Category", 9.5f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.BottomLeft);
        categoryLabel.Margin = new Padding(Theme.S(12), 0, 0, 0);
        pair.Controls.Add(priorityLabel, 0, 0);
        pair.Controls.Add(categoryLabel, 1, 0);

        _priority.DropDownStyle = ComboBoxStyle.DropDownList;
        _priority.Font = Theme.Font(10f);
        _priority.Dock = DockStyle.Top;
        _priority.Margin = new Padding(0, Theme.S(2), Theme.S(12), 0);
        foreach (var p in Enum.GetValues<TaskPriority>()) _priority.Items.Add(p);

        _category.DropDownStyle = ComboBoxStyle.DropDown;   // pick a category or type a new one
        _category.Font = Theme.Font(10f);
        _category.MaxLength = 30;
        _category.Dock = DockStyle.Top;
        _category.Margin = new Padding(Theme.S(12), Theme.S(2), 0, 0);
        foreach (var c in categories) _category.Items.Add(c);

        pair.Controls.Add(_priority, 0, 1);
        pair.Controls.Add(_category, 1, 1);
        Row(pair, 66);

        Row(new Panel { BackColor = Theme.Surface }, 8);

        Row(MakeLabel("Due date (optional)", 9.5f, FontStyle.Bold, Theme.TextPrimary, ContentAlignment.BottomLeft), 26);

        var dueRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Theme.Surface };
        _hasDueDate.Text = "Set a due date";
        _hasDueDate.AutoSize = true;
        _hasDueDate.Font = Theme.Font(10f);
        _hasDueDate.Margin = new Padding(0, Theme.S(8), Theme.S(12), 0);
        _dueDate.Format = DateTimePickerFormat.Custom;
        _dueDate.CustomFormat = "ddd, d MMM yyyy";
        _dueDate.MinDate = TaskService.MinDueDate;
        _dueDate.MaxDate = TaskService.MaxDueDate;
        _dueDate.Width = Theme.S(170);
        _dueDate.Font = Theme.Font(10f);
        _dueDate.Margin = new Padding(0, Theme.S(5), Theme.S(12), 0);
        _dueHint.AutoSize = true;
        _dueHint.Font = Theme.Font(9f);
        _dueHint.Margin = new Padding(0, Theme.S(9), 0, 0);
        dueRow.Controls.Add(_hasDueDate);
        dueRow.Controls.Add(_dueDate);
        dueRow.Controls.Add(_dueHint);
        Row(dueRow, 40);

        // filler, then buttons
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(new Panel { BackColor = Theme.Surface, Margin = Padding.Empty }, 0, table.RowStyles.Count - 1);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Surface
        };
        _save.Text = editing ? "Save changes" : "Add task";
        _save.Kind = ButtonKind.Primary;
        _save.Size = new Size(Theme.S(120), Theme.S(38));
        _save.BackColor = Theme.Surface;
        _cancel.Text = "Cancel";
        _cancel.Kind = ButtonKind.Secondary;
        _cancel.Size = new Size(Theme.S(96), Theme.S(38));
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.BackColor = Theme.Surface;
        _save.Margin = new Padding(Theme.S(8), 0, 0, 0);
        buttons.Controls.Add(_save);
        buttons.Controls.Add(_cancel);
        Row(buttons, 46);

        table.RowCount = table.RowStyles.Count;
        Controls.Add(table);
        AcceptButton = _save;
        CancelButton = _cancel;
    }

    private static Label MakeLabel(string text, float size, FontStyle style, Color color, ContentAlignment align) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        Font = Theme.Font(size, style),
        ForeColor = color,
        BackColor = Theme.Surface,
        TextAlign = align,
        UseMnemonic = false
    };

    /// <summary>When editing, fills the controls with the task's current values.</summary>
    private void LoadValues()
    {
        if (_original == null)
        {
            _priority.SelectedItem = TaskPriority.Medium;
            _category.Text = TaskService.DefaultCategories[0];
            _dueDate.Value = Clamp(_today);
            _dueDate.Enabled = false;
            return;
        }

        _title.Text = _original.Title;
        _description.Text = _original.Description;
        _priority.SelectedItem = _original.Priority;
        _category.Text = _original.Category;
        _hasDueDate.Checked = _original.DueDate.HasValue;
        _dueDate.Value = Clamp(_original.DueDate ?? _today);
        _dueDate.Enabled = _original.DueDate.HasValue;
    }

    private static DateTime Clamp(DateTime date) =>
        date < TaskService.MinDueDate ? TaskService.MinDueDate :
        date > TaskService.MaxDueDate ? TaskService.MaxDueDate : date;

    // ----- events -----

    private void Title_TextChanged(object? sender, EventArgs e)
    {
        if (_titleError.Text.Length > 0) _titleError.Text = string.Empty;   // live validation: clear the message while typing
    }

    private void HasDueDate_CheckedChanged(object? sender, EventArgs e)
    {
        _dueDate.Enabled = _hasDueDate.Checked;
        UpdateDueHint();
    }

    private void DueDate_ValueChanged(object? sender, EventArgs e) => UpdateDueHint();

    /// <summary>Shows how far away the selected due date is.</summary>
    private void UpdateDueHint()
    {
        if (!_hasDueDate.Checked)
        {
            _dueHint.Text = "No due date";
            _dueHint.ForeColor = Theme.TextSecondary;
            return;
        }

        int days = (int)(_dueDate.Value.Date - _today).TotalDays;
        _dueHint.Text = days switch
        {
            0 => "Due today",
            1 => "Due tomorrow",
            > 1 => $"Due in {days} days",
            -1 => "1 day overdue",
            _ => $"{-days} days overdue"
        };
        _dueHint.ForeColor = days < 0 ? Theme.Danger : days == 0 ? Theme.Primary : Theme.TextSecondary;
    }

    private void Save_Click(object? sender, EventArgs e)
    {
        string title = _title.Text.Trim();
        DateTime? due = _hasDueDate.Checked ? _dueDate.Value.Date : null;

        string? error = TaskService.Validate(title, _description.Text, due);
        if (error != null)
        {
            _titleError.Text = error;
            _title.Focus();
            _title.SelectAll();
            return;
        }

        if (_priority.SelectedItem is not TaskPriority priority)
        {
            MessageBox.Show(this, "Please choose a priority.", "Task", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _priority.Focus();
            return;
        }

        // A past due date is allowed, but only after the user confirms it (unless it was already like that).
        bool dueChanged = _original?.DueDate?.Date != due;
        if (due.HasValue && due.Value < _today && dueChanged)
        {
            var answer = MessageBox.Show(this,
                "The due date is in the past, so this task will be shown as overdue.\n\nSave it anyway?",
                "Due date in the past", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) { _dueDate.Focus(); return; }
        }

        TaskTitle = title;
        TaskDescription = _description.Text.Trim();
        SelectedPriority = priority;
        TaskCategory = string.IsNullOrWhiteSpace(_category.Text) ? "General" : _category.Text.Trim();
        TaskDueDate = due;
        DialogResult = DialogResult.OK;   // closes the dialog
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _title.TextChanged -= Title_TextChanged;
        _hasDueDate.CheckedChanged -= HasDueDate_CheckedChanged;
        _dueDate.ValueChanged -= DueDate_ValueChanged;
        _save.Click -= Save_Click;
        base.OnFormClosed(e);
    }
}
