namespace NTCast.Services;

/// <summary>
/// Says whether a window's input method is composing Chinese, Japanese or Korean, where the keys pressed
/// are not the characters on screen. This sends messages to the other program, so never call it from a hook.
/// </summary>
internal static class ImeDetector
{
    private const nuint GetConversionMode = 0x0001, GetOpenStatus = 0x0005;
    private const nint NativeScriptMode = 0x0001;
    private const uint TimeLimitMilliseconds = 100;

    public static bool IsComposingNativeScript(nint window)
    {
        var thread = Native.GetWindowThreadProcessId(window, out _);
        var inputMethod = Native.ImmGetDefaultIMEWnd(FocusedControl.Of(window, thread));
        if (inputMethod == 0) return false;

        // No answer counts as yes: better not to expand than to delete the wrong text.
        if (Ask(inputMethod, GetOpenStatus) is not { } open) return true;
        if (open == 0) return false;

        if (Ask(inputMethod, GetConversionMode) is not { } mode) return true;
        return (mode & NativeScriptMode) != 0;
    }

    private static nint? Ask(nint inputMethod, nuint question)
    {
        var sent = Native.SendMessageTimeoutW(inputMethod, Native.WM_IME_CONTROL, question, 0,
            Native.SMTO_ABORTIFHUNG, TimeLimitMilliseconds, out var answer);
        return sent == 0 ? null : answer;
    }
}
