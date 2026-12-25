using Microsoft.Win32;

namespace NTCast.Services;

/// <summary>Whether Windows starts NTCast at sign-in.</summary>
internal static class StartupSetting
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ValueName = "NTCast";

    public static bool IsOn => IsListed() && !IsDisabledInTaskManager();

    public static void Set(bool isOn)
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        if (!isOn)
        {
            run.DeleteValue(ValueName, throwOnMissingValue: false);
            return;
        }
        run.SetValue(ValueName, $"\"{Environment.ProcessPath}\" --background");
        ForgetTaskManagerChoice();
    }

    private static bool IsListed()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        return run?.GetValue(ValueName) is string;
    }

    /// <summary>Task Manager leaves the Run value in place and records an odd first byte here.</summary>
    private static bool IsDisabledInTaskManager()
    {
        using var approval = Registry.CurrentUser.OpenSubKey(ApprovalKey);
        return approval?.GetValue(ValueName) is byte[] { Length: > 0 } state && (state[0] & 1) == 1;
    }

    private static void ForgetTaskManagerChoice()
    {
        using var approval = Registry.CurrentUser.OpenSubKey(ApprovalKey, writable: true);
        approval?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
