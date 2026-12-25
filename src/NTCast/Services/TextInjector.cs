using NTCast.Core.Clipboard;

namespace NTCast.Services;

/// <summary>Puts text into the window that was in front before NTCast.</summary>
internal static class TextInjector
{
    private static readonly TimeSpan ModifierReleaseLimit = TimeSpan.FromSeconds(1.5);

    /// <summary>Brings the target forward and waits until it has the keyboard. False when Windows refuses
    /// or a modifier key stays held.</summary>
    public static async Task<bool> Focus(nint target)
    {
        if (!Native.IsWindow(target)) return false;
        Native.SetForegroundWindow(target);
        for (var i = 0; i < 25 && Native.GetForegroundWindow() != target; i++) await Task.Delay(10);
        if (!await WaitForModifierRelease()) return false;
        return Native.GetForegroundWindow() == target;
    }

    /// <summary>Windows gives the foreground only to the program behind the last input, which a typed keyword is not.
    /// An empty mouse event makes that NTCast.</summary>
    public static void TakeForeground(nint window)
    {
        Send([new Native.Input()]);
        Native.SetForegroundWindow(window);
    }

    public static async Task Insert(nint target, string text, int backspaces, int caretLeft, Func<Task<bool>>? mayStart = null)
    {
        // An earlier paste must finish first, or the keyword is deleted long before its text arrives.
        await ClipboardLoan.WhenReturned();
        if (mayStart is not null && !await mayStart()) return;
        if (Native.GetForegroundWindow() != target) return;
        if (backspaces > 0)
        {
            Tap(Native.VK_BACK, backspaces);
            await Task.Delay(20);
        }

        // Pasting is the rule: some programs, Notepad among them, scramble text typed at full speed.
        if (await ClipboardLoan.TryPaste(text, PasteAndPlaceCaret)) return;
        await Type(text);
        PlaceCaret(caretLeft);

        async Task PasteAndPlaceCaret()
        {
            // Waiting for another paste to finish may have let the target lose the keyboard.
            if (Native.GetForegroundWindow() != target) return;
            Paste();
            await Task.Delay(80);
            PlaceCaret(caretLeft);
        }
    }

    private static void PlaceCaret(int stepsLeft)
    {
        if (stepsLeft > 0) Tap(Native.VK_LEFT, Math.Min(stepsLeft, 500));
    }

    public static void Paste() => Chord('V');

    /// <summary>Copies the selection to read it, then puts the clipboard back.</summary>
    public static Task<string> ReadSelection() => ClipboardLoan.Copy(() => Chord('C'));

    /// <summary>A held Alt or Win from the hotkey would turn typed letters into shortcuts. False if still held.</summary>
    private static async Task<bool> WaitForModifierRelease()
    {
        int[] modifiers = [Native.VK_CONTROL, Native.VK_SHIFT, Native.VK_MENU, Native.VK_LWIN, Native.VK_RWIN];
        var waited = System.Diagnostics.Stopwatch.StartNew();

        while (modifiers.Any(HeldKeys.IsDown))
        {
            if (waited.Elapsed > ModifierReleaseLimit) return false;
            await Task.Delay(10);
        }

        return true;
    }

    private static void Chord(char key) => Send([Key(Native.VK_CONTROL), Key(key), Key(key, up: true), Key(Native.VK_CONTROL, up: true)]);

    private static void Tap(int key, int count) =>
        Send([.. Enumerable.Range(0, count).SelectMany(_ => new[] { Key(key), Key(key, up: true) })]);

    /// <summary>For when the clipboard holds something that cannot be put back. One line only.</summary>
    private static async Task Type(string text)
    {
        const int pauseMilliseconds = 8;
        if (LineBreaks.In(text)) return;
        foreach (var symbol in text.EnumerateRunes())
        {
            // Both halves of an emoji go together.
            Send([.. symbol.ToString().SelectMany(half => new[] { Letter(half, 0), Letter(half, 2) })]);
            await Task.Delay(pauseMilliseconds);
        }
    }

    private static Native.Input Letter(char c, uint flags) => new() { Type = 1, Key = new() { Scan = c, Flags = 4 | flags } };
    private static Native.Input Key(int key, bool up = false) => new()
    {
        Type = 1, Key = new() { Key = (ushort)key, Flags = (up ? 2u : 0) | (key == Native.VK_LEFT ? 1u : 0) },
    };

    private static unsafe void Send(Native.Input[] inputs)
    {
        fixed (Native.Input* p = inputs) Native.SendInput((uint)inputs.Length, p, sizeof(Native.Input));
    }
}
