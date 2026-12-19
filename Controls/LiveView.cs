using TodoListApp.Events;
using TodoListApp.Services;

namespace TodoListApp.Controls;

/// <summary>
/// Base class for screens that must stay in sync with the task data.
/// It is the subscriber side of <see cref="TaskService.TaskChanged"/>:
///  * the subscription is made once in the constructor and removed in Dispose (no leaks, no duplicates);
///  * when tasks change, a hidden screen only remembers that it is out of date and refreshes when it is shown;
///  * several quick changes (e.g. "clear completed") are merged into one refresh.
/// </summary>
internal abstract class LiveView : UserControl
{
    private bool _dirty = true;
    private bool _refreshQueued;

    protected LiveView(TaskService service)
    {
        Service = service;
        Service.TaskChanged += Service_TaskChanged;
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        DoubleBuffered = true;
    }

    protected TaskService Service { get; }

    /// <summary>Rebuilds the screen from the current data.</summary>
    protected abstract void RefreshContent();

    private void Service_TaskChanged(object? sender, TaskChangedEventArgs e) => MarkDirty();

    protected void MarkDirty()
    {
        _dirty = true;
        if (Visible && IsHandleCreated && !_refreshQueued)
        {
            _refreshQueued = true;
            BeginInvoke(new Action(RunRefresh)); // run after the current event handler has finished
        }
    }

    private void RunRefresh()
    {
        _refreshQueued = false;
        if (IsDisposed || !_dirty || !Visible) return;
        _dirty = false;
        RefreshContent();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && _dirty && !_refreshQueued) RunRefresh();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Service.TaskChanged -= Service_TaskChanged;
        base.Dispose(disposing);
    }
}
