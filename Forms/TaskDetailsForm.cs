using TodoListApp.Controls;
using TodoListApp.Models;

namespace TodoListApp.Forms;

/// <summary>Read-only view of every field of a task.</summary>
internal sealed class TaskDetailsForm : Form
{
    public TaskDetailsForm(TaskItem task, DateTime today)
    {
        Text = "Task details";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Surface;
        Font = Theme.Font(9.5f);
        ClientSize = new Size(Theme.S(500), Theme.S(540));

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = Theme.Surface,
            Padding = new Padding(Theme.S(24), Theme.S(4), Theme.S(24), Theme.S(8))
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.S(110)));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddRow(string name, string value, int height, Color? valueColor = null, bool bold = false)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.S(height)));
            int row = table.RowStyles.Count - 1;
            table.Controls.Add(new Label
            {
                Text = name, Dock = DockStyle.Fill, ForeColor = Theme.TextSecondary, BackColor = Theme.Surface,
                TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty, UseMnemonic = false
            }, 0, row);
            table.Controls.Add(new Label
            {
                Text = value, Dock = DockStyle.Fill, ForeColor = valueColor ?? Theme.TextPrimary, BackColor = Theme.Surface,
                TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty, UseMnemonic = false,
                Font = bold ? Theme.Font(10.5f, FontStyle.Bold) : Theme.Font(10f)
            }, 1, row);
        }

        string status = task.IsCompleted
            ? "Completed" + (task.CompletedAt.HasValue ? " on " + task.CompletedAt.Value.ToString("d MMM yyyy, HH:mm") : "")
            : task.IsOverdue(today) ? "Pending (overdue)" : "Pending";
        Color statusColor = task.IsCompleted ? Theme.Success : task.IsOverdue(today) ? Theme.Danger : Theme.TextPrimary;

        AddRow("Task ID", "#" + task.Id, 32);
        AddRow("Title", task.Title, 58, bold: true);
        AddRow("Status", status, 32, statusColor);
        AddRow("Priority", task.Priority.ToString(), 32, Theme.PriorityColor(task.Priority));
        AddRow("Category", task.Category, 32);
        AddRow("Created", task.CreatedAt.ToString("ddd, d MMM yyyy, HH:mm"), 32);
        AddRow("Due date", task.DueDate.HasValue ? Theme.FormatDate(task.DueDate.Value) : "No due date", 32);

        // description fills the remaining height
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        int last = table.RowStyles.Count - 1;
        table.Controls.Add(new Label
        {
            Text = "Description", Dock = DockStyle.Fill, ForeColor = Theme.TextSecondary, BackColor = Theme.Surface,
            TextAlign = ContentAlignment.TopLeft, Margin = new Padding(0, Theme.S(8), 0, 0), UseMnemonic = false
        }, 0, last);
        table.Controls.Add(new TextBox
        {
            Text = string.IsNullOrWhiteSpace(task.Description) ? "No description." : task.Description,
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            BackColor = Theme.Background, ForeColor = task.Description.Length == 0 ? Theme.TextSecondary : Theme.TextPrimary,
            BorderStyle = BorderStyle.None, Font = Theme.Font(10f), Margin = new Padding(0, Theme.S(8), 0, 0), TabStop = false
        }, 1, last);

        table.RowCount = table.RowStyles.Count;

        var heading = new Label
        {
            Text = "Task details", Dock = DockStyle.Top, Height = Theme.S(56), Font = Theme.Font(16f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary, BackColor = Theme.Surface, TextAlign = ContentAlignment.BottomLeft,
            Padding = new Padding(Theme.S(24), 0, 0, Theme.S(4)), UseMnemonic = false
        };

        var close = new RoundedButton
        {
            Text = "Close", Kind = ButtonKind.Primary, Size = new Size(Theme.S(96), Theme.S(38)),
            DialogResult = DialogResult.Cancel, BackColor = Theme.Surface
        };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.S(62), BackColor = Theme.Surface, Padding = new Padding(0, 0, Theme.S(24), Theme.S(8)) };
        close.Dock = DockStyle.Right;
        footer.Controls.Add(close);

        Controls.Add(table);
        Controls.Add(footer);
        Controls.Add(heading);
        AcceptButton = close;
        CancelButton = close;
    }
}
