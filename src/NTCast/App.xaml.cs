using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using NTCast.Core.Clipboard;
using NTCast.Core.Snippets;
using NTCast.Services;
using NTCast.Views;

namespace NTCast;

public partial class App : Application
{
    private static App? current;
    private DispatcherQueue queue = null!;
    private MessageWindow messages = null!;
    private ClipboardRecorder clipboard = null!;
    private KeywordListener listener = null!;
    private PaletteModel model = null!;
    private PaletteWindow palette = null!;

    public static string IconPath { get; } = Path.Combine(AppContext.BaseDirectory, "Assets", "NTCast.ico");

    public App()
    {
        InitializeComponent();
        current = this;
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
        UnhandledException += (_, e) => { Log.Write(e.Exception); e.Handled = true; };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        queue = DispatcherQueue.GetForCurrentThread();
        Storage.Save(Settings.FileName, Settings); // Written out so that it can be found.
        messages = new MessageWindow();
        SystemClipboard.Owner = messages.Handle;
        clipboard = new ClipboardRecorder(ApplyLimits);
        messages.ClipboardChanged += clipboard.OnClipboardChanged;
        // Before the palette exists, so it hears of a change only after the change has been applied.
        SettingsChanged += ApplySettings;
        listener = new KeywordListener((match, window) => queue.TryEnqueue(() => ExpandKeyword(match, window)));
        model = new PaletteModel(new AppIndex(), clipboard, listener);
        model.Refresh();
        palette = new PaletteWindow(model);

        RegisterFirstFreeHotkey();
        ShowTray();
        RaiseSettingsChanged();
        Program.ListenForLaunches(() => queue.TryEnqueue(palette.ShowRoot));
        if (!Environment.GetCommandLineArgs().Contains("--background")) palette.ShowRoot();
    }

    private void RegisterFirstFreeHotkey()
    {
        string[] choices = [Settings.Hotkey, "Ctrl+Alt+Space", "Ctrl+Shift+Space"];
        choices.Select(Hotkey.Parse).OfType<Hotkey>().FirstOrDefault(messages.RegisterHotkey);
        messages.HotkeyPressed += palette.Toggle;
    }

    private void ShowTray()
    {
        messages.TrayClicked += palette.ShowRoot;
        messages.TrayMenu = () =>
        [
            ("Open NTCast", false, palette.ShowRoot),
            ("Clipboard History", false, palette.ShowClipboard),
            ("Snippets", false, palette.ShowSnippets),
            ("Record Clipboard History", Settings.ClipboardHistory, ToggleHistory),
            ("Start with Windows", StartupSetting.IsOn, ToggleStartup),
            ("Settings", false, ShowSettings),
            ("Quit NTCast", false, Quit),
        ];
        messages.ShowTray(IconPath);
    }

    private void ApplySettings()
    {
        clipboard.IsEnabled = Settings.ClipboardHistory;
        // Takes effect at the next copy or opening, so a mistyped limit can still be corrected.
        ApplyLimits(clipboard.History);
    }

    private static void ApplyLimits(ClipboardHistory history)
    {
        history.MaximumAge = TimeSpan.FromDays(Settings.HistoryDays);
        history.MaximumItems = Settings.HistoryItems;
    }

    private static void ToggleHistory() => Change(Settings with { ClipboardHistory = !Settings.ClipboardHistory });

    private static void ToggleStartup() => SetStartWithWindows(!StartupSetting.IsOn);

    private async void ExpandKeyword(KeywordMatch match, nint window)
    {
        try
        {
            // The last letter reaches the other program only after the hook has returned.
            await Task.Delay(30);
            if (model.FindSnippet(match.SnippetId) is not { } snippet || Native.GetForegroundWindow() != window) return;
            if (await Task.Run(PasswordDetector.IsPasswordFocused)) return;
            await palette.Expand(snippet, match.DeletionCount, () => KeywordExpansionGuard.MayExpand(listener, match, window));
        }
        catch (Exception e) { Log.Write(e); }
    }

    public static void ShowSettings()
    {
        if (current is not { } app) return;
        // Queued, so that no window is built while the tray menu's message is still being handled.
        app.queue.TryEnqueue(() => SettingsWindow.Open(app.messages));
    }

    public static void Quit()
    {
        current?.messages.HideTray();
        current?.clipboard.Flush();
        Environment.Exit(0);
    }
}
