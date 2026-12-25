using NTCast.Core.Snippets;

namespace NTCast.Services;

/// <summary>Decides, at the last moment, whether a typed keyword may still be replaced.</summary>
internal static class KeywordExpansionGuard
{
    /// <summary>Call on the UI thread, right before the first backspace.</summary>
    public static async Task<bool> MayExpand(KeywordListener listener, KeywordMatch match, nint window)
    {
        // Both questions can be slow, so they are asked off the UI thread.
        var unsuitable = await Task.Run(() => ImeDetector.IsComposingNativeScript(window) || PasswordDetector.IsPasswordFocused());
        if (unsuitable) return false;

        // Checked last, so that anything the user did during the slow questions counts.
        return Native.GetForegroundWindow() == window && listener.Activity == match.Activity;
    }
}
