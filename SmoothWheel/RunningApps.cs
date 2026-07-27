using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SmoothWheel;

/// <summary>
/// Enumerates the apps the user actually has open (top-level, visible windows) via
/// the Win32 process API — used by the "Pick running app" picker so users select the
/// exact process instead of guessing exe names (issue #1). For each window we resolve
/// its owning process's real image path with QueryFullProcessImageNameW, which works
/// for elevated/UWP/Adobe processes that Process.MainModule would throw on.
/// </summary>
internal static class RunningApps
{
    /// <summary>One row in the picker: window title, process name (no extension), full path.</summary>
    public sealed class AppEntry
    {
        public string Title { get; init; } = "";
        public string ProcessName { get; init; } = "";
        public string ExePath { get; init; } = "";
        public override string ToString() => $"{Title}  —  {ProcessName}";
    }

    /// <summary>
    /// Snapshot every top-level visible window's owning process. De-duplicated by
    /// process name (so five Explorer windows collapse into one row). Returns an
    /// empty list on failure rather than throwing — the picker just shows nothing.
    /// </summary>
    public static List<AppEntry> Snapshot()
    {
        var result = new List<AppEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        bool Callback(IntPtr hWnd, IntPtr _)
        {
            // Only real, visible, titled windows — skips the countless hidden helper
            // top-level windows that background processes create.
            if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd)) return true;
            int len = NativeMethods.GetWindowTextLength(hWnd);
            if (len <= 0) return true;
            var title = new System.Text.StringBuilder(len + 1);
            NativeMethods.GetWindowText(hWnd, title, title.Capacity);
            string titleStr = title.ToString();
            if (string.IsNullOrWhiteSpace(titleStr)) return true;

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == 0) return true;

            // GetProcessById throws on stale/invalid pids; guard per-window.
            string procName;
            try { procName = Process.GetProcessById((int)pid).ProcessName; }
            catch { return true; }

            if (!seen.Add(procName)) return true; // first window of this process wins

            result.Add(new AppEntry
            {
                Title = titleStr,
                ProcessName = procName,
                ExePath = TryGetFullPath(pid),
            });
            return true;
        }

        try
        {
            NativeMethods.EnumWindows(Callback, IntPtr.Zero);
            // Sort by title for predictable browsing.
            result.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            // Best-effort enumeration — never crash the picker.
        }
        return result;
    }

    /// <summary>
    /// Resolve the full image path of a process via QueryFullProcessImageNameW. Works
    /// where Process.MainModule fails (elevated/UWP/stale handles). Empty on failure.
    /// </summary>
    private static string TryGetFullPath(uint pid)
    {
        IntPtr h = IntPtr.Zero;
        try
        {
            h = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, pid);
            if (h == IntPtr.Zero) return "";
            var buf = new System.Text.StringBuilder(260);
            uint size = (uint)buf.Capacity;
            return NativeMethods.QueryFullProcessImageNameW(h, false, buf, ref size)
                ? buf.ToString()
                : "";
        }
        catch { return ""; }
        finally
        {
            if (h != IntPtr.Zero) NativeMethods.CloseHandle(h);
        }
    }
}
