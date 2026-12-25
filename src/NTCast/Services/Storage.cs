using System.Security.Cryptography;
using System.Text.Json;

namespace NTCast.Services;

internal static class Log
{
    private static readonly Lock Gate = new();

    /// <summary>Records failures only, never what was typed, copied or searched.</summary>
    public static void Write(Exception error)
    {
        try
        {
            lock (Gate) File.AppendAllText(Storage.PathOf("errors.log"), $"{DateTime.Now:s} {error.GetType().Name} 0x{error.HResult:X8}\n{error.StackTrace}\n");
        }
        catch (IOException) { }
    }
}

/// <summary>NTCast's files. Writes replace a file whole, and an unreadable file is set aside instead of overwritten.</summary>
internal static class Storage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private static readonly Lock Gate = new();

    public static string Folder { get; } = Directory.CreateDirectory(Environment.GetEnvironmentVariable("NTCAST_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTCast")).FullName;

    public static string PathOf(string name) => Path.Combine(Folder, name);

    public static void OpenFolder() => System.Diagnostics.Process.Start("explorer.exe", [Folder]);

    public static T? Load<T>(string name, bool encrypted = false) where T : class
    {
        if (!File.Exists(PathOf(name))) return null;
        try { return ReadWhenFree<T>(name, encrypted); }
        catch (Exception e) when (e is JsonException or CryptographicException)
        {
            Log.Write(e);
            SetAside(name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
            LeaveAlone(name);
        }
        return null;
    }

    /// <summary>Another program, such as a virus scanner, may hold the file for a moment.</summary>
    private static T ReadWhenFree<T>(string name, bool encrypted)
    {
        const int attempts = 20, pauseMilliseconds = 100;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var bytes = encrypted ? ReadProtected(name)! : File.ReadAllBytes(PathOf(name));
                return JsonSerializer.Deserialize<T>(bytes) ?? throw new JsonException();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < attempts)
            {
                Thread.Sleep(pauseMilliseconds);
            }
        }
    }

    private static void SetAside(string name)
    {
        var path = PathOf(name);
        try { File.Move(path, $"{path}.unreadable-{DateTime.Now:yyyyMMddHHmmss}", overwrite: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
            LeaveAlone(name);
        }
    }

    // Files that exist but could not be read or moved. Writing over one would lose what it holds.
    private static readonly HashSet<string> Untouchable = [];

    private static void LeaveAlone(string name)
    {
        lock (Gate) Untouchable.Add(name);
    }

    public static void Save<T>(string name, T value, bool encrypted = false)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        if (encrypted) WriteProtected(name, bytes);
        else Replace(name, bytes);
    }

    public static byte[]? ReadProtected(string name) =>
        File.Exists(PathOf(name)) ? ProtectedData.Unprotect(File.ReadAllBytes(PathOf(name)), null, DataProtectionScope.CurrentUser) : null;

    /// <summary>Encrypts with a key only this Windows account can use.</summary>
    public static void WriteProtected(string name, byte[] bytes) => Replace(name, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));

    private static void Replace(string name, byte[] bytes)
    {
        lock (Gate)
        {
            if (Untouchable.Contains(name)) return;
            var path = PathOf(name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var file = new FileStream(path + ".new", FileMode.Create, FileAccess.Write))
            {
                file.Write(bytes);
                // On the disk before the rename, so a power cut cannot leave an empty file.
                file.Flush(flushToDisk: true);
            }
            File.Move(path + ".new", path, overwrite: true);
        }
    }
}
