// Expected values are Tinycast's own (AGPL-3.0): TimeZonesTests.
using System.Globalization;
using NTCast.Core.Calc;
using Xunit;

namespace NTCast.Core.Tests;

public class CalculatorTimeZoneTests
{
    /// <summary>Friday 24 July 2026, 12:18 AM UTC: Tinycast's test clock.</summary>
    private static readonly DateTimeOffset Now = new(2026, 7, 24, 0, 18, 0, TimeSpan.Zero);

    /// <summary>Noon UTC, 15 September 2026.</summary>
    private static readonly DateTimeOffset September = new(2026, 9, 15, 12, 0, 0, TimeSpan.Zero);

    private static CalcResult? Ask(string query, DateTimeOffset? now = null, string zone = "UTC", string culture = "en-US") =>
        Calculator.Evaluate(query, now ?? Now, TimeZoneInfo.FindSystemTimeZoneById(zone), CultureInfo.GetCultureInfo(culture));

    [Theory]
    [InlineData("time in tokyo", "9:18 AM")] [InlineData("time in sf", "5:18 PM (yesterday)")]
    [InlineData("what time is it in london", "1:18 AM")] [InlineData("time in kolkata", "5:48 AM")]
    [InlineData("time in utc", "12:18 AM")] [InlineData("time in new york", "8:18 PM (yesterday)")]
    [InlineData("time in europe/vienna", "2:18 AM")] [InlineData("time in nrt", "9:18 AM")]
    [InlineData("time in são paulo", "9:18 PM (yesterday)")] [InlineData("time in zürich", "2:18 AM")]
    [InlineData("time in côte d’ivoire", "12:18 AM")] [InlineData("SF time", "5:18 PM (yesterday)")]
    [InlineData("time SF", "5:18 PM (yesterday)")] [InlineData("Tokyo\ntime", "9:18 AM")]
    [InlineData("time in tokyo + 2", "11:18 AM")] [InlineData("time in tokyo - 2", "7:18 AM (tomorrow)")]
    [InlineData("time in uk + 2", "3:18 AM")]
    public void TheTimeInAPlace(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("5pm london in sf", "9:00 AM")] [InlineData("9:30am in nyc", "5:30 AM")]
    [InlineData("5pm in tokyo", "2:00 AM (tomorrow)")] [InlineData("5:30 pm to London", "6:30 PM")]
    [InlineData("5:30 am SF to London", "1:30 PM")] [InlineData("12 am SF to London", "8:00 AM")]
    [InlineData("12 pm SF to London", "8:00 PM")] [InlineData("5:30 pm in SF to London + 30 min", "2:00 AM (tomorrow)")]
    [InlineData("5pm uk in japan", "1:00 AM (tomorrow)")] [InlineData("5pm london in sf + 2h", "11:00 AM")]
    [InlineData("5pm london in sf - 1 hour", "8:00 AM")] [InlineData("5pm london in sf + 3", "12:00 PM")]
    [InlineData("10am utc+5", "5:00 AM")] [InlineData("9am gmt-5 in tokyo", "11:00 PM")]
    [InlineData("10am utc+5:30 in london", "5:30 AM")] [InlineData("5pm vie in nrt", "12:00 AM (tomorrow)")]
    [InlineData("23:30 Pago Pago to Kiritimati", "12:30 AM (in 2 days)")]
    [InlineData("00:30 Kiritimati to Pago Pago", "11:30 PM (2 days ago)")]
    public void Conversions(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("oct 28 at 1pm et", "Wednesday, 28 October at 5:00 PM")] [InlineData("nov 2 1pm et", "Monday, 2 November at 6:00 PM")]
    [InlineData("2026-10-28 13:00 est", "Wednesday, 28 October at 5:00 PM")]
    [InlineData("oct 28 1pm et in pst", "Wednesday, 28 October at 10:00 AM")]
    [InlineData("oct 28 1pm new york in tokyo", "Thursday, 29 October at 2:00 AM")]
    [InlineData("tomorrow 3pm pst", "Friday, 24 July at 10:00 PM")] [InlineData("1pm et tomorrow", "Friday, 24 July at 5:00 PM")]
    public void DatedConversions(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("5:30pm SF to London", "UTC")] [InlineData("5:30 PM in San Francisco to London", "Asia/Shanghai")]
    [InlineData("5:30 pm at SF to London", "America/Los_Angeles")] [InlineData("17:30 SF to London", "UTC")]
    public void TwoNamedPlacesDoNotDependOnThisComputer(string query, string zone) =>
        Assert.Equal("1:30 AM (tomorrow)", Ask(query, September, zone)?.Display);

