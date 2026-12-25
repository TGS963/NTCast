using NTCast.Services;

namespace NTCast.Views;

/// <summary>Commands for Windows itself. These only appear when searched for.</summary>
internal static class SystemCommands
{
    private const string UnsavedWork = "Programs with unsaved work can hold this up.";

    public static readonly Command[] All =
    [
        new("lock", "Lock", "\uE72E", ["lock screen", "secure"]) { Perform = SystemActions.Lock },
        new("sleep", "Sleep", "\uE708", ["suspend", "standby"]) { Perform = SystemActions.Sleep },
        new("sign-out", "Sign Out", "\uF3B1", ["log out", "log off", "logout", "logoff"])
        {
            Perform = SystemActions.SignOut, AskFirst = new("Sign out of Windows?", UnsavedWork, "Sign out"),
        },
        new("restart", "Restart", "\uE777", ["reboot"])
        {
            Perform = SystemActions.Restart, AskFirst = new("Restart the computer?", UnsavedWork, "Restart"),
        },
        new("shut-down", "Shut Down", "\uE7E8", ["shutdown", "power off", "turn off"])
        {
            Perform = SystemActions.ShutDown, AskFirst = new("Shut down the computer?", UnsavedWork, "Shut down"),
        },
        new("empty-bin", "Empty Recycle Bin", "\uE74D", ["trash", "delete"])
        {
            Perform = SystemActions.EmptyRecycleBin,
            AskFirst = new("Empty the Recycle Bin?", "Everything in it is deleted for good. This cannot be undone.", "Empty"),
        },
        SettingsPage("display", "Display Settings", "\uE7F4", ["screen", "monitor", "resolution", "brightness", "scale"]),
        SettingsPage("sound", "Sound Settings", "\uE767", ["audio", "volume", "speakers", "microphone"]),
        SettingsPage("bluetooth", "Bluetooth Settings", "\uE702", ["devices", "headphones", "pair"]),
        SettingsPage("network-status", "Network Settings", "\uE968", ["wifi", "wi-fi", "internet", "ethernet"]),
        SettingsPage("windowsupdate", "Windows Update", "\uE895", ["updates", "patches"]),
    ];

    private static Command SettingsPage(string page, string title, string glyph, string[] keywords) =>
        new("settings-" + page, title, glyph, keywords) { Perform = () => SystemActions.OpenSettingsPage(page) };
}
