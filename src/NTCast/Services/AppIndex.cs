using System.Collections.Concurrent;
using System.Diagnostics;
using NTCast.Core.Search;

namespace NTCast.Services;

internal sealed record InstalledApp(string Name, string Id, SearchProfile Profile)
{
    public string ShellPath => @"shell:AppsFolder\" + Id;
}

internal sealed record Pixels(int Width, int Height, byte[] Bgra);

/// <summary>Desktop and Store apps, read from the same folder the Start menu shows.</summary>
internal sealed unsafe class AppIndex
{
    private static readonly TimeSpan Freshness = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, Task<Pixels?>> icons = new();
    private DateTime readAt;
    private int reading;

    public IReadOnlyList<InstalledApp> Apps { get; private set; } = [];
    public event Action? Changed;

    public void Refresh()
    {
        if (DateTime.UtcNow - readAt < Freshness || Interlocked.Exchange(ref reading, 1) == 1) return;
        // The shell's folder objects need a single-threaded apartment.
        var thread = new Thread(() =>
        {
            try
            {
                var found = Read();
                var changed = !found.Select(a => (a.Id, a.Name)).SequenceEqual(Apps.Select(a => (a.Id, a.Name)));
                readAt = DateTime.UtcNow;
                if (!changed) return;
                Apps = found;
                Changed?.Invoke();
            }
            catch (Exception e) { Log.Write(e); }
            finally { reading = 0; }
        }) { IsBackground = true, Name = "App index" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private static List<InstalledApp> Read()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        var apps = new Dictionary<string, InstalledApp>();
        foreach (var item in shell.NameSpace("shell:AppsFolder").Items())
        {
            string name = item.Name, id = item.Path;
            // Start menu folders also hold web links, manuals and uninstallers.
            if (id.Contains("://") || name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(id).ToLowerInvariant() is ".url" or ".txt" or ".chm" or ".html" or ".htm" or ".pdf" or ".rtf") continue;
            var program = id.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? new[] { Path.GetFileNameWithoutExtension(id) } : null;
            apps.TryAdd(id, new InstalledApp(name, id, new SearchProfile(name, keywords: program)));
        }
        return [.. apps.Values.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public static void Launch(InstalledApp app, bool asAdministrator)
    {
        var start = new ProcessStartInfo(app.ShellPath) { UseShellExecute = true };
        if (asAdministrator) start.Verb = "runas";
        Process.Start(start)?.Dispose();
    }

    public Task<Pixels?> Icon(InstalledApp app) => icons.GetOrAdd(app.Id, _ => Task.Run(() => ReadIcon(app.ShellPath, 64)));

    /// <summary>A program's own icon, loaded once however many windows it has.</summary>
    public Task<Pixels?> FileIcon(string path) => icons.GetOrAdd(path, _ => Task.Run(() => ReadIcon(path, 64)));

    private static Pixels? ReadIcon(string path, int size)
    {
        if (Native.SHCreateItemFromParsingName(path, 0, typeof(Native.IShellItemImageFactory).GUID, out var factory) != 0) return null;
        if (factory.GetImage(new Native.Size { Width = size, Height = size }, 4, out var bitmap) != 0) return null;
        var dc = Native.GetDC(0);
        try
        {
            // BITMAPINFOHEADER asking for top-down 32-bit rows.
            var header = stackalloc int[12];
            (header[0], header[1], header[2], header[3]) = (40, size, -size, 1 | (32 << 16));
            var pixels = new byte[size * size * 4];
            fixed (byte* p = pixels)
                if (Native.GetDIBits(dc, bitmap, 0, (uint)size, p, header, 0) == 0) return null;
            return new Pixels(size, size, pixels);
        }
        finally
        {
            _ = Native.ReleaseDC(0, dc);
            _ = Native.DeleteObject(bitmap);
        }
    }
}
