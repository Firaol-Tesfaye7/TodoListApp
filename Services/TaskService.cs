using TodoListApp.Events;
using TodoListApp.Models;

namespace TodoListApp.Services;

public enum TaskStatusFilter { All, Pending, Completed, Overdue }
public enum TaskSortOrder { NewestFirst, OldestFirst, DueDateSoonest, DueDateLatest }

/// <summary>Search / filter / sort settings used by the task list screens.</summary>
public sealed class TaskQuery
{
    public string SearchText { get; set; } = string.Empty;
    public TaskStatusFilter Status { get; set; } = TaskStatusFilter.All;
    public TaskPriority? Priority { get; set; }
    public string? Category { get; set; }
    public TaskSortOrder Sort { get; set; } = TaskSortOrder.NewestFirst;
}

public sealed record TaskStatistics(int Total, int Pending, int Completed, int Overdue, int CompletionPercent);

/// <summary>
/// Owns the task collection. All changes go through this class, which saves to JSON and then
/// raises <see cref="TaskChanged"/> so every interested part of the UI can update itself.
/// </summary>
public sealed class TaskService
{
    public const int MaxTitleLength = 100;
    public const int MaxDescriptionLength = 500;
    public static readonly DateTime MinDueDate = new(2000, 1, 1);
    public static readonly DateTime MaxDueDate = new(2100, 12, 31);

    public static readonly string[] DefaultCategories =
        { "General", "Work", "Personal", "Study", "Health", "Shopping" };

    private readonly JsonStorageService _storage;
    private readonly Func<DateTime> _clock;
    private readonly List<TaskItem> _tasks = new();
    private int _nextId = 1;

    public TaskService(JsonStorageService storage, Func<DateTime>? clock = null)
    {
        _storage = storage;
        _clock = clock ?? (() => DateTime.Now);
    }

    // ----- Events (custom event + delegate type EventHandler<T>) -----

    /// <summary>Raised after tasks are loaded, added, edited, deleted, completed, reopened or cleared.</summary>
    public event EventHandler<TaskChangedEventArgs>? TaskChanged;

    /// <summary>Raised when the JSON file cannot be saved.</summary>
    public event EventHandler<StorageErrorEventArgs>? StorageError;

    public IReadOnlyList<TaskItem> Tasks => _tasks;
    public DateTime Today => _clock().Date;
    public string StoragePath => _storage.FilePath;

    // ----- Loading -----

