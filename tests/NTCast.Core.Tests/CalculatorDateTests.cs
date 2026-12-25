// Expected values are Tinycast's own (AGPL-3.0): DatesTests and PhrasesTests.
using System.Globalization;
using NTCast.Core.Calc;
using Xunit;

namespace NTCast.Core.Tests;

public class CalculatorDateTests
{
    /// <summary>Friday 24 July 2026, 12:18 AM UTC: Tinycast's test clock.</summary>
    private static readonly DateTimeOffset Now = new(2026, 7, 24, 0, 18, 0, TimeSpan.Zero);

    private static CalcResult? Ask(string query, string culture = "en-US", string zone = "UTC", DateTimeOffset? now = null) =>
        Calculator.Evaluate(query, now ?? Now, TimeZoneInfo.FindSystemTimeZoneById(zone), CultureInfo.GetCultureInfo(culture));

    [Theory]
    [InlineData("hrs till 9am", "8.7 hours")] [InlineData("hrs till july", "8,207.7 hours")]
    [InlineData("days till 9april", "259 days")] [InlineData("days till july", "342 days")]
    [InlineData("days until tomorrow", "1 day")] [InlineData("days until 29th of october", "97 days")]
    [InlineData("days until the 29th of october", "97 days")] [InlineData("days until 29.10", "97 days")]
    [InlineData("days until 29.10.", "97 days")] [InlineData("days until 29/10", "97 days")]
    [InlineData("days until 10/29", "97 days")] [InlineData("days since 20.7", "4 days")]
    [InlineData("days until next week", "7 days")] [InlineData("days until end of month", "7 days")]
    [InlineData("days until christmas", "154 days")] [InlineData("days until new years eve", "160 days")]
    [InlineData("days until valentine's day", "205 days")] [InlineData("days since halloween", "266 days")]
    [InlineData("weeks till 9april", "37 weeks")] [InlineData("days since 9jul", "15 days")]
    [InlineData("weeks since 3jul", "3 weeks")] [InlineData("days since yesterday", "1 day")]
    [InlineData("hours till tomorrow at 7:30", "31.2 hours")] [InlineData("hours since yesterday at noon", "12.3 hours")]
    [InlineData("hours till friday at midnight", "167.7 hours")] [InlineData("hours since friday at midnight", "0.3 hours")]
    [InlineData("hours till jul 24 at midnight", "8,759.7 hours")]
    public void Countdowns(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("october 28th", "28 October")] [InlineData("29th of october", "29 October")]
    [InlineData("oct 28th at 1pm", "28 October at 1:00 PM")] [InlineData("25. aug", "25 August")]
    [InlineData("25 aug", "25 August")] [InlineData("aug 25", "25 August")] [InlineData("25.8.27", "25 August, 2027")]
    [InlineData("in 3 days", "27 July")] [InlineData("in 2 weeks", "7 August")] [InlineData("in 90 min", "24 July at 1:48 AM")]
    [InlineData("next week", "31 July")] [InlineData("last month", "24 June")] [InlineData("next year", "24 July, 2027")]
    [InlineData("end of month", "31 July")] [InlineData("start of the month", "1 July")]
    [InlineData("end of next month", "31 August")] [InlineData("beginning of year", "1 January")]
    [InlineData("end of year", "31 December")] [InlineData("next monday", "27 July")] [InlineData("last friday", "17 July")]
    [InlineData("tomorrow at 9am", "25 July at 9:00 AM")]
    public void WrittenDates(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("today + 3 weeks", "14 August")] [InlineData("today+3 weeks", "14 August")]
    [InlineData("now + 90 min", "24 July at 1:48 AM")] [InlineData("christmas + 3 days", "28 December")]
    [InlineData("new year's eve + 3 days", "3 January, 2027")] [InlineData("valentine’s day + 3 days", "17 February")]
    [InlineData("19.2.27 + 3", "22 February, 2027")] [InlineData("19.02.2027 + 3", "22 February, 2027")]
    [InlineData("19.2.27 - 3", "16 February, 2027")] [InlineData("31.12.26 + 1", "1 January, 2027")]
    [InlineData("19.2.27 + 3 weeks", "12 March, 2027")] [InlineData("28. aug + 3", "31 August")]
    [InlineData("28.aug + 3", "31 August")] [InlineData("1. jan + 1", "2 January")] [InlineData("1. jan + 1 + 1", "3 January")]
    [InlineData("28. aug 2027 + 3", "31 August, 2027")] [InlineData("17.2.26 + 100 week days - 4 + 2", "5 July")]
    [InlineData("17.2.26 + 100 weekdays", "7 July")] [InlineData("17.2.26 + 100 weekdays - 4", "3 July")]
    [InlineData("today + 3 weeks - 2 days", "12 August")] [InlineData("today + 5 + 2", "31 July")]
    [InlineData("now + 90 min + 30 min", "24 July at 2:18 AM")] [InlineData("3:45pm + 5 - 2", "24 July at 6:45 PM")]
    [InlineData("3:45pm + 5", "24 July at 8:45 PM")] [InlineData("3:45pm - 2", "24 July at 1:45 PM")]
    [InlineData("august 5 + 5", "10 August")] [InlineData("august 5 - 5", "31 July")]
    [InlineData("next monday at 7:30 + 5", "27 July at 12:30 PM")]
    [InlineData("next monday at 7:30 + 1 day 2h 15min - 1", "28 July at 8:45 AM")]
    [InlineData("tomorrow at 23:30 + 1.5 hours", "26 July at 1:00 AM")]
    [InlineData("3 days from next monday at 7:30", "30 July at 7:30 AM")] [InlineData("1h 30min ago", "23 July at 10:48 PM")]
    [InlineData("31.1.26 at 7:30 + 1 month", "28 February at 7:30 AM")] [InlineData("29.2.24 + 1 year", "28 February, 2025")]
    [InlineData("today + 1 year 2 months - 1 day", "23 September, 2027")] [InlineData("now + 5 seconds", "24 July at 12:18:05 AM")]
    [InlineData("tomorrow - 5 weekdays", "20 July")] [InlineData("today + 10000 weekdays", "21 November, 2064")]
    [InlineData("today + 1 business day", "27 July")] [InlineData("today - 3 business days", "21 July")]
    [InlineData("tomorrow + 10 work days", "7 August")] [InlineData("today + 15 workdays", "14 August")]
    [InlineData("5 weekdays from now", "31 July")] [InlineData("10 business days from today", "7 August")]
    [InlineData("3 days from today", "27 July")] [InlineData("2 weeks ago", "10 July")] [InlineData("3 days ago", "21 July")]
    [InlineData("august 26 2026 + 15 workdays", "16 September")] [InlineData("26 august 2026 + 1 day", "27 August")]
    [InlineData("2 weeks after august 3", "17 August")] [InlineData("3 days before christmas", "22 December")]
    [InlineData("next\u00A0monday at\t7:30 + 5", "27 July at 12:30 PM")]
    public void Shifts(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("jul 4 - today", "345 days")] [InlineData("9/4 - today", "42 days")] [InlineData("today - 9/4", "-42 days")]
    [InlineData("today - 1.1.2026 + 3", "207 days")] [InlineData("today - 1.1.2026 + 1 week - 1", "210 days")]
    [InlineData("2026-08-01 - 2026-07-24", "8 days")] [InlineData("next monday at 9:30 - next monday at 7:00", "2 hr 30 min")]
    [InlineData("1:00 - 3:00", "-2 hr")] [InlineData("may 1 to may 31", "30 days")] [InlineData("may 1 through may 31", "31 days")]
    [InlineData("weeks between june 1 and june 29", "4 weeks")] [InlineData("from 9:15 to 17:45", "8 hr 30 min")]
    [InlineData("10pm to 2am", "4 hr")] [InlineData("hours from 8am to 6pm", "10 hours")]
    [InlineData("workdays between july 27 and august 7", "9 workdays")] [InlineData("days between 1 march and 1 april", "31 days")]
    public void Differences(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("weekday on 1 january 2030", "Tuesday")] [InlineData("weekday of 25 dec", "Friday")]
    [InlineData("what day is 25 december 2026?", "Friday")] [InlineData("day of the week for 2027-02-19", "Friday")]
    public void Weekdays(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("1970-01-01T00:00:00Z to unix", "0")] [InlineData("1970-01-01T01:00:00+01:00 to unix", "0")]
    [InlineData("1970-01-01T00:00:00.125Z to unix ms", "125")] [InlineData("1969-12-31T23:59:59.999Z to unix ms", "-1")]
    [InlineData("unix 1234567890.125 to unix ms", "1,234,567,890,125")] [InlineData("1970-01-01T00:00:00Z + 1h to unix", "3,600")]
    [InlineData("unix 0 to date", "1 January, 1970 at 12:00 AM")] [InlineData("1000 unix ms", "1 January, 1970 at 12:00:01 AM")]
    [InlineData("unix -1", "31 December, 1969 at 11:59:59 PM")] [InlineData("2026-07-24T07:30:00+02:00 + 30min", "24 July at 6:00 AM")]
    [InlineData("current timestamp", "1,784,852,280")] [InlineData("1800000000 to date", "15 January, 2027 at 8:00 AM")]
    [InlineData("1800000000000 to date", "15 January, 2027 at 8:00 AM")]
    public void UnixTime(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("2026-03-28 at 7:30 + 1 day", "29 March at 7:30 AM")] [InlineData("2026-03-28 at 7:30 + 24 hours", "29 March at 8:30 AM")]
    [InlineData("2026-03-29 at 7:30 - 2026-03-28 at 7:30", "23 hr")] [InlineData("2026-10-25 at 7:30 - 2026-10-24 at 7:30", "25 hr")]
    public void DaylightSaving(string query, string expected) => Assert.Equal(expected, Ask(query, zone: "Europe/Vienna")?.Display);

