using System.Collections.Concurrent;
using System.Diagnostics;

namespace NTCast.Services;

/// <summary>Which program owns a window, and what that program is called.</summary>
internal sealed class ProgramNames
{
    /// <summary>The program that draws the frame around Store apps, on their behalf.</summary>
    private const string StoreAppFrame = "ApplicationFrameHost.exe";

    private readonly ConcurrentDictionary<string, string> names = new();

    /// <summary>Null when Windows will not say, or when only the frame around a Store app can be found.</summary>
    public string? PathOf(nint window)
    {
        var path = ProcessPath(window);
        if (path is null || !path.EndsWith(StoreAppFrame, StringComparison.OrdinalIgnoreCase)) return path;

        var content = Native.FindWindowExW(window, 0, "Windows.UI.Core.CoreWindow", null);
        return content == 0 ? null : ProcessPath(content);
    }

    /// <summary>The program's own description of itself, such as "Google Chrome", or else its file name.</summary>
    public string NameOf(string? path) => path is null ? "" : names.GetOrAdd(path, ReadName);

    private static string ReadName(string path)
    {
        try
        {
            if (FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim() is { Length: > 0 } description) return WithoutExe(description);
        }
        catch (IOException) { } // The file has gone or cannot be read; its name still will do.
        return Path.GetFileNameWithoutExtension(path);
    }

    /// <summary>Notepad describes itself as "Notepad.exe".</summary>
    private static string WithoutExe(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

    private static unsafe string? ProcessPath(nint window)
    {
        Native.GetWindowThreadProcessId(window, out var id);
        var process = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, 0, id);
        if (process == 0) return null;
        try
        {
            const int capacity = 1024;
            var path = stackalloc char[capacity];
            var length = (uint)capacity;
            return Native.QueryFullProcessImageNameW(process, 0, path, ref length) == 0 ? null : new string(path, 0, (int)length);
        }
        finally { _ = Native.CloseHandle(process); }
    }
}
