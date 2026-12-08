using System.Runtime.InteropServices;

namespace ESeriesLink.Services;

/// <summary>
/// One app per Windows user: two of them would search side by side and could reserve and release the same ICOM
/// behind each other's back. A second start brings the running one to the front instead, also when its window is
/// hidden in the notification area (then it has no main window handle to find, so it is signalled through an event).
/// </summary>
static class SingleInstance
{
    const string MutexName = @"Local\BimmerDock.ESeriesLink";
    const string ShowEventName = @"Local\BimmerDock.ESeriesLink.Show";

    static Mutex? mutex;
    static EventWaitHandle? showEvent;

    /// <summary>Another start asked the running app to show its window; raised on a background thread.</summary>
    public static event Action? ShowRequested;

    /// <summary>True when this is the only instance; otherwise the running one is asked to show itself.</summary>
    public static bool Claim()
    {
        mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            // This start has the foreground: let the running app take it
            AllowSetForegroundWindow(AsfwAny);
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var existing))
            {
                using (existing)
                    existing.Set();
            }
            return false;
        }
        showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var listener = new Thread(() =>
        {
            while (showEvent.WaitOne())
                ShowRequested?.Invoke();
        })
        {
            IsBackground = true,
            Name = "Single instance",
        };
        listener.Start();
        return true;
    }

    const int AsfwAny = -1;

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);
}
