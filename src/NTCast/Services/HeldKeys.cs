namespace NTCast.Services;

/// <summary>Which modifier keys are held down right now.</summary>
internal static class HeldKeys
{
    public static bool IsDown(int key) => Native.GetAsyncKeyState(key) < 0;

    /// <summary>Windows reports AltGr as Control plus right Alt.</summary>
    public static bool IsAltGr() => IsDown(Native.VK_RMENU) && IsDown(Native.VK_CONTROL);

    /// <summary>True while the held keys would make the next key a command. AltGr only types characters.</summary>
    public static bool IsShortcut()
    {
        if (IsDown(Native.VK_LWIN) || IsDown(Native.VK_RWIN)) return true;
        return (IsDown(Native.VK_CONTROL) || IsDown(Native.VK_MENU)) && !IsAltGr();
    }
}
