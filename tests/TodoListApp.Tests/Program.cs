using TodoListApp.Events;
using TodoListApp.Models;
using TodoListApp.Services;

namespace TodoListApp.Tests;

/// <summary>Minimal self-contained test runner (no external packages needed).</summary>
internal static class Program
{
    private static int _passed, _failed;
    private static string _root = "";

    private static int Main()
    {
        _root = Path.Combine(Path.GetTempPath(), "TodoListAppTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);

        Run("Add creates a task with trimmed fields and unique ids", AddCreatesTask);
        Run("Empty / whitespace title is rejected and nothing is stored", EmptyTitleRejected);
        Run("Too-long title, description and out-of-range due date are rejected", OtherValidation);
        Run("Edit updates every field", EditUpdates);
        Run("Edit / delete / complete of a missing task throws InvalidOperationException", MissingTask);
        Run("Delete removes the task", DeleteRemoves);
        Run("Complete and reopen toggle status and CompletedAt", CompleteAndReopen);
        Run("Search matches title text, case-insensitively", Search);
        Run("Filters: status, priority, category and combinations", Filters);
        Run("Sorting by created date and due date (no due date last)", Sorting);
        Run("Statistics (total/pending/completed/overdue/percent)", Statistics);
        Run("Due-today and recent lists", DueTodayAndRecent);
        Run("Clear completed removes only completed tasks", ClearCompleted);
        Run("TaskChanged is raised with correct type and task for each operation", EventsRaised);
        Run("Unsubscribed handlers are not called; no duplicate calls", EventUnsubscribe);
        Run("JSON persistence round-trips every field across service instances", Persistence);
        Run("Saved JSON is human-readable and uses enum names", JsonShape);
        Run("Missing file and missing directory are handled (directory is created)", MissingFileAndDirectory);
        Run("Empty and whitespace-only file starts with an empty list, no warning", EmptyFile);
        Run("Corrupted JSON is preserved as a backup, warning returned, app continues", CorruptedFile);
        Run("Ids stay unique and are never reused after deleting the newest task", IdsNeverReused);
        Run("Invalid ids/titles in the file are repaired on load", RepairOnLoad);
        Run("Save failure raises StorageError instead of crashing", SaveFailure);
        Run("Day change notification is raised", DayChanged);
        Run("SampleData/tasks.sample.json loads without warnings", SampleData);
        Run("Categories list = defaults + custom categories in use", Categories);

        try { Directory.Delete(_root, true); } catch { /* best effort cleanup */ }
        Console.WriteLine();
        Console.WriteLine($"Result: {_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }

    // ---------- helpers ----------

    private static readonly DateTime Now = new(2026, 6, 15, 10, 0, 0);

    private static string NewPath() => Path.Combine(_root, Guid.NewGuid().ToString("N"), "data", "tasks.json");

    private static TaskService NewService(string? path = null, Func<DateTime>? clock = null)
    {
        var svc = new TaskService(new JsonStorageService(path ?? NewPath()), clock ?? (() => Now));
        svc.Load();
        return svc;
    }

    private static void Run(string name, Action test)
    {
        try { test(); _passed++; Console.WriteLine("  PASS  " + name); }
        catch (Exception ex) { _failed++; Console.WriteLine("  FAIL  " + name + "\n        " + ex.Message); }
    }

    private static void True(bool condition, string message)
    {
        if (!condition) throw new Exception("Assertion failed: " + message);
    }

    private static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{what}: expected <{expected}> but was <{actual}>");
    }

    private static void Throws<TEx>(Action action, string what) where TEx : Exception
    {
        try { action(); }
        catch (TEx) { return; }
        catch (Exception ex) { throw new Exception($"{what}: expected {typeof(TEx).Name} but got {ex.GetType().Name}"); }
        throw new Exception($"{what}: expected {typeof(TEx).Name} but nothing was thrown");
    }

    private static TaskItem Add(TaskService s, string title, TaskPriority p = TaskPriority.Medium,
        string cat = "General", DateTime? due = null, DateTime? created = null)
    {
        var t = s.Add(title, "", p, cat, due);
        if (created.HasValue) t.CreatedAt = created.Value; // control ordering deterministically
        return t;
    }

    // ---------- tests ----------

    private static void AddCreatesTask()
    {
        var s = NewService();
        var a = s.Add("  Buy milk  ", " 2 litres ", TaskPriority.High, " Shopping ", new DateTime(2026, 6, 20, 15, 30, 0));
        var b = s.Add("Second", "", TaskPriority.Low, "", null);
        Equal("Buy milk", a.Title, "title trimmed");
        Equal("2 litres", a.Description, "description trimmed");
        Equal("Shopping", a.Category, "category trimmed");
        Equal(new DateTime(2026, 6, 20), a.DueDate!.Value, "due date keeps date part only");
        Equal(Now, a.CreatedAt, "created date");
        Equal("General", b.Category, "blank category falls back to General");
        True(a.Id != b.Id && a.Id > 0 && b.Id > 0, "ids unique and positive");
        Equal(2, s.Tasks.Count, "count");
    }

    private static void EmptyTitleRejected()
    {
        var s = NewService();
        Throws<ArgumentException>(() => s.Add("", "", TaskPriority.Low, "General", null), "empty");
        Throws<ArgumentException>(() => s.Add("   ", "", TaskPriority.Low, "General", null), "whitespace");
        Throws<ArgumentException>(() => s.Add(null!, "", TaskPriority.Low, "General", null), "null");
        Equal(0, s.Tasks.Count, "nothing stored");
        Equal("Please enter a task title.", TaskService.Validate(" ", null, null)!, "message");
    }

    private static void OtherValidation()
    {
        var s = NewService();
        Throws<ArgumentException>(() => s.Add(new string('x', 101), "", TaskPriority.Low, "G", null), "long title");
        s.Add(new string('x', 100), "", TaskPriority.Low, "G", null);
        Throws<ArgumentException>(() => s.Add("t", new string('d', 501), TaskPriority.Low, "G", null), "long description");
        Throws<ArgumentException>(() => s.Add("t", "", TaskPriority.Low, "G", new DateTime(1999, 1, 1)), "date too early");
        Throws<ArgumentException>(() => s.Add("t", "", TaskPriority.Low, "G", new DateTime(2101, 1, 1)), "date too late");
        Equal(1, s.Tasks.Count, "only the valid one stored");
    }

    private static void EditUpdates()
    {
        var s = NewService();
        var t = s.Add("Old", "old desc", TaskPriority.Low, "Work", null);
        s.Update(t.Id, " New ", "new desc", TaskPriority.High, "Study", new DateTime(2026, 7, 1));
        var r = s.GetById(t.Id)!;
        Equal("New", r.Title, "title"); Equal("new desc", r.Description, "desc");
        Equal(TaskPriority.High, r.Priority, "priority"); Equal("Study", r.Category, "category");
        Equal(new DateTime(2026, 7, 1), r.DueDate!.Value, "due");
        s.Update(t.Id, "New", "", TaskPriority.High, "Study", null);
        True(s.GetById(t.Id)!.DueDate == null, "due date can be cleared");
        Throws<ArgumentException>(() => s.Update(t.Id, "", "", TaskPriority.Low, "x", null), "invalid edit");
        Equal("New", s.GetById(t.Id)!.Title, "invalid edit leaves task unchanged");
    }

    private static void MissingTask()
    {
        var s = NewService();
        Throws<InvalidOperationException>(() => s.Update(99, "x", "", TaskPriority.Low, "x", null), "update");
        Throws<InvalidOperationException>(() => s.Delete(99), "delete");
        Throws<InvalidOperationException>(() => s.SetCompleted(99, true), "complete");
    }

    private static void DeleteRemoves()
    {
        var s = NewService();
        var a = Add(s, "A"); var b = Add(s, "B");
        s.Delete(a.Id);
        Equal(1, s.Tasks.Count, "count"); True(s.GetById(a.Id) == null, "A gone"); True(s.GetById(b.Id) != null, "B stays");
    }

    private static void CompleteAndReopen()
    {
        var s = NewService();
        var t = Add(s, "A");
        s.SetCompleted(t.Id, true);
        True(t.IsCompleted && t.CompletedAt == Now, "completed with timestamp");
        s.SetCompleted(t.Id, false);
        True(!t.IsCompleted && t.CompletedAt == null, "reopened and timestamp cleared");
    }

    private static void Search()
    {
        var s = NewService();
        Add(s, "Write report"); Add(s, "Buy groceries"); Add(s, "Report bugs");
        Equal(2, s.Query(new TaskQuery { SearchText = "REPORT" }).Count, "case-insensitive");
        Equal(1, s.Query(new TaskQuery { SearchText = "  groc " }).Count, "trimmed text");
        Equal(0, s.Query(new TaskQuery { SearchText = "zzz" }).Count, "no match");
        Equal(3, s.Query(new TaskQuery { SearchText = "" }).Count, "empty search = all");
    }

    private static void Filters()
    {
        var s = NewService();
        var a = Add(s, "A", TaskPriority.High, "Work", new DateTime(2026, 6, 1));   // overdue
        var b = Add(s, "B", TaskPriority.Low, "Home", new DateTime(2026, 6, 15));   // due today
        var c = Add(s, "C", TaskPriority.High, "work", null);
        var d = Add(s, "D", TaskPriority.Medium, "Work", new DateTime(2026, 6, 1)); // overdue but completed
        s.SetCompleted(d.Id, true);

        Equal(3, s.Query(new TaskQuery { Status = TaskStatusFilter.Pending }).Count, "pending");
        Equal(1, s.Query(new TaskQuery { Status = TaskStatusFilter.Completed }).Count, "completed");
        var overdue = s.Query(new TaskQuery { Status = TaskStatusFilter.Overdue });
        Equal(1, overdue.Count, "overdue excludes completed and today"); Equal(a.Id, overdue[0].Id, "overdue is A");
        Equal(2, s.Query(new TaskQuery { Priority = TaskPriority.High }).Count, "priority High");
        Equal(3, s.Query(new TaskQuery { Category = "Work" }).Count, "category (case-insensitive)");
        Equal(1, s.Query(new TaskQuery { Category = "Work", Priority = TaskPriority.High, Status = TaskStatusFilter.Pending, SearchText = "c" }).Count, "combined");
    }

    private static void Sorting()
    {
        var s = NewService();
        var a = Add(s, "A", due: new DateTime(2026, 7, 10), created: new DateTime(2026, 1, 3));
        var b = Add(s, "B", due: null, created: new DateTime(2026, 1, 1));
        var c = Add(s, "C", due: new DateTime(2026, 7, 5), created: new DateTime(2026, 1, 2));

        string Order(TaskSortOrder o) => string.Join("", s.Query(new TaskQuery { Sort = o }).Select(t => t.Title));
        Equal("ACB", Order(TaskSortOrder.NewestFirst), "newest first");
        Equal("BCA", Order(TaskSortOrder.OldestFirst), "oldest first");
        Equal("CAB", Order(TaskSortOrder.DueDateSoonest), "due soonest, none last");
        Equal("ACB", Order(TaskSortOrder.DueDateLatest), "due latest, none last");
    }

    private static void Statistics()
    {
        var s = NewService();
        var z = s.GetStatistics();
        Equal(0, z.Total, "empty total"); Equal(0, z.CompletionPercent, "empty percent (no divide by zero)");

        Add(s, "A", due: new DateTime(2026, 6, 14));                    // overdue
        Add(s, "B", due: new DateTime(2026, 6, 15));                    // today
        var c = Add(s, "C", due: new DateTime(2026, 6, 1)); s.SetCompleted(c.Id, true); // completed, not overdue
        var st = s.GetStatistics();
        Equal(3, st.Total, "total"); Equal(2, st.Pending, "pending"); Equal(1, st.Completed, "completed");
        Equal(1, st.Overdue, "overdue"); Equal(33, st.CompletionPercent, "percent 1/3");

        var d = Add(s, "D"); s.SetCompleted(d.Id, true);
        Equal(50, s.GetStatistics().CompletionPercent, "percent 2/4");
    }

    private static void DueTodayAndRecent()
    {
        var s = NewService();
        Add(s, "Low today", TaskPriority.Low, due: Now.Date, created: new DateTime(2026, 1, 1));
        Add(s, "High today", TaskPriority.High, due: Now.Date, created: new DateTime(2026, 1, 2));
        var done = Add(s, "Done today", due: Now.Date, created: new DateTime(2026, 1, 3)); s.SetCompleted(done.Id, true);
        Add(s, "Tomorrow", due: Now.Date.AddDays(1), created: new DateTime(2026, 1, 4));

        var due = s.GetDueToday();
        Equal(2, due.Count, "completed and other-day tasks excluded");
        Equal("High today", due[0].Title, "highest priority first");
        var recent = s.GetRecent(2);
        Equal("Tomorrow", recent[0].Title, "newest first"); Equal(2, recent.Count, "limit respected");
    }

    private static void ClearCompleted()
    {
        var s = NewService();
        Equal(0, s.ClearCompleted(), "nothing to clear");
        var a = Add(s, "A"); var b = Add(s, "B"); Add(s, "C");
        s.SetCompleted(a.Id, true); s.SetCompleted(b.Id, true);
        Equal(2, s.ClearCompleted(), "removed count");
        Equal(1, s.Tasks.Count, "pending kept"); Equal("C", s.Tasks[0].Title, "kept the right one");
    }

    private static void EventsRaised()
    {
        var s = NewService();
        var log = new List<TaskChangedEventArgs>();
        s.TaskChanged += (_, e) => log.Add(e);

        var t = s.Add("A", "", TaskPriority.Low, "G", null);
        s.Update(t.Id, "A2", "", TaskPriority.Low, "G", null);
        s.SetCompleted(t.Id, true);
        s.SetCompleted(t.Id, true);   // no change -> no event
        s.SetCompleted(t.Id, false);
        s.Delete(t.Id);
        var x = s.Add("B", "", TaskPriority.Low, "G", null); s.SetCompleted(x.Id, true);
        s.ClearCompleted();

        var types = log.Select(e => e.ChangeType).ToArray();
        var expected = new[] { TaskChangeType.Added, TaskChangeType.Edited, TaskChangeType.Completed, TaskChangeType.Reopened,
                               TaskChangeType.Deleted, TaskChangeType.Added, TaskChangeType.Completed, TaskChangeType.CompletedCleared };
        Equal(string.Join(",", expected), string.Join(",", types), "event sequence");
        Equal(t.Id, log[0].Task!.Id, "task passed in args");
        Equal(1, log[^1].AffectedCount, "cleared count in args");

        // invalid operations must not raise events
        int before = log.Count;
        try { s.Add("", "", TaskPriority.Low, "G", null); } catch (ArgumentException) { }
        Equal(before, log.Count, "no event for rejected input");
    }

    private static void EventUnsubscribe()
    {
        var s = NewService();
        int calls = 0;
        EventHandler<TaskChangedEventArgs> handler = (_, _) => calls++;
        s.TaskChanged += handler;
        s.Add("A", "", TaskPriority.Low, "G", null);
        Equal(1, calls, "called once while subscribed");
        s.TaskChanged -= handler;
        s.Add("B", "", TaskPriority.Low, "G", null);
        Equal(1, calls, "not called after unsubscribe");
    }

    private static void Persistence()
    {
        string path = NewPath();
        var s1 = NewService(path);
        var a = s1.Add("Alpha", "desc α", TaskPriority.High, "Work", new DateTime(2026, 8, 9));
        var b = s1.Add("Beta", "", TaskPriority.Low, "Home", null);
        s1.SetCompleted(b.Id, true);

        var s2 = new TaskService(new JsonStorageService(path), () => Now);
        string? warning = s2.Load();
        True(warning == null, "no warning on clean load");
        Equal(2, s2.Tasks.Count, "count after restart");
        var a2 = s2.GetById(a.Id)!; var b2 = s2.GetById(b.Id)!;
        Equal("Alpha", a2.Title, "title"); Equal("desc α", a2.Description, "unicode description");
        Equal(TaskPriority.High, a2.Priority, "priority"); Equal("Work", a2.Category, "category");
        Equal(new DateTime(2026, 8, 9), a2.DueDate!.Value, "due"); Equal(a.CreatedAt, a2.CreatedAt, "created");
        True(b2.IsCompleted && b2.CompletedAt == Now, "completion state");
        var c = s2.Add("Gamma", "", TaskPriority.Low, "G", null);
        True(c.Id > b.Id, "new id continues the sequence");
        True(!File.Exists(path + ".tmp"), "temp file cleaned up");
    }

    private static void JsonShape()
    {
        string path = NewPath();
        var s = NewService(path);
        s.Add("Shape", "", TaskPriority.High, "Work", null);
        string json = File.ReadAllText(path);
        True(json.Contains("\"Priority\": \"High\""), "enum written as text");
        True(json.Contains('\n'), "indented");
        True(!json.Contains("PriorityText"), "computed properties are not stored");
    }

    private static void MissingFileAndDirectory()
    {
        string path = NewPath();
        True(!Directory.Exists(Path.GetDirectoryName(path)!), "precondition: directory missing");
        var s = new TaskService(new JsonStorageService(path), () => Now);
        True(s.Load() == null, "no warning for first run");
        Equal(0, s.Tasks.Count, "empty");
        s.Add("A", "", TaskPriority.Low, "G", null);
        True(File.Exists(path), "directory and file created on save");

        Directory.Delete(Path.GetDirectoryName(path)!, true);   // user deletes the folder while app runs
        s.Add("B", "", TaskPriority.Low, "G", null);
        True(File.Exists(path), "folder recreated on next save");
    }

    private static void EmptyFile()
    {
        foreach (string content in new[] { "", "   \n  " })
        {
            string path = NewPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            var s = new TaskService(new JsonStorageService(path), () => Now);
            True(s.Load() == null, "no warning");
            Equal(0, s.Tasks.Count, "empty list");
            s.Add("Works", "", TaskPriority.Low, "G", null);
            Equal(1, new TaskService(new JsonStorageService(path), () => Now).Tap(x => x.Load()).Tasks.Count, "saves normally afterwards");
        }
    }

    private static T Tap<T>(this T value, Action<T> action) { action(value); return value; }

    private static void CorruptedFile()
    {
        foreach (string content in new[] { "{ not json", "[1,2,3]", "{\"Tasks\":[{\"Priority\":\"Urgent\"}]}", "{\"Tasks\": 5}" })
        {
            string path = NewPath();
            string dir = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, content);

            var s = new TaskService(new JsonStorageService(path), () => Now);
            string? warning = s.Load();
            True(warning != null, $"warning returned for: {content}");
            Equal(0, s.Tasks.Count, "starts empty");
            var backups = Directory.GetFiles(dir, "tasks.corrupt-*.json");
            Equal(1, backups.Length, "one backup file");
            Equal(content, File.ReadAllText(backups[0]), "backup has the original content (nothing discarded)");
            s.Add("After", "", TaskPriority.Low, "G", null);
            Equal(1, new TaskService(new JsonStorageService(path), () => Now).Tap(x => x.Load()).Tasks.Count, "app keeps working");
        }
    }

    private static void IdsNeverReused()
    {
        string path = NewPath();
        var s = NewService(path);
        var a = s.Add("A", "", TaskPriority.Low, "G", null);
        var b = s.Add("B", "", TaskPriority.Low, "G", null);
        s.Delete(b.Id);
        var c = s.Add("C", "", TaskPriority.Low, "G", null);
        True(c.Id > b.Id, "id of deleted newest task not reused");
        var s2 = NewService(path);
        var d = s2.Add("D", "", TaskPriority.Low, "G", null);
        True(d.Id > c.Id && d.Id != a.Id, "still unique after restart");
        Equal(3, s2.Tasks.Select(t => t.Id).Distinct().Count(), "all unique");
    }

    private static void RepairOnLoad()
    {
        string path = NewPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """
            { "Tasks": [
              { "Id": 5, "Title": "Keep", "Priority": "Low" },
              { "Id": 5, "Title": "Duplicate id" },
              { "Id": 0, "Title": "   ", "Category": "" , "DueDate": "2026-07-01T13:00:00" },
              null
            ] }
            """);
        var s = new TaskService(new JsonStorageService(path), () => Now);
        True(s.Load() == null, "valid enough: no warning");
        Equal(3, s.Tasks.Count, "null entry skipped");
        Equal(3, s.Tasks.Select(t => t.Id).Distinct().Count(), "ids made unique");
        True(s.Tasks.All(t => t.Id > 0), "ids positive");
        True(s.Tasks.All(t => t.Title.Length > 0 && t.Category.Length > 0), "blank title/category repaired");
        Equal(new DateTime(2026, 7, 1), s.Tasks[2].DueDate!.Value, "due date normalised to date");
    }

