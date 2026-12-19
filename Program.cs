using TodoListApp.Forms;
using TodoListApp.Services;

namespace TodoListApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Only one copy may run: two copies would overwrite each other's tasks.json.
        using var mutex = new Mutex(true, @"Local\TodoListApp.SingleInstance", out bool isFirstInstance);
        ApplicationConfiguration.Initialize();

        if (!isFirstInstance)
        {
            MessageBox.Show("To-Do List is already running.", "To-Do List", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Unexpected errors: show a readable message instead of crashing. Tasks are saved after every change.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) ShowUnexpectedError(ex);
        };

        var storage = new JsonStorageService();     // %LOCALAPPDATA%\TodoListApp\tasks.json
        var tasks = new TaskService(storage);
        Application.Run(new MainForm(tasks));

        mutex.ReleaseMutex();
    }

    private static void ShowUnexpectedError(Exception ex) =>
        MessageBox.Show(
            "Something unexpected went wrong:\n\n" + ex.Message +
            "\n\nYour tasks are saved after every change, so your data is safe.",
            "To-Do List", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
