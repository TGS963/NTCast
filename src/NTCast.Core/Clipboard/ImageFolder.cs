namespace NTCast.Core.Clipboard;

/// <summary>The folder of stored images, one file for each image clip.</summary>
public sealed class ImageFolder(string folder)
{
    public static string FileName(string id) => id + ".dat";

    public bool Has(string id) => File.Exists(PathOf(id));

    /// <returns>Zero when the file is missing.</returns>
    public long SizeOf(string id) => Has(id) ? new FileInfo(PathOf(id)).Length : 0;

    public void Delete(string id)
    {
        if (Has(id)) File.Delete(PathOf(id));
    }

    /// <summary>Removes files that no clip refers to, such as those left by a crash.</summary>
    public void DeleteUnused(IEnumerable<Clip> clips, Action<Exception> report)
    {
        if (!Directory.Exists(folder)) return;
        var used = clips.Select(c => c.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var path in Directory.GetFiles(folder))
        {
            // Up to the first dot, which also covers a half-written "id.dat.new".
            if (used.Contains(Path.GetFileName(path).Split('.')[0])) continue;
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { report(e); }
        }
    }

    private string PathOf(string id) => Path.Combine(folder, FileName(id));
}
