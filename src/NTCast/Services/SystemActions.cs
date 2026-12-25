using System.ComponentModel;
using System.Diagnostics;
using Windows.System;

namespace NTCast.Services;

/// <summary>Locks, sleeps, restarts and the like. Each throws if Windows refuses, and none force-closes a program.</summary>
internal static class SystemActions
{
    public static Task Lock()
    {
        if (!Native.LockWorkStation()) throw new Win32Exception();
        return Task.CompletedTask;
    }

    /// <summary>The call only returns once the computer wakes, so it runs aside.</summary>
    public static Task Sleep() => Task.Run(() =>
    {
        if (!Native.SetSuspendState(0, 0, 0)) throw new Win32Exception();
    });

    // With no delay and no /f, Windows lets programs with unsaved work hold these up.
    public static Task SignOut() => RunShutdownTool("/l");
    public static Task Restart() => RunShutdownTool("/r", "/t", "0");
    public static Task ShutDown() => RunShutdownTool("/s", "/t", "0");

    /// <summary>The shell wants a single-threaded apartment, and emptying a full bin takes a while.</summary>
    public static Task EmptyRecycleBin()
    {
        var done = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            var result = Native.SHEmptyRecycleBinW(0, null, Native.SHERB_NOCONFIRMATION);
            const int alreadyEmpty = unchecked((int)0x8000FFFF), cancelled = unchecked((int)0x800704C7);
            if (result is 0 or alreadyEmpty or cancelled) done.SetResult();
            else done.SetException(new Win32Exception(result));
        }) { IsBackground = true, Name = "Recycle bin" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    /// <summary>Opens a page of Windows Settings, such as "display".</summary>
    public static async Task OpenSettingsPage(string page)
    {
        if (!await Launcher.LaunchUriAsync(new Uri("ms-settings:" + page))) throw new Win32Exception();
    }

    private static async Task RunShutdownTool(params string[] arguments)
    {
        var path = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
        using var tool = Process.Start(new ProcessStartInfo(path, arguments) { CreateNoWindow = true })!;
        await tool.WaitForExitAsync();
        if (tool.ExitCode != 0) throw new Win32Exception(tool.ExitCode);
    }
}
