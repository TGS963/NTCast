namespace NTCast.Services;

/// <summary>The apps the user has taken out of results, kept in hidden.json.</summary>
internal sealed class HiddenApps
{
    private const string FileName = "hidden.json";
    private readonly HashSet<string> keys = Storage.Load<HashSet<string>>(FileName) ?? [];

    public bool Contains(string key) => keys.Contains(key);

    public void Hide(string key)
    {
        if (keys.Add(key)) Save();
    }

    public void Show(string key)
    {
        if (keys.Remove(key)) Save();
    }

    private void Save() => Storage.Save(FileName, keys);
}