    [Theory]
    [InlineData("UTC", "12:30 AM (tomorrow)")] [InlineData("Asia/Shanghai", "8:30 AM (tomorrow)")]
    [InlineData("America/Los_Angeles", "5:30 PM")]
    public void AClockAtAPlaceConvertsToHere(string zone, string expected) =>
        Assert.Equal(expected, Ask("5:30pm SF", September, zone)?.Display);

    /// <summary>The US springs forward on 8 March 2026; Europe not until the 29th, so the gap is briefly an hour less.</summary>
    [Theory]
    [InlineData(1, "5:00 PM")] [InlineData(10, "4:00 PM")] [InlineData(30, "5:00 PM")]
    public void DaylightSavingIsFollowedInBothPlaces(int dayOfMarch, string expected)
    {
        var now = new DateTimeOffset(2026, 3, dayOfMarch, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, Ask("12pm new york in london", now)?.Display);
    }

    [Fact]
    public void TheAnswerNamesBothPlacesAndCopiesWithoutTheDay()
    {
        var result = Ask("5pm in tokyo");
        Assert.Equal("UTC → Tokyo", result?.Detail);
        Assert.Equal("2:00 AM", result?.Copy);
    }

    [Fact]
    public void TheClockFollowsTheCulture() => Assert.Equal("02:00 (tomorrow)", Ask("5pm in tokyo", culture: "en-GB")?.Display);

    [Fact]
    public void ASkippedTimeHasNoResult() =>
        Assert.Null(Ask("2:30 am SF", new(2026, 3, 8, 12, 0, 0, TimeSpan.Zero)));

    [Theory]
    [InlineData("time in xyzzy")] [InlineData("in tokyo")] [InlineData("10am utc+15")] [InlineData("oct 28 at 1pm junk")]
    [InlineData("oct 28 et")] [InlineData("13 pm SF to London")] [InlineData("5:60 pm SF to London")]
    [InlineData("5pm PSTT to London")] [InlineData("5pm SF junk to London")] [InlineData("5pm in to London")]
    [InlineData("5pm pm SF to London")] [InlineData("time in sf in 4 hours")] [InlineData("5pm")] [InlineData("17:30")]
    [InlineData("5 SF")] [InlineData("pm SF")] [InlineData("now SF")] [InlineData("Screen Time")] [InlineData("Time Machine")]
    [InlineData("QuickTime Player")] [InlineData("FaceTime")] [InlineData("xyzzy time")] [InlineData("time time")]
    [InlineData("5pm time")] [InlineData("timezone settings")] [InlineData("new york")] [InlineData("paris")]
    [InlineData("second life")] [InlineData("london calling")] [InlineData("5:30pm SF to")] [InlineData("5pm london in sf + 2 kg")]
    public void EverythingElseStaysSilent(string query) => Assert.Null(Ask(query));

    [Fact]
    public void EveryListedCityAnswers()
    {
        using var reader = new StreamReader(typeof(Calculator).Assembly.GetManifestResourceStream("Cities.txt")!);
        var names = reader.ReadToEnd().Split('\n')
            .Where(line => line.Contains('|') && line[0] != '#')
            .Select(line => line[..line.IndexOf('|')]);
        Assert.Equal([], names.Where(name => Ask($"time in {name}") is null).ToArray());
    }
}
