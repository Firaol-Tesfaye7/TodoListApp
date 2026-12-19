# To-Do List Desktop Application

A modern Windows desktop to-do list written in C# with Windows Forms (.NET 10). It was built for an **Event-Driven Programming** course, so the application's behaviour is driven by real events: button clicks, text changes, check boxes, combo-box selections, date pickers, a timer, form load/closing and a custom `TaskChanged` event.

## Objectives

- Let users create, edit, delete, complete, reopen, search, filter and sort tasks.
- Show a live dashboard (totals, overdue, due today, completion rate).
- Store everything locally in a JSON file, so the app works offline.
- Demonstrate event-driven programming (built-in events, custom events, delegates, custom event arguments, correct subscribe/unsubscribe).

## Features

| Area | What you can do |
|---|---|
| Dashboard | Welcome heading, current date, total / pending / completed / overdue counts, completion percentage with progress bar, recent tasks, tasks due today. Updates automatically. |
| My Tasks | Add, edit, delete, complete, reopen, view details. Live search by title. Filter by status, priority and category. Sort by creation date or due date. |
| Pending | All incomplete tasks: complete, edit, delete, search, filter, sort. |
| Completed | View details, reopen, delete, **Clear completed** (with confirmation). |
| Task dialog | Title, description, priority (Low/Medium/High), category (pick or type), optional due date, validation, pre-filled when editing. |
| Quality | Overdue and "due today" badges, empty states, toast notifications, delete confirmations, friendly error messages. |

Keyboard: `Ctrl+N` opens the New Task dialog.

## Technologies

- C# / .NET 10, Windows Forms (`net10.0-windows`)
- `System.Text.Json` for storage (no other packages, no database)
- Visual Studio Code + .NET SDK (no Visual Studio needed)

## Project structure

```
TodoListApp/
├── Models/            TaskItem.cs                 task data + TaskPriority enum
├── Events/            TaskChangedEventArgs.cs     custom event args (TaskChanged, TaskAction, StorageError)
├── Services/          TaskService.cs              all task logic, validation, queries, events
│                      JsonStorageService.cs       safe JSON load/save
├── Controls/          Theme.cs, RoundedButton.cs, CardPanel.cs, RoundCheckBox.cs, BadgeLabel.cs,
│                      StatCard.cs, MiniTaskList.cs, EmptyState.cs, ToastControl.cs,
│                      TaskRowControl.cs, LiveView.cs, TaskListView.cs, DashboardView.cs
├── Forms/             MainForm.cs, TaskDialogForm.cs, TaskDetailsForm.cs
├── Resources/         app.ico
├── SampleData/        tasks.sample.json           optional example data
├── tests/             TodoListApp.Tests           dependency-free test runner for the non-UI code
├── Program.cs
├── TodoListApp.csproj
├── README.md
└── .gitignore
```

## Requirements and installation

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (check with `dotnet --version`)
- Optional: Visual Studio Code with the C# Dev Kit / C# extension

```
unzip TodoListApp_Complete.zip      (or "Extract All" in Explorer)
cd TodoListApp
dotnet restore
dotnet build
dotnet run
```

## How JSON storage works

- File: `%LOCALAPPDATA%\TodoListApp\tasks.json` (for example `C:\Users\<you>\AppData\Local\TodoListApp\tasks.json`). The folder is created automatically.
- Tasks are loaded in the main form's `Load` event and saved after **every** change, plus a final safety save in `FormClosing`.
- Saving writes a temporary file first and then swaps it in, so a crash cannot leave a half-written file.
- Missing file or empty file: the app starts with an empty list.
- Corrupted JSON: the file is **not deleted**. It is renamed to `tasks.corrupt-<date>-<time>.json`, a message tells you so, and the app starts empty.
- File locked or unreadable: you are warned and saving is disabled so the existing file is never overwritten.
- Save failures show a notification and the data stays in memory; on closing you can retry, close anyway, or keep the app open.
- To try the sample data, close the app and copy `SampleData/tasks.sample.json` to `%LOCALAPPDATA%\TodoListApp\tasks.json`.

## How to use

