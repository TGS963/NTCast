using System.Runtime.InteropServices;
using NTCast.Core.Snippets;

namespace NTCast.Services;

/// <summary>
/// Watches typing for snippet keywords, and only while a snippet has one. Keys go into a short buffer in memory
/// that is never stored, logged or sent, and is cleared on focus changes, clicks, shortcuts and pauses.
/// This class holds the hooks and their thread.
/// </summary>
internal sealed unsafe class KeywordListener
{
    private const int KeyboardLowLevel = 13, MouseLowLevel = 14;

    private readonly KeywordTracker tracker;
    private readonly Native.HookProc keyboardProc, mouseProc; // Held so the garbage collector leaves the callbacks alone.
#if DEBUG
    private readonly bool acceptInjected = Environment.GetEnvironmentVariable("NTCAST_TEST_INPUT") == "1";
#else
    private const bool acceptInjected = false;
#endif
    private Thread? thread;
    private uint threadId;

    public KeywordListener(Action<KeywordMatch, nint> matched)
    {
        tracker = new KeywordTracker(matched);
        (keyboardProc, mouseProc) = (OnKeyboard, OnMouse);
    }

    /// <summary>The count of key and mouse button presses. A match carries the count at the moment it was made.</summary>
    public int Activity => tracker.Activity;

    public void Update(IReadOnlyList<Snippet> snippets)
    {
        tracker.Update(snippets);
        if (tracker.HasKeywords && thread is null) Start();
        else if (!tracker.HasKeywords && thread is not null) Stop();
    }

    private void Start()
    {
        var ready = new ManualResetEventSlim();
        // Its own thread: Windows drops a hook that is slow to answer, and the UI can be.
        thread = new Thread(() => Listen(ready)) { IsBackground = true, Name = "Snippet keywords" };
        thread.Start();
        ready.Wait();
    }

    private void Stop()
    {
        Native.PostThreadMessageW(threadId, Native.WM_QUIT, 0, 0);
        thread!.Join(1000);
        thread = null;
    }

    private void Listen(ManualResetEventSlim ready)
    {
        threadId = Native.GetCurrentThreadId();
        // A thread can be told to quit only once it has a message queue, which looking for a message creates.
        Native.PeekMessageW(out _, 0, 0, 0, 0);
        var keyboard = Install(KeyboardLowLevel, keyboardProc);
        var mouse = Install(MouseLowLevel, mouseProc);
        ready.Set();

        while (Native.GetMessageW(out _, 0, 0, 0) > 0) { }

        Native.UnhookWindowsHookEx(keyboard);
        Native.UnhookWindowsHookEx(mouse);
    }

    private static nint Install(int kind, Native.HookProc callback)
    {
        var hook = Native.SetWindowsHookExW(kind, callback, Native.GetModuleHandleW(null), 0);
        if (hook == 0) Log.Write(new COMException("Hook not installed", Marshal.GetHRForLastWin32Error()));
        return hook;
    }

    private nint OnKeyboard(int code, nuint w, nint l)
    {
        const uint injected = 0x10; // Typed by a program, NTCast included.

        if (code == 0 && (uint)w is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN)
        {
            var key = (Native.KeyboardHook*)l;
            try
            {
                if ((key->Flags & injected) == 0 || acceptInjected) tracker.KeyDown(key);
            }
            catch (Exception e) { Log.Write(e); }
        }
        return Native.CallNextHookEx(0, code, w, l);
    }

    private nint OnMouse(int code, nuint w, nint l)
    {
        if (code == 0 && (uint)w is Native.WM_LBUTTONDOWN or Native.WM_RBUTTONDOWN or Native.WM_MBUTTONDOWN or Native.WM_XBUTTONDOWN)
        {
            try { tracker.MouseDown(); }
            catch (Exception e) { Log.Write(e); }
        }
        return Native.CallNextHookEx(0, code, w, l);
    }
}
