namespace NTCast.Services;

/// <summary>Brings another program's window to the front without ever waiting on that program.</summary>
internal static class WindowSwitcher
{
    /// <summary>False when the window has closed since it was listed.</summary>
    public static bool SwitchTo(nint window)
    {
        if (!Native.IsWindow(window)) return false;

        // Asks without waiting, so a hung program cannot freeze NTCast.
        if (Native.IsIconic(window)) Native.ShowWindowAsync(window, Native.SW_RESTORE);

        TextInjector.TakeForeground(FrontOf(window));
        return true;
    }

    /// <summary>A window with a dialog open has to be entered through the dialog.</summary>
    private static nint FrontOf(nint window)
    {
        var popup = Native.GetLastActivePopup(window);
        return Native.IsWindowVisible(popup) ? popup : window;
    }
}