    /// <summary>Loads tasks from disk. Returns a warning message to show the user, or null.</summary>
    public string? Load()
    {
        var result = _storage.Load();
        _tasks.Clear();

        var usedIds = new HashSet<int>();
        int maxId = 0;
        foreach (var t in result.Data.Tasks.Where(t => t != null))
        {
            if (string.IsNullOrWhiteSpace(t.Title)) t.Title = "(Untitled task)";
            if (string.IsNullOrWhiteSpace(t.Category)) t.Category = "General";
            t.Description ??= string.Empty;
            if (t.DueDate.HasValue) t.DueDate = t.DueDate.Value.Date;
            if (t.Id > 0 && usedIds.Add(t.Id)) maxId = Math.Max(maxId, t.Id);
            else t.Id = 0; // invalid or duplicate id: reassigned below
            _tasks.Add(t);
        }

        _nextId = Math.Max(result.Data.NextId, maxId + 1);
        foreach (var t in _tasks.Where(t => t.Id == 0)) t.Id = _nextId++;

        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.Loaded, null, _tasks.Count));
        return result.Warning;
    }

    /// <summary>Saves immediately (used on close). Returns false if saving failed.</summary>
    public bool Save(out string? error)
    {
        bool ok = _storage.TrySave(new TaskDataFile { NextId = _nextId, Tasks = _tasks.ToList() }, out error);
        return ok;
    }

    private void Persist()
    {
        if (!Save(out string? error) && error != null)
            StorageError?.Invoke(this, new StorageErrorEventArgs(error));
    }

    private void RaiseTaskChanged(TaskChangedEventArgs e) => TaskChanged?.Invoke(this, e);

    // ----- Validation -----

    /// <summary>Returns an error message, or null if the values are valid.</summary>
    public static string? Validate(string? title, string? description, DateTime? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title)) return "Please enter a task title.";
        if (title.Trim().Length > MaxTitleLength) return $"The title can have at most {MaxTitleLength} characters.";
        if ((description?.Length ?? 0) > MaxDescriptionLength) return $"The description can have at most {MaxDescriptionLength} characters.";
        if (dueDate.HasValue && (dueDate.Value.Date < MinDueDate || dueDate.Value.Date > MaxDueDate))
            return $"The due date must be between {MinDueDate:d MMM yyyy} and {MaxDueDate:d MMM yyyy}.";
        return null;
    }

    private static void ThrowIfInvalid(string? title, string? description, DateTime? dueDate)
    {
        string? error = Validate(title, description, dueDate);
        if (error != null) throw new ArgumentException(error);
    }

    // ----- Commands -----

    public TaskItem Add(string title, string description, TaskPriority priority, string category, DateTime? dueDate)
    {
        ThrowIfInvalid(title, description, dueDate);
        var task = new TaskItem
        {
            Id = _nextId++,
            Title = title.Trim(),
            Description = (description ?? string.Empty).Trim(),
            Priority = priority,
            Category = NormalizeCategory(category),
            CreatedAt = _clock(),
            DueDate = dueDate?.Date
        };
        _tasks.Add(task);
        Persist();
        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.Added, task));
        return task;
    }

    public void Update(int id, string title, string description, TaskPriority priority, string category, DateTime? dueDate)
    {
        var task = GetRequired(id);
        ThrowIfInvalid(title, description, dueDate);
        task.Title = title.Trim();
        task.Description = (description ?? string.Empty).Trim();
        task.Priority = priority;
        task.Category = NormalizeCategory(category);
        task.DueDate = dueDate?.Date;
        Persist();
        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.Edited, task));
    }

    public void Delete(int id)
    {
        var task = GetRequired(id);
        _tasks.Remove(task);
        Persist();
        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.Deleted, task));
    }

    /// <summary>Marks a task completed or reopens it. Does nothing if the state is already correct.</summary>
    public void SetCompleted(int id, bool completed)
    {
        var task = GetRequired(id);
        if (task.IsCompleted == completed) return;
        task.IsCompleted = completed;
        task.CompletedAt = completed ? _clock() : null;
        Persist();
        RaiseTaskChanged(new TaskChangedEventArgs(
            completed ? TaskChangeType.Completed : TaskChangeType.Reopened, task));
    }

    /// <summary>Permanently removes all completed tasks and returns how many were removed.</summary>
    public int ClearCompleted()
    {
        int removed = _tasks.RemoveAll(t => t.IsCompleted);
        if (removed == 0) return 0;
        Persist();
        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.CompletedCleared, null, removed));
        return removed;
    }

    /// <summary>Called by the clock timer when midnight passes so dates are re-evaluated.</summary>
    public void NotifyDayChanged() =>
        RaiseTaskChanged(new TaskChangedEventArgs(TaskChangeType.DayChanged, null, 0));

    public TaskItem? GetById(int id) => _tasks.FirstOrDefault(t => t.Id == id);

    private TaskItem GetRequired(int id) =>
        GetById(id) ?? throw new InvalidOperationException("That task no longer exists. It may have been deleted.");

    private static string NormalizeCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();

    // ----- Queries -----

    public IReadOnlyList<TaskItem> Query(TaskQuery q)
    {
        DateTime today = Today;
        IEnumerable<TaskItem> items = _tasks;

        string search = q.SearchText?.Trim() ?? string.Empty;
        if (search.Length > 0)
            items = items.Where(t => t.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase));

        items = q.Status switch
        {
            TaskStatusFilter.Pending => items.Where(t => !t.IsCompleted),
            TaskStatusFilter.Completed => items.Where(t => t.IsCompleted),
            TaskStatusFilter.Overdue => items.Where(t => t.IsOverdue(today)),
            _ => items
        };

        if (q.Priority.HasValue) items = items.Where(t => t.Priority == q.Priority.Value);
        if (!string.IsNullOrEmpty(q.Category))
            items = items.Where(t => string.Equals(t.Category, q.Category, StringComparison.CurrentCultureIgnoreCase));

        items = q.Sort switch
        {
            TaskSortOrder.OldestFirst => items.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
            // Tasks without a due date always go last, whichever direction is chosen.
            TaskSortOrder.DueDateSoonest => items.OrderBy(t => t.DueDate.HasValue ? 0 : 1)
                                                 .ThenBy(t => t.DueDate).ThenByDescending(t => t.CreatedAt),
            TaskSortOrder.DueDateLatest => items.OrderBy(t => t.DueDate.HasValue ? 0 : 1)
                                                .ThenByDescending(t => t.DueDate).ThenByDescending(t => t.CreatedAt),
            _ => items.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };

        return items.ToList();
    }

    public TaskStatistics GetStatistics()
    {
        DateTime today = Today;
        int total = _tasks.Count;
        int completed = _tasks.Count(t => t.IsCompleted);
        int overdue = _tasks.Count(t => t.IsOverdue(today));
        int percent = total == 0 ? 0 : (int)Math.Round(completed * 100.0 / total, MidpointRounding.AwayFromZero);
        return new TaskStatistics(total, total - completed, completed, overdue, percent);
    }

    public IReadOnlyList<TaskItem> GetRecent(int count) =>
        _tasks.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).Take(count).ToList();

    public IReadOnlyList<TaskItem> GetDueToday()
    {
        DateTime today = Today;
        return _tasks.Where(t => t.IsDueToday(today))
                     .OrderByDescending(t => t.Priority).ThenBy(t => t.Title).ToList();
    }

    /// <summary>Default categories followed by any custom categories in use.</summary>
    public IReadOnlyList<string> GetCategories()
    {
        var result = new List<string>(DefaultCategories);
        foreach (var c in _tasks.Select(t => t.Category).Distinct(StringComparer.CurrentCultureIgnoreCase)
                                .OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase))
        {
            if (!result.Contains(c, StringComparer.CurrentCultureIgnoreCase)) result.Add(c);
        }
        return result;
    }
}
