// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
using System.Globalization;

namespace NTCast.Core.Snippets;

/// <summary>{date}, {time}, {datetime} and {day}, with an optional offset and a format or locale.</summary>
internal static class DatePlaceholder
{
    /// <returns>Null when the placeholder is not valid.</returns>
    public static string? Format(Token token, ExpansionContext context)
    {
        if (!token.HasOnly("offset", "format", "locale")) return null;

        var format = token.Parameters.GetValueOrDefault("format");
        var locale = token.Parameters.GetValueOrDefault("locale");
        if (format is "" || locale is "" || (format is not null && locale is not null)) return null;

        if (DateOffset.Apply(context.Now, token.Parameters.GetValueOrDefault("offset")) is not { } date) return null;

        var culture = locale is null ? context.Culture : FindCulture(locale);
        if (culture is null) return null;

        return format is null ? Default(token.Command, date, culture) : DatePattern.Format(date, format, culture);
    }

    /// <summary>Without a format, the date follows the person's own Windows settings.</summary>
    private static string Default(string command, DateTime date, CultureInfo culture) => command switch
    {
        "date" => date.ToString("d", culture),
        "time" => date.ToString("t", culture),
        "datetime" => date.ToString("g", culture),
        _ => date.ToString("dddd", culture),
    };

    private static CultureInfo? FindCulture(string locale)
    {
        try { return CultureInfo.GetCultureInfo(locale.Replace('_', '-'), predefinedOnly: true); }
        catch (CultureNotFoundException) { return null; }
    }
}
