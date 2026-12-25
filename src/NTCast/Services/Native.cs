using System.Runtime.InteropServices;

namespace NTCast.Services;

/// <summary>The Win32 calls NTCast needs, and nothing else.</summary>
internal static unsafe partial class Native
{
    public const uint WM_DESTROY = 0x0002, WM_QUIT = 0x0012, WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104, WM_COMMAND = 0x0111,
        WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205, WM_MBUTTONDOWN = 0x0207,
        WM_CLIPBOARDUPDATE = 0x031D, WM_HOTKEY = 0x0312, WM_APP = 0x8000;
    public const uint CF_UNICODETEXT = 13, CF_HDROP = 15, GMEM_MOVEABLE = 2;
    public const int VK_BACK = 0x08, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_CAPITAL = 0x14,
        VK_LEFT = 0x25, VK_LWIN = 0x5B, VK_RWIN = 0x5C;

    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct Size { public int Width, Height; }
    [StructLayout(LayoutKind.Sequential)] public struct Message { public nint Window; public uint Id; public nuint W; public nint L; public uint Time; public Point At; }
    [StructLayout(LayoutKind.Sequential)] public struct KeyboardHook { public uint Key, Scan, Flags, Time; public nuint Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct ThreadInfo { public uint Size, Flags; public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret; public Rect CaretRect; }
    [StructLayout(LayoutKind.Sequential)] public struct KeyInput { public ushort Key, Scan; public uint Flags, Time; public nuint Extra; }
    // The union in INPUT is as wide as MOUSEINPUT, eight bytes more than a key.
    [StructLayout(LayoutKind.Sequential)] public struct Input { public uint Type; public KeyInput Key; public ulong Padding; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WindowClass { public uint Size, Style; public nint Proc; public int ClassExtra, WindowExtra; public nint Instance, Icon, Cursor, Background; public string? Menu; public string Name; public nint SmallIcon; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NotifyIcon
    {
        public uint Size; public nint Window; public uint Id, Flags, Callback; public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags; public Guid Item; public nint BalloonIcon;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate nint WindowProc(nint window, uint message, nuint w, nint l);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate nint HookProc(int code, nuint w, nint l);

    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern ushort RegisterClassExW(ref WindowClass c);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern nint CreateWindowExW(uint ex, string cls, string name, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32")] public static partial nint DefWindowProcW(nint window, uint message, nuint w, nint l);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] public static partial uint RegisterWindowMessageW(string name);
    [LibraryImport("user32", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool UnregisterHotKey(nint window, int id);
    [LibraryImport("user32")] public static partial int GetMessageW(out Message message, nint window, uint min, uint max);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool PostThreadMessageW(uint thread, uint message, nuint w, nint l);
    [LibraryImport("kernel32")] public static partial uint GetCurrentThreadId();
    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)] public static partial nint GetModuleHandleW(string? name);

    [LibraryImport("user32")] public static partial nint GetForegroundWindow();
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool SetForegroundWindow(nint window);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsWindow(nint window);
    [LibraryImport("user32")] public static partial uint GetWindowThreadProcessId(nint window, out uint process);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetGUIThreadInfo(uint thread, ref ThreadInfo info);
    [LibraryImport("user32")] public static partial int GetClassNameW(nint window, char* name, int capacity);
    [LibraryImport("user32")] public static partial nint GetWindowLongPtrW(nint window, int index);
    [LibraryImport("user32")] public static partial uint GetDpiForWindow(nint window);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetCursorPos(out Point point);
    [LibraryImport("dwmapi")] public static partial int DwmSetWindowAttribute(nint window, uint attribute, in int value, int size);

    [LibraryImport("user32", SetLastError = true)] public static partial uint SendInput(uint count, Input* inputs, int size);
    [LibraryImport("user32")] public static partial short GetAsyncKeyState(int key);
    [LibraryImport("user32")] public static partial short GetKeyState(int key);
    [LibraryImport("user32")] public static partial nint GetKeyboardLayout(uint thread);
    [LibraryImport("user32")] public static partial int ToUnicodeEx(uint key, uint scan, byte* state, char* buffer, int capacity, uint flags, nint layout);
    [DllImport("user32", SetLastError = true)] public static extern nint SetWindowsHookExW(int id, HookProc proc, nint module, uint thread);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool UnhookWindowsHookEx(nint hook);
    [LibraryImport("user32")] public static partial nint CallNextHookEx(nint hook, int code, nuint w, nint l);

    [LibraryImport("user32", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool AddClipboardFormatListener(nint window);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool OpenClipboard(nint owner);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool CloseClipboard();
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool EmptyClipboard();
    [LibraryImport("user32")] public static partial nint GetClipboardData(uint format);
    [LibraryImport("user32")] public static partial nint SetClipboardData(uint format, nint data);
    [LibraryImport("user32")] public static partial uint EnumClipboardFormats(uint previous);
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool IsClipboardFormatAvailable(uint format);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] public static partial uint RegisterClipboardFormatW(string name);
    [LibraryImport("user32")] public static partial uint GetClipboardSequenceNumber();
    [LibraryImport("user32")] public static partial nint GetClipboardOwner();
    [LibraryImport("kernel32")] public static partial nint GlobalAlloc(uint flags, nuint size);
    [LibraryImport("kernel32")] public static partial nint GlobalFree(nint memory);
    [LibraryImport("kernel32")] public static partial void* GlobalLock(nint memory);
    [LibraryImport("kernel32")] public static partial int GlobalUnlock(nint memory);
    [LibraryImport("kernel32")] public static partial nuint GlobalSize(nint memory);
    [LibraryImport("shell32")] public static partial uint DragQueryFileW(nint drop, uint index, char* buffer, uint capacity);

    [DllImport("shell32", CharSet = CharSet.Unicode)] public static extern bool Shell_NotifyIconW(uint message, ref NotifyIcon icon);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] public static partial nint LoadImageW(nint instance, string name, uint type, int width, int height, uint flags);
    [LibraryImport("user32")] public static partial nint CreatePopupMenu();
    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool DestroyMenu(nint menu);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool AppendMenuW(nint menu, uint flags, nuint id, string? text);
    [LibraryImport("user32")] public static partial int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rect);

    [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = true)] public static extern int SHCreateItemFromParsingName(string path, nint context, in Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [LibraryImport("gdi32")] public static partial int GetObjectW(nint handle, int size, void* data);
    [LibraryImport("gdi32")] public static partial int GetDIBits(nint dc, nint bitmap, uint start, uint lines, void* bits, void* info, uint usage);
    [LibraryImport("gdi32")] public static partial int DeleteObject(nint handle);
    [LibraryImport("user32")] public static partial nint GetDC(nint window);
    [LibraryImport("user32")] public static partial int ReleaseDC(nint window, nint dc);
    [LibraryImport("ole32")] public static partial int CoCreateInstance(in Guid cls, nint outer, uint context, in Guid id, out nint instance);

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(Size size, int flags, out nint bitmap); }

    /// <summary>The name of the program that owns a window, without its extension.</summary>
    public static string? ProcessName(nint window)
    {
        if (window == 0) return null;
        GetWindowThreadProcessId(window, out var id);
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)id);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return null; }
    }
}
