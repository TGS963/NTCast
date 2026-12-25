using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using NTCast.Core.Snippets;
using NTCast.Services;
using Windows.Graphics;

namespace NTCast.Views;

/// <summary>The palette: a search box over a list. This file shows and hides it; each page is a file in Pages.</summary>
public sealed partial class PaletteWindow : Window
{
    private const int PaletteWidth = 750, PaletteHeight = 475;
    private readonly PaletteModel model;
    private readonly nint handle;

    /// <summary>The window to return to, which receives anything pasted.</summary>
    internal nint Target { get; private set; }

    internal PaletteWindow(PaletteModel model)
    {
        this.model = model;
        InitializeComponent();
        handle = WinRT.Interop.WindowNative.GetWindowHandle(this);
        AppWindow.SetIcon(App.IconPath);
        AppWindow.IsShownInSwitchers = false;
        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        (presenter.IsResizable, presenter.IsMaximizable, presenter.IsMinimizable) = (false, false, false);
        presenter.SetBorderAndTitleBar(true, false);
        AppWindow.SetPresenter(presenter);
        _ = Native.DwmSetWindowAttribute(handle, 33, 2, sizeof(int)); // Rounded corners.
        Activated += (_, e) => { if (e.WindowActivationState == WindowActivationState.Deactivated) OnDeactivated(); };
        AppWindow.Closing += (_, e) => { e.Cancel = true; Dismiss(); };
        App.SettingsChanged += () => Root.RequestedTheme = App.Theme;
        model.Changed += () => DispatcherQueue.TryEnqueue(() => { if (AppWindow.IsVisible) Refresh(keepSelection: true); });
    }

    internal void Toggle()
    {
        if (AppWindow.IsVisible && Native.GetForegroundWindow() == handle) Dismiss();
        else ShowRoot();
    }

    internal void ShowRoot() { Present(); Open(Page.Root); }
    internal void ShowClipboard() { Present(); Open(Page.Clipboard); }
    internal void ShowSnippets() { Present(); Open(Page.Snippets); }

    private void Present()
    {
        var front = Native.GetForegroundWindow();
        if (front != handle) Target = front;
        model.Refresh();
        Native.GetCursorPos(out var cursor);
        var area = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest).WorkArea;
        // Moving first lets the window take on that monitor's scale before it is sized.
        AppWindow.Move(new PointInt32(area.X + area.Width / 3, area.Y + area.Height / 5));
        var scale = Native.GetDpiForWindow(handle) / 96.0;
        int width = Math.Min((int)(PaletteWidth * scale), area.Width), height = Math.Min((int)(PaletteHeight * scale), area.Height);
        AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 4, width, height));
        Activate();
        TextInjector.TakeForeground(handle);
    }

    internal void Dismiss()
    {
        dialog?.Hide(); // Closing the palette cancels its question.
        AppWindow.Hide();
        prompt = null;
    }

    /// <summary>Clicking away closes the palette, except while a snippet is being written.</summary>
    private void OnDeactivated()
    {
        if (page != Page.Editor && !IsDialogOpen) Dismiss();
    }
}
