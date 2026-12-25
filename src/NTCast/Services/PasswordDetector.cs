using System.Runtime.InteropServices;

namespace NTCast.Services;

/// <summary>Says whether typing is going into a password box. When it cannot tell, the answer is yes.</summary>
internal static unsafe class PasswordDetector
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromMilliseconds(300);

    /// <summary>Asks UI Automation, the only way browsers and modern apps report password boxes. Too slow for every key.</summary>
    public static bool IsPasswordFocused()
    {
        var question = Task.Run(AskUiAutomation);
        try
        {
            // A late question is abandoned, not cancelled, so it still releases its own objects when it ends.
            return !question.Wait(TimeLimit) || question.Result;
        }
        catch (AggregateException e)
        {
            Log.Write(e.InnerException ?? e);
            return true;
        }
    }

    /// <summary>A cheap check for classic Windows password boxes, safe to make from the keyboard hook.</summary>
    public static bool IsClassicPasswordBox(nint window)
    {
        const int longestClassName = 16, windowStyle = -16, passwordStyle = 0x20;

        var name = stackalloc char[longestClassName];
        var length = Native.GetClassNameW(window, name, longestClassName);
        if (!new ReadOnlySpan<char>(name, length).Equals("Edit", StringComparison.OrdinalIgnoreCase)) return false;

        return (Native.GetWindowLongPtrW(window, windowStyle) & passwordStyle) != 0;
    }

    private static bool AskUiAutomation()
    {
        var type = new Guid("ff48dba4-60ef-4201-aa87-54103eef594e");
        var id = new Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee");
        if (Native.CoCreateInstance(type, 0, 1, id, out var automation) != 0) return true;

        try { return IsFocusedElementPassword(automation); }
        finally { Marshal.Release(automation); }
    }

    private static bool IsFocusedElementPassword(nint automation)
    {
        // Method numbers in the COM tables of IUIAutomation and IUIAutomationElement.
        const int getFocusedElement = 8, getCurrentIsPassword = 35;

        nint element = 0;
        var getFocused = (delegate* unmanaged<nint, nint*, int>)(*(nint**)automation)[getFocusedElement];
        if (getFocused(automation, &element) != 0 || element == 0) return true;

        try
        {
            var isPassword = 0;
            var getIsPassword = (delegate* unmanaged<nint, int*, int>)(*(nint**)element)[getCurrentIsPassword];
            return getIsPassword(element, &isPassword) != 0 || isPassword != 0;
        }
        finally { Marshal.Release(element); }
    }
}
