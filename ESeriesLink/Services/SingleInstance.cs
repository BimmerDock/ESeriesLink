using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ESeriesLink.Services;

/// <summary>
/// One app per Windows user: two of them would search side by side and could reserve and release the same ICOM
/// behind each other's back. A second start brings the running one to the front instead.
/// </summary>
static class SingleInstance
{
    static Mutex? mutex;

    /// <summary>True when this is the only instance; otherwise the running one is brought to the front.</summary>
    public static bool Claim()
    {
        mutex = new Mutex(initiallyOwned: true, @"Local\BimmerDock.ESeriesLink", out bool createdNew);
        if (createdNew)
            return true;
        using var self = Process.GetCurrentProcess();
        foreach (var other in Process.GetProcessesByName(self.ProcessName))
        {
            using (other)
            {
                if (other.Id == self.Id || other.MainWindowHandle == IntPtr.Zero)
                    continue;
                ShowWindow(other.MainWindowHandle, IsIconic(other.MainWindowHandle) ? SwRestore : SwShow);
                SetForegroundWindow(other.MainWindowHandle);
                break;
            }
        }
        return false;
    }

    const int SwShow = 5;
    const int SwRestore = 9;

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr window);
}
