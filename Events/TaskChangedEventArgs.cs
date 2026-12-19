using TodoListApp.Models;

namespace TodoListApp.Events;

/// <summary>Describes what happened to the task collection.</summary>
public enum TaskChangeType
{
    Loaded,
    Added,
    Edited,
    Deleted,
    Completed,
    Reopened,
    CompletedCleared,
    /// <summary>The calendar day rolled over, so "overdue" and "due today" may have changed.</summary>
    DayChanged
}

/// <summary>
/// Custom event arguments for <see cref="Services.TaskService.TaskChanged"/>.
/// Subscribers (dashboard, task lists, main form) inspect these to decide how to react.
/// </summary>
public sealed class TaskChangedEventArgs : EventArgs
{
    public TaskChangedEventArgs(TaskChangeType changeType, TaskItem? task = null, int affectedCount = 1)
    {
        ChangeType = changeType;
        Task = task;
        AffectedCount = affectedCount;
    }

    public TaskChangeType ChangeType { get; }

    /// <summary>The task involved, or null for bulk changes (load, clear completed, day change).</summary>
    public TaskItem? Task { get; }

    public int AffectedCount { get; }
}

/// <summary>Event data raised when a task row asks for an action (edit, delete, details...).</summary>
public enum TaskAction { Details, Edit, Delete, Complete, Reopen }

public sealed class TaskActionEventArgs : EventArgs
{
    public TaskActionEventArgs(TaskItem task, TaskAction action)
    {
        Task = task;
        Action = action;
    }

    public TaskItem Task { get; }
    public TaskAction Action { get; }
}

/// <summary>Event data raised when saving or loading the JSON file has a problem.</summary>
public sealed class StorageErrorEventArgs : EventArgs
{
    public StorageErrorEventArgs(string message) => Message = message;
    public string Message { get; }
}
