using Microsoft.UI.Xaml;
using NTCast.Services;

namespace NTCast;

/// <summary>The settings in use, shared by the tray, the settings window and the palette.</summary>
public partial class App
{
    /// <summary>Raised on the UI thread after any setting changes, "Start with Windows" included.</summary>
    public static event Action? SettingsChanged;

    internal static Settings Settings { get; private set; } = Storage.Load<Settings>(Settings.FileName) ?? new();

    public static ElementTheme Theme => Settings.Appearance switch
    {
        Settings.LightAppearance => ElementTheme.Light,
        Settings.DarkAppearance => ElementTheme.Dark,
        _ => ElementTheme.Default,
    };

    /// <summary>Saves at once, then tells whoever is listening.</summary>
    internal static void Change(Settings changed)
    {
        if (changed == Settings) return;
        Storage.Save(Settings.FileName, changed);
        Settings = changed;
        RaiseSettingsChanged();
    }

    internal static void SetStartWithWindows(bool isOn)
    {
        StartupSetting.Set(isOn);
        RaiseSettingsChanged();
    }

    private static void RaiseSettingsChanged() => SettingsChanged?.Invoke();
}