    private static void SaveFailure()
    {
        // The "directory" for the file is actually an existing file, so saving cannot succeed.
        string blocker = Path.Combine(_root, "blocker-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(blocker, "I am a file");
        var s = new TaskService(new JsonStorageService(Path.Combine(blocker, "tasks.json")), () => Now);
        s.Load();
        string? message = null;
        s.StorageError += (_, e) => message = e.Message;
        var t = s.Add("Still in memory", "", TaskPriority.Low, "G", null);
        True(message != null && message.Contains("could not be saved"), "StorageError raised with a readable message");
        Equal(1, s.Tasks.Count, "task is kept in memory");
        True(!s.Save(out string? err) && err != null, "explicit Save reports failure");
    }

    private static void DayChanged()
    {
        var s = NewService();
        TaskChangeType? type = null;
        s.TaskChanged += (_, e) => type = e.ChangeType;
        s.NotifyDayChanged();
        Equal(TaskChangeType.DayChanged, type!.Value, "type");
    }

    private static void SampleData()
    {
        string? dir = AppContext.BaseDirectory;
        string? file = null;
        while (dir != null && file == null)
        {
            string candidate = Path.Combine(dir, "SampleData", "tasks.sample.json");
            if (File.Exists(candidate)) file = candidate;
            dir = Path.GetDirectoryName(dir);
        }
        True(file != null, "sample file found");
        string copy = NewPath();
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        File.Copy(file!, copy);   // work on a copy; the original must stay untouched
        var s = new TaskService(new JsonStorageService(copy), () => new DateTime(2026, 12, 19, 10, 0, 0));
        True(s.Load() == null, "no warning");
        var st = s.GetStatistics();
        Equal(6, st.Total, "total"); Equal(4, st.Pending, "pending"); Equal(2, st.Completed, "completed");
        Equal(1, st.Overdue, "one overdue task"); Equal(33, st.CompletionPercent, "percent");
        Equal(1, s.GetDueToday().Count, "one due today");
        Equal(7, s.Add("New", "", TaskPriority.Low, "G", null).Id, "NextId honoured");
    }

    private static void Categories()
    {
        var s = NewService();
        Add(s, "A", cat: "Gym"); Add(s, "B", cat: "work"); Add(s, "C", cat: "Zebra");
        var cats = s.GetCategories();
        Equal(TaskService.DefaultCategories.Length + 2, cats.Count, "defaults + Gym + Zebra (work duplicates Work)");
        True(cats.Contains("Gym") && cats.Contains("Zebra"), "custom categories included");
        Equal("General", cats[0], "defaults first");
    }
}
