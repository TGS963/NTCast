using System.Runtime.InteropServices;

namespace NTCast.Services;

// The calls for listing open windows and switching to one. None of them waits for the other window to answer.
internal static unsafe partial class Native
{
    public const int GWL_EXSTYLE = -20, SW_RESTORE = 9;
    public const nint WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000, WS_EX_NOACTIVATE = 0x08000000;
    public const uint GW_OWNER = 4, GA_ROOTOWNER = 3, DWMWA_CLOAKED = 14, PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate int EnumWindowsProc(nint window, nint parameter);

    [DllImport("user32")] public static extern int EnumWindows(EnumWindowsProc callback, nint parameter);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsWindowVisible(nint window);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsIconic(nint window);
    // For another program's window this reads the title Windows keeps, so a hung program cannot stall it.
    [LibraryImport("user32")] public static partial int GetWindowTextW(nint window, char* text, int capacity);
    [LibraryImport("user32")] public static partial nint GetWindow(nint window, uint relation);
    [LibraryImport("user32")] public static partial nint GetAncestor(nint window, uint relation);
    [LibraryImport("user32")] public static partial nint GetShellWindow();
    [LibraryImport("user32")] public static partial nint GetLastActivePopup(nint window);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] public static partial nint FindWindowExW(nint parent, nint after, string className, string? title);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool ShowWindowAsync(nint window, int command);
    [LibraryImport("dwmapi")] public static partial int DwmGetWindowAttribute(nint window, uint attribute, out int value, int size);

    [LibraryImport("kernel32")] public static partial nint OpenProcess(uint access, int inheritHandle, uint processId);
    [LibraryImport("kernel32")] public static partial int QueryFullProcessImageNameW(nint process, uint flags, char* name, ref uint size);
    [LibraryImport("kernel32")] public static partial int CloseHandle(nint handle);
}
