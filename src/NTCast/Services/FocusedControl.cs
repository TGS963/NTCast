namespace NTCast.Services;

/// <summary>Finds the control inside a window that has the keyboard.</summary>
internal static unsafe class FocusedControl
{
    /// <summary>The window itself when Windows does not say which control it is.</summary>
    public static nint Of(nint window, uint thread)
    {
        var info = new Native.ThreadInfo { Size = (uint)sizeof(Native.ThreadInfo) };
        return Native.GetGUIThreadInfo(thread, ref info) && info.Focus != 0 ? info.Focus : window;
    }
}
