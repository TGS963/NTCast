using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NTCast.Services;
using Windows.Graphics;

namespace NTCast.Views;

/// <summary>The settings window. There is at most one, and every change in it is saved at once.</summary>
public sealed partial class SettingsWindow : Window
{
    private const int InitialWidth = 560, InitialHeight = 800;
    private static SettingsWindow? open;

    internal static void Open(MessageWindow messages)
    {
        open ??= new SettingsWindow(messages);
        open.BringForward();
    }

    private SettingsWindow(MessageWindow messages)
    {
        InitializeComponent();
        AppWindow.SetIcon(App.IconPath);
        ResizeToFit();
        SetLimits();
        VersionText.Text = $"NTCast {typeof(App).Assembly.GetName().Version?.ToString(3)}";
        Recorder.Attach(messages);
        ShowCurrentValues();

        App.SettingsChanged += ShowCurrentValues;
        Activated += OnActivated;
        Closed += OnClosed;
    }

    // Window

    private void BringForward()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter) presenter.Restore();
        Activate();
        TextInjector.TakeForeground(WinRT.Interop.WindowNative.GetWindowHandle(this));
    }

    private void ResizeToFit()
    {
        var scale = Native.GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var width = Math.Min((int)(InitialWidth * scale), area.Width);
        var height = Math.Min((int)(InitialHeight * scale), area.Height);
        AppWindow.Resize(new SizeInt32(width, height));
    }

    private void OnActivated(object sender, WindowActivatedEventArgs e)
    {
        if (e.WindowActivationState == WindowActivationState.Deactivated) Recorder.Cancel();
        // Task Manager may have changed "Start with Windows" while the window was in the background.
        else ShowCurrentValues();
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        Recorder.Cancel();
        App.SettingsChanged -= ShowCurrentValues;
        open = null;
    }

    // Values

    private void SetLimits()
    {
        DaysBox.Minimum = Settings.MinimumHistoryDays;
        DaysBox.Maximum = Settings.MaximumHistoryDays;
        ItemsBox.Minimum = Settings.MinimumHistoryItems;
        ItemsBox.Maximum = Settings.MaximumHistoryItems;
    }

    /// <summary>Setting a control raises its change event, which then finds nothing to change.</summary>
    private void ShowCurrentValues()
    {
        var settings = App.Settings;
        StartupToggle.IsOn = StartupSetting.IsOn;
        HistoryToggle.IsOn = settings.ClipboardHistory;
        DaysBox.Value = settings.HistoryDays;
        ItemsBox.Value = settings.HistoryItems;
        AppearanceBox.SelectedIndex = Settings.Appearances.ToList().IndexOf(settings.Appearance);
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        Root.RequestedTheme = App.Theme;
        AppWindow.TitleBar.PreferredTheme = App.Theme switch
        {
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
    }

    // Changes

    private void OnStartupToggled(object sender, RoutedEventArgs e)
    {
        if (StartupToggle.IsOn != StartupSetting.IsOn) App.SetStartWithWindows(StartupToggle.IsOn);
    }

    private void OnHistoryToggled(object sender, RoutedEventArgs e) =>
        App.Change(App.Settings with { ClipboardHistory = HistoryToggle.IsOn });

    private void OnAppearanceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AppearanceBox.SelectedIndex < 0) return;
        App.Change(App.Settings with { Appearance = Settings.Appearances[AppearanceBox.SelectedIndex] });
    }

    private void OnDaysChanged(NumberBox box, NumberBoxValueChangedEventArgs e)
    {
        if (!double.IsNaN(e.NewValue)) App.Change(App.Settings with { HistoryDays = (int)Math.Round(e.NewValue) });
        box.Value = App.Settings.HistoryDays; // An emptied or fractional entry snaps back.
    }

    private void OnItemsChanged(NumberBox box, NumberBoxValueChangedEventArgs e)
    {
        if (!double.IsNaN(e.NewValue)) App.Change(App.Settings with { HistoryItems = (int)Math.Round(e.NewValue) });
        box.Value = App.Settings.HistoryItems;
    }

    private void OnOpenDataFolder(object sender, RoutedEventArgs e) => Storage.OpenFolder();
}
