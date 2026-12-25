using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NTCast.Services;
using Windows.System;
using Windows.UI.Core;

namespace NTCast.Views;

/// <summary>Shows the shortcut in use. Press the button, then the new combination, and it applies at once.</summary>
public sealed partial class ShortcutRecorder : UserControl
{
    private MessageWindow messages = null!;
    private bool isRecording;

    public ShortcutRecorder() => InitializeComponent();

    internal void Attach(MessageWindow window)
    {
        messages = window;
        ShowActiveShortcut();
        Say(FallbackNotice());
    }

    /// <summary>Ends a recording without changing anything. Safe to call at any time.</summary>
    internal void Cancel()
    {
        if (isRecording) Finish("Shortcut not changed.");
    }

    // Recording

    private void Start()
    {
        isRecording = true;
        // The current shortcut never reaches the button as a key, so it arrives this way.
        messages.HotkeyCapture = () => Apply(messages.ActiveHotkey!);
        RecordButton.Content = "Press the new shortcut";
        AutomationProperties.SetName(RecordButton, "Recording. Press the new shortcut, or Escape to cancel.");
        RecordButton.Focus(FocusState.Programmatic);
        Say("Press the new shortcut, or Esc to cancel.");
    }

    private void Finish(string message)
    {
        isRecording = false;
        messages.HotkeyCapture = null;
        ShowActiveShortcut();
        Say(message);
    }

    private void Apply(Hotkey hotkey)
    {
        if (!messages.RegisterHotkey(hotkey))
        {
            var kept = messages.ActiveHotkey is { } active ? $" NTCast is still using {active.Name}." : "";
            Finish($"{hotkey.Name} is taken.{kept}");
            return;
        }
        App.Change(App.Settings with { Hotkey = hotkey.Name });
        Finish($"The shortcut is now {hotkey.Name}.");
    }

    // Input

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (isRecording) Cancel();
        else Start();
    }

    private void OnLostFocus(object sender, RoutedEventArgs e) => Cancel();

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (!isRecording) return;
        var modifiers = HeldModifiers();
        // Tab still moves on, so the keyboard is never trapped here.
        if (e.Key == VirtualKey.Tab && (modifiers & ~Hotkey.Shift) == 0) return;

        e.Handled = true;
        if (e.KeyStatus.WasKeyDown) return; // A held key, such as the Enter that started this.

        if (e.Key == VirtualKey.Escape) Cancel();
        else if (!IsModifier(e.Key)) Capture(modifiers, (uint)e.Key);
    }

    private void Capture(uint modifiers, uint key)
    {
        if (Refusal(modifiers, key) is { } reason) Say(reason);
        else Apply(Hotkey.From(modifiers, key));
    }

    private static string? Refusal(uint modifiers, uint key)
    {
        if (Hotkey.KeyName(key) is null) return "Use a letter, a number, Space or F1 to F24, or press Esc.";
        if (modifiers == 0) return "Add Ctrl, Alt, Shift or Win. A key on its own cannot be the shortcut.";
        if (modifiers == Hotkey.Shift && !Hotkey.IsFunctionKey(key)) return "Shift alone would get in the way of typing. Add Ctrl, Alt or Win.";
        return null;
    }

    private static uint HeldModifiers()
    {
        uint modifiers = 0;
        if (IsDown(VirtualKey.Menu)) modifiers |= Hotkey.Alt;
        if (IsDown(VirtualKey.Control)) modifiers |= Hotkey.Control;
        if (IsDown(VirtualKey.Shift)) modifiers |= Hotkey.Shift;
        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows)) modifiers |= Hotkey.Win;
        return modifiers;
    }

    private static bool IsDown(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static bool IsModifier(VirtualKey key) => key is
        VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or
        VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl or
        VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu or
        VirtualKey.LeftWindows or VirtualKey.RightWindows;

    // Display

    private void ShowActiveShortcut()
    {
        var name = messages.ActiveHotkey?.Name ?? "None";
        RecordButton.Content = name;
        AutomationProperties.SetName(RecordButton, $"Shortcut: {name}. Press to change it.");
    }

    /// <summary>Explains why the shortcut in use is not the one in the settings.</summary>
    private string FallbackNotice()
    {
        if (messages.ActiveHotkey is not { } active) return "Every shortcut NTCast tried is taken. Choose another one.";
        var preferred = Hotkey.Parse(App.Settings.Hotkey);
        if (preferred is not null && preferred.HasSameKeys(active)) return "";
        return $"{App.Settings.Hotkey} is not available, so NTCast is using {active.Name}.";
    }

    private void Say(string text)
    {
        Message.Text = text;
        Message.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        // Screen readers announce a live region only when told that it changed.
        FrameworkElementAutomationPeer.CreatePeerForElement(Message)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
