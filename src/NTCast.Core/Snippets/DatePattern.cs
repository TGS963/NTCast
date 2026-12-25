// Reads the Unicode date patterns Tinycast and Raycast use, such as EEEE, MMM d and h:mm a.
using System.Globalization;
using System.Text;

namespace NTCast.Core.Snippets;

/// <summary>
/// Turns a whole pattern into one .NET pattern and formats once: only then can .NET see that a month
/// stands beside a day, which languages such as Russian spell differently.
/// </summary>
internal static class DatePattern
{
    public static string Format(DateTime date, string pattern, CultureInfo culture)
    {
        var net = new StringBuilder();

        for (var i = 0; i < pattern.Length;)
        {
            if (pattern[i] == '\'') i = ReadQuoted(net, pattern, i);
            else
            {
                var length = RunLength(pattern, i);
                AddField(net, date, culture, pattern[i], length);
                i += length;
            }
        }

        // .NET reads an empty pattern, or a single letter, as one of its standard formats.
        if (net.Length == 0) return "";
        return date.ToString(net.Length == 1 ? "%" + net : net.ToString(), culture);
    }

    // Fields

    private static void AddField(StringBuilder net, DateTime date, CultureInfo culture, char letter, int length)
    {
        switch (letter)
        {
            case 'y': AddSpecifier(net, length == 2 ? "yy" : "yyyy"); break;
            case 'M': AddSpecifier(net, new string('M', Math.Min(length, 4))); break;
            case 'd' or 'h' or 'H' or 'm' or 's': AddSpecifier(net, new string(letter, Math.Min(length, 2))); break;
            case 'E': AddSpecifier(net, length >= 4 ? "dddd" : "ddd"); break;
            case 'a': AddSpecifier(net, "tt"); break;
            case 'S': AddSpecifier(net, new string('f', Math.Min(length, 7))); break;
            case 'x' or 'X': AddSpecifier(net, "zzz"); break;
            // L is the month named on its own, so it must not take the form used beside a day.
            case 'L': AddLiteral(net, StandaloneMonth(date, length, culture)); break;
            // .NET has no specifier for these four.
            case 'w': AddLiteral(net, Padded(WeekOfYear(date, culture), length)); break;
            case 'D': AddLiteral(net, Padded(date.DayOfYear, length)); break;
            case 'Q' when length <= 3: AddLiteral(net, Quarter(date, length)); break;
            case 'Z' when length <= 5: AddLiteral(net, TimeZoneOffset(date, length)); break;
            default: AddLiteral(net, new string(letter, length)); break;
        }
    }

    private static string StandaloneMonth(DateTime date, int length, CultureInfo culture) =>
        date.ToString(length == 1 ? "%M" : new string('M', Math.Min(length, 4)), culture);

    private static string Padded(int number, int width) => number.ToString(CultureInfo.InvariantCulture).PadLeft(width, '0');

    private static string Quarter(DateTime date, int length)
    {
        var quarter = (date.Month + 2) / 3;
        return length == 3 ? "Q" + Padded(quarter, 1) : Padded(quarter, length);
    }

    /// <summary>Weeks counted the way the culture's calendar counts them.</summary>
    private static int WeekOfYear(DateTime date, CultureInfo culture)
    {
        var rule = culture.DateTimeFormat.CalendarWeekRule;
        var firstDay = culture.DateTimeFormat.FirstDayOfWeek;
        if (rule == CalendarWeekRule.FirstFourDayWeek && firstDay == DayOfWeek.Monday) return ISOWeek.GetWeekOfYear(date);

        // Where week 1 is the week holding New Year's Day, December's last days can already be in it.
        var daysLeftInWeek = 6 - ((int)date.DayOfWeek - (int)firstDay + 7) % 7;
        var daysInYear = DateTime.IsLeapYear(date.Year) ? 366 : 365;
        if (rule == CalendarWeekRule.FirstDay && date.DayOfYear + daysLeftInWeek > daysInYear) return 1;

        return culture.Calendar.GetWeekOfYear(date, rule, firstDay);
    }

    /// <summary>Z to ZZZ is +0000, ZZZZ is GMT+00:00 and ZZZZZ is +00:00, or Z at zero.</summary>
    private static string TimeZoneOffset(DateTime date, int length)
    {
        var offset = date.ToString("zzz", CultureInfo.InvariantCulture);
        var isZero = offset == "+00:00";
        return length switch
        {
            4 => isZero ? "GMT" : "GMT" + offset,
            5 => isZero ? "Z" : offset,
            _ => offset.Replace(":", ""),
        };
    }

    // Building the .NET pattern

    private static int RunLength(string pattern, int start)
    {
        var end = start + 1;
        while (end < pattern.Length && pattern[end] == pattern[start]) end++;
        return end - start;
    }

    /// <returns>Where reading continues. Two quotes together mean one quote.</returns>
    private static int ReadQuoted(StringBuilder net, string pattern, int start)
    {
        var end = pattern.IndexOf('\'', start + 1);
        if (end < 0) end = pattern.Length;

        AddLiteral(net, end == start + 1 ? "'" : pattern[(start + 1)..end]);
        return Math.Min(end + 1, pattern.Length);
    }

    private static void AddSpecifier(StringBuilder net, string specifier)
    {
        // An empty quoted text keeps "d" then "ddd" from reading as "dddd".
        if (net.Length > 0 && net[^1] == specifier[0]) net.Append("''");
        net.Append(specifier);
    }

    private static void AddLiteral(StringBuilder net, string text)
    {
        foreach (var c in text) net.Append('\\').Append(c);
    }
}
