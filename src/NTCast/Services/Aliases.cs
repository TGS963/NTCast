using NTCast.Core.Search;

namespace NTCast.Services;

/// <summary>Short names the user gives to apps, commands and snippets, kept in aliases.json.</summary>
internal sealed class Aliases
{
    private const string FileName = "aliases.json";
    private readonly Dictionary<string, string> byKey = Storage.Load<Dictionary<string, string>>(FileName) ?? [];

    public string? Of(string key) => byKey.GetValueOrDefault(key);

    /// <summary>Whatever else answers to this alias, or null. Case and accents do not count.</summary>
    public string? KeyUsing(string alias, string exceptKey) =>
        byKey.FirstOrDefault(pair => pair.Key != exceptKey && IsSame(pair.Value, alias)).Key;

    public void Set(string key, string alias)
    {
        // An owner that is no longer listed, such as an uninstalled app, gives the alias up.
        if (KeyUsing(alias, key) is { } previous) byKey.Remove(previous);
        byKey[key] = alias;
        Save();
    }

    public void Remove(string key)
    {
        byKey.Remove(key);
        Save();
    }

    private static bool IsSame(string one, string other) => new SearchText(one).Units == new SearchText(other).Units;

    private void Save() => Storage.Save(FileName, byKey);
}
