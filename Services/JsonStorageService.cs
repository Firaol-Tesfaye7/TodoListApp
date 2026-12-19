using System.Text.Json;
using System.Text.Json.Serialization;
using TodoListApp.Models;

namespace TodoListApp.Services;

/// <summary>Root object of the JSON file. Wrapping the list allows future versions to add fields.</summary>
public sealed class TaskDataFile
{
    public int Version { get; set; } = 1;
    public int NextId { get; set; } = 1;
    public List<TaskItem> Tasks { get; set; } = new();
}

public sealed record StorageLoadResult(TaskDataFile Data, string? Warning);

/// <summary>
/// Reads and writes tasks as JSON (System.Text.Json) in a per-user application-data folder.
/// It never throws for expected problems (missing, empty, corrupted or locked files).
/// </summary>
public sealed class JsonStorageService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // Set when an existing file could not be read or safely moved aside.
    // Saving is then refused so the unreadable file is never overwritten with an empty list.
    private bool _writeProtected;

    public JsonStorageService(string? filePath = null)
    {
        FilePath = filePath ?? DefaultFilePath;
    }

    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TodoListApp", "tasks.json");

    public string FilePath { get; }

    public StorageLoadResult Load()
    {
        _writeProtected = false;
        try
        {
            if (!File.Exists(FilePath))
                return new StorageLoadResult(new TaskDataFile(), null); // first run

            string json = ReadAllTextWithRetry(FilePath);
            if (string.IsNullOrWhiteSpace(json))
                return new StorageLoadResult(new TaskDataFile(), null); // empty file: just start fresh

            try
            {
                var data = JsonSerializer.Deserialize<TaskDataFile>(json, Options);
                if (data == null) throw new JsonException("The file did not contain task data.");
                data.Tasks ??= new List<TaskItem>();
                return new StorageLoadResult(data, null);
            }
            catch (JsonException ex)
            {
                return new StorageLoadResult(new TaskDataFile(), HandleCorruptFile(ex.Message));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _writeProtected = true;
            return new StorageLoadResult(new TaskDataFile(),
                $"Your task file could not be read ({ex.Message}).\n\nFile: {FilePath}\n\n" +
                "Saving is disabled so the file is not overwritten. Close any program using it and restart the application.");
        }
    }

    /// <summary>Writes all tasks. Returns false (with a message) instead of throwing.</summary>
    public bool TrySave(TaskDataFile data, out string? error)
    {
        error = null;
        if (_writeProtected)
        {
            error = "Saving is disabled because the existing task file could not be read. Your changes are kept in memory only.";
            return false;
        }

        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir); // recreate if deleted

            string json = JsonSerializer.Serialize(data, Options);
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json);               // write the new content first...
            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, null);      // ...then swap it in, so a crash never leaves a half-written file
            else
                File.Move(temp, FilePath);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Tasks could not be saved to \"{FilePath}\": {ex.Message}";
            return false;
        }
    }

    private static string ReadAllTextWithRetry(string path)
    {
        for (int attempt = 1; ; attempt++)
        {
            try { return File.ReadAllText(path); }
            catch (IOException) when (attempt < 3) { Thread.Sleep(150); }
        }
    }

    /// <summary>Moves an unreadable JSON file aside (never deletes it) and returns a message for the user.</summary>
    private string HandleCorruptFile(string reason)
    {
        string backup = Path.Combine(Path.GetDirectoryName(FilePath) ?? ".",
            $"tasks.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        try
        {
            File.Move(FilePath, backup);
            return $"The task file was damaged and could not be read ({reason}).\n\n" +
                   $"It was kept as:\n{backup}\n\nThe application started with an empty task list.";
        }
        catch (Exception ex)
        {
            _writeProtected = true;
            return $"The task file is damaged ({reason}) and could not be moved aside ({ex.Message}).\n\n" +
                   $"File: {FilePath}\n\nSaving is disabled so the file is not overwritten.";
        }
    }
}
