using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <param name="Source">Where the time was given; null means this computer.</param>
/// <param name="Target">Where to show it; null means this computer.</param>
/// <param name="Time">Null asks for the time right now.</param>
/// <param name="Day">Words naming the day, such as "oct 28"; empty means today.</param>
internal sealed record ZoneQuestion(Place? Source, Place? Target, TimeOnly? Time, string Day);

/// <summary>Reads the wording: "time in tokyo", "5pm london in sf", "tomorrow 3pm pst".</summary>
internal static partial class ZoneWording
{
    public static ZoneQuestion? Read(string text) => CurrentTime(text) ?? Conversion(text);

    /// <summary>"time in tokyo", "now in tokyo", "tokyo time".</summary>
    private static ZoneQuestion? CurrentTime(string text)
    {
        var match = NowPattern().Match(text);
        if (!match.Success) return null;

        var place = Places.Find(match.Groups["place"].Value);
        return place is null ? null : new ZoneQuestion(null, place, null, "");
    }

    /// <summary>[day] clock, then "place", "in place" or "place to place".</summary>
    private static ZoneQuestion? Conversion(string text)
    {
        var words = text.Split(' ');
        for (var index = 0; index < words.Length; index++)
        {
            if (ClockAt(words, index) is not var (time, length)) continue;

            var rest = words[(index + length)..].ToList();
            var day = words[..index].ToList();
            if (day.Count > 0 && day[^1] == "at") day.RemoveAt(day.Count - 1);

            // "1pm et tomorrow" names the day after the place.
            if (rest.Count > 1 && rest[^1] is "today" or "tomorrow" or "yesterday")
            {
                day.Add(rest[^1]);
                rest.RemoveAt(rest.Count - 1);
            }
            return Route(rest, time, string.Join(' ', day));
        }
        return null;
    }

    /// <summary>A clock is one word, or two when "pm" stands apart.</summary>
    private static (TimeOnly Time, int Length)? ClockAt(string[] words, int index)
    {
        var next = index + 1 < words.Length ? words[index + 1] : "";
        if (next is "am" or "pm")
            return ClockWords.Parse(words[index] + next) is { } split ? (split, 2) : null;
        return ClockWords.Parse(words[index]) is { } time ? (time, 1) : null;
    }

    private static ZoneQuestion? Route(List<string> words, TimeOnly time, string day)
    {
        if (words.Count == 0) return null;
        var startsWithConnector = IsConnector(words[0]);

        // "[in] source to target"
        var source = startsWithConnector && words[0] != "to" ? words.Skip(1).ToList() : words;
        for (var index = 1; index < source.Count - 1; index++)
        {
            if (!IsConnector(source[index])) continue;
            var from = Places.Find(string.Join(' ', source.Take(index)));
            var to = Places.Find(string.Join(' ', source.Skip(index + 1)));
            if (from is not null && to is not null) return new ZoneQuestion(from, to, time, day);
        }

        // "in target" from here, or a bare "source" to here.
        var name = string.Join(' ', startsWithConnector ? words.Skip(1) : words);
        if (Places.Find(name) is not { } place) return null;
        return startsWithConnector ? new ZoneQuestion(null, place, time, day) : new ZoneQuestion(place, null, time, day);
    }

    private static bool IsConnector(string word) => word is "in" or "to" or "at";

    [GeneratedRegex(@"^(?:(?:(?:what )?time (?:is it )?(?:in |at )?|now in )(?<place>.+)|(?<place>.+?) time(?: zone)?)$")]
    private static partial Regex NowPattern();
}
