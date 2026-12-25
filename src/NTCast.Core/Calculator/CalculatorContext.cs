using System.Globalization;

namespace NTCast.Core.Calc;

/// <summary>What a sum about time needs to know: when it is, where, and how dates are written.</summary>
internal sealed record CalculatorContext(DateTimeOffset Now, TimeZoneInfo Zone, CultureInfo Culture)
{
    public DateTimeOffset LocalNow => TimeZoneInfo.ConvertTime(Now, Zone);

    public DateOnly Today => DateOnly.FromDateTime(LocalNow.DateTime);

    /// <summary>Whether 3/4 means 3 April rather than 4 March.</summary>
    public bool DayComesFirst
    {
        get
        {
            var pattern = Culture.DateTimeFormat.ShortDatePattern;
            return pattern.IndexOf('d') < pattern.IndexOf('M');
        }
    }

    public bool UsesTwentyFourHours => Culture.DateTimeFormat.ShortTimePattern.Contains('H');
}