    [Theory]
    [InlineData("en-US", "weekday of 3/4", "Wednesday")] [InlineData("en-GB", "weekday of 3/4", "Friday")]
    [InlineData("en-US", "tomorrow at 9am", "25 July at 9:00 AM")] [InlineData("de-DE", "tomorrow at 9am", "25 July at 09:00")]
    public void TheCultureSettlesDatesAndClocks(string culture, string query, string expected) =>
        Assert.Equal(expected, Ask(query, culture)?.Display);

    [Fact]
    public void ChristmasThatHasPassedTodayMeansNextYears() =>
        Assert.Equal("8,757 hours", Ask("hrs till christmas at 9am", now: new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero))?.Display);

    [Theory]
    [InlineData("may")] [InlineData("march")] [InlineData("monday")] [InlineData("sat")] [InlineData("paris")] [InlineData("now")]
    [InlineData("calendar")] [InlineData("time")] [InlineData("photos")] [InlineData("date")] [InlineData("second life")]
    [InlineData("today")] [InlineData("tomorrow")] [InlineData("july")] [InlineData("noon")] [InlineData("christmas")]
    [InlineData("new york")] [InlineData("29.10")] [InlineData("5th")] [InlineData("in 5 cm")] [InlineData("end of week")]
    [InlineData("day one")] [InlineData("next thing")] [InlineData("sticky notes")] [InlineData("may 2026 planner")]
    [InlineData("monday to friday")] [InlineData("go to march")] [InlineData("1.2.3 + 1")] [InlineData("30.2.27 + 1")]
    [InlineData("2026-02-30T00:00:00Z")] [InlineData("unix 1e30")] [InlineData("5/2 to 1/2")] [InlineData("monday in 3 kg")]
    [InlineData("tomorrow at 7:99")] [InlineData("today + 1.5 months")] [InlineData("today + 1h 30")]
    [InlineData("today + 3 weeks - kg")] [InlineData("today + 9223372036854775807 weeks")]
    [InlineData("today + 99999 years")] [InlineData("end of next year + 9999999 days")]
    public void OrdinaryWordsAndBrokenDatesStaySilent(string query) => Assert.Null(Ask(query));

    [Theory]
    [InlineData("5/2 - 1/2", "2")] [InlineData("3/4 - 1/4", "0.5")] [InlineData("1.5 + 3", "4.5")] [InlineData("99.99 + 0.01", "100")]
    [InlineData("10 in in cm", "25.4 cm")] [InlineData("5 + 3 - 2", "6")]
    public void PlainSumsAreNotDates(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);
}
