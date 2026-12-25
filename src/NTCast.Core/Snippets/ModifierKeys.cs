namespace NTCast.Core.Snippets;

/// <summary>Which key presses are only modifiers, going by their Windows virtual key codes.</summary>
public static class ModifierKeys
{
    private const uint Shift = 0x10, Control = 0x11, Alt = 0x12, CapsLock = 0x14;
    private const uint LeftWindows = 0x5B, RightWindows = 0x5C;
    private const uint LeftShift = 0xA0, RightShift = 0xA1, LeftControl = 0xA2, RightControl = 0xA3;
    private const uint LeftAlt = 0xA4, RightAlt = 0xA5;

    public static bool IsModifier(uint key) =>
        key is Shift or Control or Alt or CapsLock or LeftWindows or RightWindows or (>= LeftShift and <= RightAlt);

    /// <summary>
    /// True for a modifier that cannot move the caret by itself. Alt and Windows open menus, so they are not,
    /// except right Alt while Control is down, which is AltGr.
    /// </summary>
    public static bool KeepsTypedText(uint key, bool controlIsDown) => key switch
    {
        Shift or LeftShift or RightShift or CapsLock => true,
        Control or LeftControl or RightControl => true,
        RightAlt => controlIsDown,
        _ => false,
    };
}
