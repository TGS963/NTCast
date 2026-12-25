using NTCast.Core.Search;

namespace NTCast.Services;

/// <summary>Lists the windows that Alt+Tab would, most recently used first.</summary>
internal sealed class WindowReader
{
    private readonly ProgramNames programs = new();

    public List<OpenWindow> Read()
    {
        var handles = new List<nint>();
        Native.EnumWindows((window, _) =>
        {
            if (IsSwitchable(window)) handles.Add(window);
            return 1;
        }, 0);

        // Windows lists front to back, but keeps "always on top" windows in front however long ago they were used.
        return handles.OrderBy(IsAlwaysOnTop).Select(Describe).OfType<OpenWindow>().ToList();
    }

    private static bool IsSwitchable(nint window)
    {
        if (!Native.IsWindowVisible(window) || window == Native.GetShellWindow()) return false;

        Native.GetWindowThreadProcessId(window, out var process);
        if (process == Environment.ProcessId) return false;

        var style = Native.GetWindowLongPtrW(window, Native.GWL_EXSTYLE);
        if ((style & Native.WS_EX_TOOLWINDOW) != 0) return false;

        // Dialogs belong to another window, which is listed instead.
        var isAppWindow = (style & Native.WS_EX_APPWINDOW) != 0;
        var owner = Native.GetWindow(window, Native.GW_OWNER);
        if (!isAppWindow && owner != 0 && Native.IsWindowVisible(owner)) return false;
        if (!isAppWindow && (style & Native.WS_EX_NOACTIVATE) != 0) return false;

        return !IsCloaked(window);
    }

    /// <summary>Cloaked windows count as visible but are not on screen, such as suspended Store apps.</summary>
    private static bool IsCloaked(nint window) =>
        Native.DwmGetWindowAttribute(window, Native.DWMWA_CLOAKED, out var cloaked, sizeof(int)) == 0 && cloaked != 0;

    private static bool IsAlwaysOnTop(nint window) => (Native.GetWindowLongPtrW(window, Native.GWL_EXSTYLE) & Native.WS_EX_TOPMOST) != 0;

    private OpenWindow? Describe(nint window)
    {
        var title = Title(window);
        if (title.Length == 0) return null;

        var path = programs.PathOf(window);
        var fileName = Path.GetFileNameWithoutExtension(path) ?? "";
        var name = programs.NameOf(path);
        var profile = new SearchProfile(title, keywords: [name, fileName]);
        return new OpenWindow(window, title, name, path, profile);
    }

    private static unsafe string Title(nint window)
    {
        const int capacity = 512;
        var text = stackalloc char[capacity];
        var length = Native.GetWindowTextW(window, text, capacity);
        return new string(text, 0, length).Trim();
    }
}