1. **Add a task**: click **+ New Task** (or `Ctrl+N`), type a title (required), fill in the rest, click **Add task**.
2. **Complete / reopen**: click the circle, or use the **Complete** / **Reopen** button.
3. **Edit**: click **Edit**; the dialog opens with the current values.
4. **Delete**: click **Delete** and confirm.
5. **Details**: click **Details** to see every field including the task ID.
6. **Search and filter**: type in the search box (results update as you type) and use the drop-downs. Filters combine.
7. **Sort**: choose *Newest first*, *Oldest first*, *Due date (soonest)* or *Due date (latest)*. Tasks without a due date are listed last.
8. **Clear completed**: on the Completed page, click **Clear completed** and confirm.

A due date in the past is allowed after you confirm it; such a task is shown as **Overdue**.

## Event-driven programming concepts (for the presentation)

| Event | Where | What it does |
|---|---|---|
| `Button.Click` | `MainForm` (New Task, navigation), `TaskRowControl` (Complete, Reopen, Details, Edit, Delete), `TaskDialogForm` (Save), `TaskListView` (Clear completed) | Starts the action. |
| `TextBox.TextChanged` | `TaskListView` search box; `TaskDialogForm` title | Live search; clears the validation message while typing. |
| `CheckBox.CheckedChanged` | `TaskRowControl` check circle; `TaskDialogForm` "Set a due date" | Completes/reopens a task; enables the date picker. |
| `ComboBox.SelectedIndexChanged` | `TaskListView` status, priority, category, sort | Re-filters and re-sorts the list. |
| `Form.Load` | `MainForm` | Loads the saved tasks and starts the clock. |
| `Form.FormClosing` | `MainForm` | Final save; offers retry/close/stay if saving fails. |
| `DateTimePicker.ValueChanged` | `TaskDialogForm` | Updates the "due in N days / overdue" hint and the due date that is saved. |
| `Timer.Tick` | `MainForm` (1 second) | Updates the clock; at midnight triggers `NotifyDayChanged` so overdue/due-today are re-evaluated. The toast uses a one-shot timer that stops itself. |
| **Custom event** `TaskService.TaskChanged` | `Services/TaskService.cs` | Raised after load, add, edit, delete, complete, reopen, clear completed, day change. |
| **Custom event** `TaskService.StorageError` | `Services/TaskService.cs` | Raised when saving fails. |
| **Custom event** `TaskRowControl.ActionRequested` / `TaskListView.TaskActionRequested` | Controls | Rows report user intent; the owner decides what to do (loose coupling). |

**Delegates and event arguments**

- `EventHandler<TaskChangedEventArgs>` is the delegate type of `TaskChanged`. `TaskChangedEventArgs` carries `ChangeType`, the affected `Task` and `AffectedCount`.
- `EventHandler<TaskActionEventArgs>` carries a task and a `TaskAction` (Details, Edit, Delete, Complete, Reopen).
- `EventHandler<StorageErrorEventArgs>` carries the error message.

**Publisher / subscribers**: `TaskService` is the publisher. Subscribers are `DashboardView` and the three `TaskListView`s (through the `LiveView` base class), which refresh themselves, and `MainForm`, which updates the sidebar counters and shows toast notifications. Nobody refreshes the dashboard manually.

**Subscription hygiene**

- Each subscription is made once, in a constructor.
- Everything is unsubscribed in `Dispose` / `OnFormClosed`; rows unsubscribe before they are disposed.
- Events are subscribed after controls are filled with initial values, so initialisation does not trigger them, and a flag stops the category drop-down from reacting to its own rebuild.
- Hidden screens only mark themselves "dirty" and refresh when shown; bursts of changes are merged into one refresh.

## Testing

Run the automated tests (no extra packages; they cover the non-UI logic and work on any OS with the .NET 10 SDK):

```
dotnet run --project tests/TodoListApp.Tests
```

They check: create/edit/delete/complete/reopen, empty-title and date validation, search, status/priority/category filters, sorting, statistics, due-today, clear completed, `TaskChanged` and `StorageError` events, unsubscription, JSON round-trip (data surviving a "restart"), missing file/folder, empty file, corrupted file backup, unique ids, save failure handling and the sample data.

The windows, layout, painting and mouse interactions can only be checked by running the app on Windows. A manual checklist: launch; add, edit, delete, complete and reopen tasks; type in the search box; change each filter and the sort; watch the dashboard numbers change; try an empty title; close and restart to confirm the tasks are still there; look at the empty states.

## Known limitations

- Windows only (Windows Forms).
- Search matches task titles only (as specified).
- One window instance at a time (a second launch shows a message).
