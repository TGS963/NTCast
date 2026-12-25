using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

internal sealed record Place(string Name, TimeZoneInfo Zone);

/// <summary>Finds a time zone by city, country, abbreviation, IANA id or "utc+5".</summary>
internal static partial class Places
{
    private const int LargestOffsetHours = 14;

    private static readonly Dictionary<string, (string Label, string Id)> Table = Load();

    public static Place? Find(string name)
    {
        var key = WithoutAccents(name);
        if (Table.TryGetValue(key, out var city)) return Make(city.Label, city.Id);
        if (Offset(key) is { } offset) return offset;
        return key.Contains('/') ? FromId(key) : null;
    }

    /// <summary>What to call this computer's own zone.</summary>
    public static string NameOf(TimeZoneInfo zone)
    {
        var id = TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : zone.Id;
        if (id is "UTC" or "Etc/UTC") return "UTC";

        var known = Table.Values.FirstOrDefault(city => city.Id == id);
        return known.Label ?? id[(id.LastIndexOf('/') + 1)..].Replace('_', ' ');
    }

    /// <summary>Every id in the list, so a test can prove each one exists.</summary>
    public static IEnumerable<string> Ids => Table.Values.Select(city => city.Id).Distinct();

    private static Place? Make(string label, string id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? new Place(label, zone) : null;

    private static Place? FromId(string key)
    {
        var id = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key.Replace('_', ' ')).Replace(' ', '_');
        return Make(id[(id.LastIndexOf('/') + 1)..].Replace('_', ' '), id);
    }

    /// <summary>"utc+5" and "gmt-5:30", written without spaces.</summary>
    private static Place? Offset(string key)
    {
        var match = OffsetPattern().Match(key);
        if (!match.Success) return null;

        var hours = int.Parse(match.Groups["hours"].Value, CultureInfo.InvariantCulture);
        var minutes = match.Groups["minutes"].Success ? int.Parse(match.Groups["minutes"].Value, CultureInfo.InvariantCulture) : 0;
        var offset = new TimeSpan(hours, minutes, 0);
        if (minutes > 59 || offset > TimeSpan.FromHours(LargestOffsetHours)) return null;
        if (match.Groups["sign"].Value == "-") offset = -offset;

        var label = "UTC" + key[3..];
        return new Place(label, TimeZoneInfo.CreateCustomTimeZone(label, offset, label, label));
    }

    private static string WithoutAccents(string text)
    {
        var letters = text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return new string([.. letters]);
    }

    private static Dictionary<string, (string, string)> Load()
    {
        var table = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        using var reader = new StreamReader(typeof(Places).Assembly.GetManifestResourceStream("Cities.txt")!);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var fields = line.Split('|');
            var city = (fields[0], fields[1]);
            table.TryAdd(fields[0].ToLowerInvariant(), city);
            foreach (var alias in fields[2].Split(',', StringSplitOptions.RemoveEmptyEntries)) table.TryAdd(alias, city);
        }
        return table;
    }

    [GeneratedRegex(@"^(?:utc|gmt)(?<sign>[+-])(?<hours>[0-9]{1,2})(?::(?<minutes>[0-9]{2}))?$")]
    private static partial Regex OffsetPattern();
}
