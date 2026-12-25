using System.Runtime.InteropServices;

namespace NTCast.Services;

/// <summary>A hidden window for the hotkey, the tray icon and clipboard changes.</summary>
internal sealed class MessageWindow
{
    private const uint TrayMessage = Native.WM_APP + 1;
    private const uint NoRepeat = 0x4000;
    private const uint AddIcon = 0, ModifyIcon = 1, DeleteIcon = 2;
    private int hotkeyId = 1;
    private readonly Native.WindowProc proc; // Held so the garbage collector leaves the callback alone.
    private readonly uint taskbarCreated = Native.RegisterWindowMessageW("TaskbarCreated");
    private Native.NotifyIcon icon;

    public nint Handle { get; }
    /// <summary>The shortcut Windows has really given NTCast. Null when every choice was taken.</summary>
    public Hotkey? ActiveHotkey { get; private set; }
    /// <summary>While set, pressing the shortcut calls this instead of raising <see cref="HotkeyPressed"/>.</summary>
    public Action? HotkeyCapture { get; set; }
    public event Action? HotkeyPressed;
    public event Action? ClipboardChanged;
    public event Action? TrayClicked;
    public Func<IReadOnlyList<(string Text, bool Checked, Action Run)>>? TrayMenu { get; set; }

    public MessageWindow()
    {
        proc = Handle_;
        var instance = Native.GetModuleHandleW(null);
        var type = new Native.WindowClass { Size = (uint)Marshal.SizeOf<Native.WindowClass>(), Proc = Marshal.GetFunctionPointerForDelegate(proc), Instance = instance, Name = "NTCastMessages" };
        Native.RegisterClassExW(ref type);
        // Not a message-only window: those never hear that Explorer restarted.
        Handle = Native.CreateWindowExW(0x80, "NTCastMessages", "NTCast", 0, 0, 0, 0, 0, 0, 0, instance, 0);
        if (Handle == 0) throw new System.ComponentModel.Win32Exception();
        Native.AddClipboardFormatListener(Handle);
    }

    /// <summary>Changes the shortcut. When the new one is taken, returns false and keeps the old one.
    /// Call on the thread that made this window.</summary>
    public bool RegisterHotkey(Hotkey hotkey)
    {
        // Windows refuses a combination that is already registered, even by this window.
        if (ActiveHotkey?.HasSameKeys(hotkey) == true) return true;

        var spareId = hotkeyId == 1 ? 2 : 1;
        if (!Native.RegisterHotKey(Handle, spareId, hotkey.Modifiers | NoRepeat, hotkey.Key)) return false;
        if (ActiveHotkey is not null) Native.UnregisterHotKey(Handle, hotkeyId);

        hotkeyId = spareId;
        ActiveHotkey = hotkey;
        UpdateTrayTip();
        return true;
    }

    public void ShowTray(string iconPath)
    {
        icon = new Native.NotifyIcon
        {
            Size = (uint)Marshal.SizeOf<Native.NotifyIcon>(), Window = Handle, Id = 1, Flags = 7, Callback = TrayMessage,
            Icon = Native.LoadImageW(0, iconPath, 1, 0, 0, 0x50), Tip = TrayTip, Info = "", InfoTitle = "",
        };
        Native.Shell_NotifyIconW(AddIcon, ref icon);
    }

    public void HideTray() => Native.Shell_NotifyIconW(DeleteIcon, ref icon);

    private string TrayTip => ActiveHotkey is null ? "NTCast: its shortcuts are all in use" : $"NTCast: {ActiveHotkey.Name}";

    private void UpdateTrayTip()
    {
        if (icon.Size == 0) return; // Not shown yet.
        icon.Tip = TrayTip;
        Native.Shell_NotifyIconW(ModifyIcon, ref icon);
    }

    private nint Handle_(nint window, uint message, nuint w, nint l)
    {
        try
        {
            if (message == Native.WM_HOTKEY) (HotkeyCapture ?? HotkeyPressed)?.Invoke();
            else if (message == Native.WM_CLIPBOARDUPDATE) ClipboardChanged?.Invoke();
            else if (message == TrayMessage && (uint)l == Native.WM_LBUTTONUP) TrayClicked?.Invoke();
            else if (message == TrayMessage && (uint)l == Native.WM_RBUTTONUP) OpenMenu();
            else if (message == taskbarCreated && icon.Size > 0) Native.Shell_NotifyIconW(AddIcon, ref icon);
        }
        catch (Exception e) { Log.Write(e); }
        return Native.DefWindowProcW(window, message, w, l);
    }

    private void OpenMenu()
    {
        var items = TrayMenu?.Invoke() ?? [];
        var menu = Native.CreatePopupMenu();
        for (var i = 0; i < items.Count; i++) Native.AppendMenuW(menu, items[i].Checked ? 8u : 0u, (nuint)(i + 1), items[i].Text);
        Native.GetCursorPos(out var at);
        // Without the foreground, the menu would not close on a click elsewhere.
        Native.SetForegroundWindow(Handle);
        var chosen = Native.TrackPopupMenu(menu, 0x0100 | 0x0080, at.X, at.Y, 0, Handle, 0);
        Native.DestroyMenu(menu);
        if (chosen > 0) items[chosen - 1].Run();
    }
}
