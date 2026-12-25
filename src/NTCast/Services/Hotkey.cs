namespace NTCast.Services;

/// <summary>A keyboard shortcut: its modifiers, its key and how it is written.</summary>
internal sealed record Hotkey(uint Modifiers, uint Key, string Name)
{
    public const uint Alt = 1, Control = 2, Shift = 4, Win = 8;
    private const uint Space = 0x20, FirstFunctionKey = 0x70, LastFunctionKey = 0x87;

    public bool HasSameKeys(Hotkey other) => Modifiers == other.Modifiers && Key == other.Key;

    /// <summary>Reads "Alt+Space" or "Ctrl+Shift+K". Null when it is not a usable shortcut.</summary>
    public static Hotkey? Parse(string text)
    {
        uint modifiers = 0, key = 0;
        foreach (var part in text.Split('+', StringSplitOptions.TrimEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "alt": modifiers |= Alt; break;
                case "ctrl" or "control": modifiers |= Control; break;
                case "shift": modifiers |= Shift; break;
                case "win": modifiers |= Win; break;
                case "space": key = Space; break;
                case { Length: 1 } letter when char.IsAsciiLetterOrDigit(letter[0]): key = char.ToUpperInvariant(letter[0]); break;
                case var f when f.StartsWith('f') && uint.TryParse(f[1..], out var n) && n is >= 1 and <= 24: key = FirstFunctionKey + n - 1; break;
                default: return null;
            }
        }
        return modifiers == 0 || key == 0 ? null : new Hotkey(modifiers, key, text);
    }

    public static bool IsFunctionKey(uint key) => key is >= FirstFunctionKey and <= LastFunctionKey;

    /// <summary>How a key is written, or null for a key that cannot be part of a shortcut.</summary>
    public static string? KeyName(uint key)
    {
        if (key == Space) return "Space";
        if (IsFunctionKey(key)) return $"F{key - FirstFunctionKey + 1}";
        var character = (char)key;
        return char.IsAsciiDigit(character) || char.IsAsciiLetterUpper(character) ? character.ToString() : null;
    }

    /// <summary>The shortcut for keys that were pressed. The key must have a <see cref="KeyName"/>.</summary>
    public static Hotkey From(uint modifiers, uint key)
    {
        var parts = new List<string>();
        if ((modifiers & Control) != 0) parts.Add("Ctrl");
        if ((modifiers & Alt) != 0) parts.Add("Alt");
        if ((modifiers & Shift) != 0) parts.Add("Shift");
        if ((modifiers & Win) != 0) parts.Add("Win");
        parts.Add(KeyName(key)!);
        return new Hotkey(modifiers, key, string.Join('+', parts));
    }
}
