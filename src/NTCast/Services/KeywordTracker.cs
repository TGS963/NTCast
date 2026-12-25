using NTCast.Core.Snippets;

namespace NTCast.Services;

/// <summary>Turns key and mouse presses into keyword matches, and counts them.</summary>
internal sealed unsafe class KeywordTracker(Action<KeywordMatch, nint> matched)
{
    private readonly Lock gate = new();
    private readonly KeywordMatcher matcher = new();
    private readonly DeadKeyComposer composer = new();
    private nint lastFocus;
    private int activity;

    /// <summary>Goes up with every press outside NTCast, so a change means the user has carried on.</summary>
    public int Activity => Volatile.Read(ref activity);

    public bool HasKeywords
    {
        get { lock (gate) return matcher.HasKeywords; }
    }

    public void Update(IReadOnlyList<Snippet> snippets)
    {
        lock (gate)
        {
            matcher.Update(snippets);
            composer.Reset();
        }
    }

    public void MouseDown()
    {
        var window = Native.GetForegroundWindow();
        Native.GetWindowThreadProcessId(window, out var process);
        if (process != Environment.ProcessId) Interlocked.Increment(ref activity);

        lock (gate) Forget();
    }

    public void KeyDown(Native.KeyboardHook* key)
    {
        if (ModifierKeys.IsModifier(key->Key))
        {
            ModifierDown(key->Key);
            return;
        }

        var window = Native.GetForegroundWindow();
        var thread = Native.GetWindowThreadProcessId(window, out var process);
        var isNTCast = process == Environment.ProcessId;
        // Typing into NTCast, to fill in a snippet's argument say, leaves the other program's text alone.
        if (!isNTCast) Interlocked.Increment(ref activity);

        var focus = FocusedControl.Of(window, thread);
        KeywordMatch? match;
        lock (gate)
        {
            if (focus != lastFocus) Forget();
            lastFocus = focus;

            var ignored = isNTCast || PasswordDetector.IsClassicPasswordBox(focus) || HeldKeys.IsShortcut();
            match = ignored ? Forget() : Follow(key, thread);
        }

        if (match is { } found) matched(found with { Activity = Activity }, window);
    }

    private void ModifierDown(uint key)
    {
        if (ModifierKeys.KeepsTypedText(key, HeldKeys.IsDown(Native.VK_CONTROL))) return;
        lock (gate) Forget();
    }

    private KeywordMatch? Follow(Native.KeyboardHook* key, uint thread)
    {
        var now = DateTimeOffset.UtcNow;
        if (key->Key == Native.VK_BACK) return Erase(now);
        if (KeyCharacters.Read(key, thread) is not { } typed) return Forget();

        var shown = typed.IsDeadKey ? composer.Accent(typed.Text[0]) : composer.Text(typed.Text);
        return matcher.Type(shown, now);
    }

    private KeywordMatch? Erase(DateTimeOffset now)
    {
        // What Backspace does to a waiting accent, or with AltGr, differs between programs.
        if (composer.IsWaiting || HeldKeys.IsAltGr()) return Forget();

        matcher.DeleteBackward(now);
        return null;
    }

    /// <summary>Drops everything typed so far. Returns no match, for the callers that end with it.</summary>
    private KeywordMatch? Forget()
    {
        matcher.Reset();
        composer.Reset();
        return null;
    }
}
