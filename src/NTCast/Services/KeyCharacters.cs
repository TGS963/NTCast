namespace NTCast.Services;

/// <summary>What a key press types: some text, or an accent that waits for the next letter.</summary>
internal readonly record struct TypedKey(string Text, bool IsDeadKey);

/// <summary>Translates a key press with the keyboard layout of the window it goes to.</summary>
internal static unsafe class KeyCharacters
{
    /// <summary>Null for a key that types nothing, such as an arrow or Enter.</summary>
    public static TypedKey? Read(Native.KeyboardHook* key, uint thread)
    {
        const int keyCount = 256, longestText = 8, deadKey = -1;
        // Without this flag, translating here would disturb accents being typed in the other program.
        const uint leaveKeyboardStateAlone = 4;

        var state = stackalloc byte[keyCount];
        DescribeHeldKeys(state);

        var text = stackalloc char[longestText];
        var layout = Native.GetKeyboardLayout(thread);
        var count = Native.ToUnicodeEx(key->Key, key->Scan, state, text, longestText, leaveKeyboardStateAlone, layout);

        if (count == deadKey) return new TypedKey(new string(text, 0, 1), IsDeadKey: true);
        if (count <= 0 || char.IsControl(text[0])) return null;
        return new TypedKey(new string(text, 0, count), IsDeadKey: false);
    }

    private static void DescribeHeldKeys(byte* state)
    {
        const byte down = 0x80, toggledOn = 1;

        if (HeldKeys.IsDown(Native.VK_SHIFT)) state[Native.VK_SHIFT] = down;
        if ((Native.GetKeyState(Native.VK_CAPITAL) & 1) != 0) state[Native.VK_CAPITAL] = toggledOn;

        if (!HeldKeys.IsAltGr()) return;
        state[Native.VK_CONTROL] = state[Native.VK_LCONTROL] = down;
        state[Native.VK_MENU] = state[Native.VK_RMENU] = down;
    }
}
