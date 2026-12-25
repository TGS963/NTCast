// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
namespace NTCast.Core.Snippets;

/// <summary>offset="+2y -3d": steps of minutes (m), hours (h), days (d), months (M) and years (y).</summary>
internal static class DateOffset
{
    /// <returns>Null when a step is malformed or leaves the calendar.</returns>
    public static DateTime? Apply(DateTime date, string? offset)
    {
        if (offset is null) return date;

        var steps = offset.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (steps.Length == 0) return null;

        foreach (var step in steps)
        {
            if (!TokenParser.TryInteger(step[..^1], out var amount)) return null;
            if (Move(date, amount, step[^1]) is not { } moved) return null;
            date = moved;
        }

        return date;
    }

    private static DateTime? Move(DateTime date, int amount, char unit)
    {
        try
        {
            return unit switch
            {
                'm' => date.AddMinutes(amount),
                'h' => date.AddHours(amount),
                'd' => date.AddDays(amount),
                'M' => date.AddMonths(amount),
                'y' => date.AddYears(amount),
                _ => null,
            };
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }
}
