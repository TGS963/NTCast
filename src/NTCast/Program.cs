using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace NTCast;

public static class Program
{
    private static EventWaitHandle? launched;

    [STAThread]
    private static void Main()
    {
        launched = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\NTCast.Launched", out var isFirst);
        if (!isFirst)
        {
            // Already running, so that copy opens its palette.
            launched.Set();
            return;
        }
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(parameters =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
    }

    public static void ListenForLaunches(Action opened) =>
        new Thread(() => { while (launched!.WaitOne()) opened(); }) { IsBackground = true, Name = "Second launch" }.Start();
}
