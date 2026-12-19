using System.Text.Json.Serialization;

namespace TodoListApp.Models;

/// <summary>Importance level of a task.</summary>
public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2
}

/// <summary>A single to-do item. This class is serialized to JSON as-is.</summary>
public sealed class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string Category { get; set; } = "General";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Optional due date (date part only).</summary>
    public DateTime? DueDate { get; set; }

    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>A task is overdue when it is still pending and its due date is before <paramref name="today"/>.</summary>
    public bool IsOverdue(DateTime today) =>
        !IsCompleted && DueDate.HasValue && DueDate.Value.Date < today.Date;

    /// <summary>True when the task is still pending and due on <paramref name="today"/>.</summary>
    public bool IsDueToday(DateTime today) =>
        !IsCompleted && DueDate.HasValue && DueDate.Value.Date == today.Date;

    [JsonIgnore]
    public string PriorityText => Priority.ToString();
}
