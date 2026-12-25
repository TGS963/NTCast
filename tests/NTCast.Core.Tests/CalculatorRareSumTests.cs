// Expected values are Tinycast's own (AGPL-3.0): ArithmeticTests, UnitsTests, PhrasesTests and WordingTests.
using System.Globalization;
using NTCast.Core.Calc;
using Xunit;

namespace NTCast.Core.Tests;

public class CalculatorRareSumTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 24, 0, 18, 0, TimeSpan.Zero);

    private static CalcResult? Ask(string query) =>
        Calculator.Evaluate(query, Now, TimeZoneInfo.Utc, CultureInfo.GetCultureInfo("en-US"));

    [Theory]
    [InlineData("5 > 3", "true")] [InlineData("1 ≤ 2", "true")] [InlineData("2 ≠ 3", "true")] [InlineData("1km == 1000m", "true")]
    [InlineData("30min >= 1hr", "false")] [InlineData("5 mod 2 == 1", "true")] [InlineData("1 << 8 == 256", "true")]
    [InlineData("1 | 2 == 3", "true")] [InlineData("~1 == -2", "true")] [InlineData("0.1 + 0.2 = 0.3", "true")]
    [InlineData("2 * (3 + 4) << 1", "28")] [InlineData("2 ⊻ 3", "1")] [InlineData("1 << 8", "256")] [InlineData("256 >> 2", "64")]
    [InlineData("6 & 3", "2")] [InlineData("5 xor 3", "6")] [InlineData("5 XOR 3", "6")] [InlineData("~1", "-2")]
    [InlineData("(1 << 3) + 1", "9")] [InlineData("255 & 15 to hex", "0xF")]
    public void ComparisonsAndBits(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("85 + 20% split 3", "34")] [InlineData("split 120 between 4", "30")] [InlineData("120 split 4 ways", "30")]
    [InlineData("120 / 4 people", "30")] [InlineData("20% tip on 85 split 3", "5.666666667")] [InlineData("10 kg split 4", "2.5 kg")]
    public void Splitting(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("ratio of 3 to 5", "3 : 5")] [InlineData("ratio of 4 to 6", "2 : 3")] [InlineData("ratio of 1920 to 1080", "16 : 9")]
    [InlineData("ratio of 1.5 to 1", "3 : 2")] [InlineData("average of 10, 20, 30", "20")] [InlineData("avg of 1 and 2 and 3", "2")]
    [InlineData("average of 10,20,30", "20")] [InlineData("sum of 10, 20, 30", "60")] [InlineData("max of 4, 9, 2", "9")]
    [InlineData("min of 4, 9, 2", "2")] [InlineData("sum of 2*3, 4", "10")] [InlineData("median of 1, 2, 3 and 4", "2.5")]
    [InlineData("sum of 1 km and 500 m", "1.5 km")] [InlineData("sum of 1,000 and 2", "1,002")]
    [InlineData("midpoint between 10 and 30", "20")] [InlineData("halfway between 2 and 32", "17")]
    [InlineData("gcd of 12 and 18", "6")] [InlineData("lcm of 4 and 6", "12")] [InlineData("larger of 3 and 7", "7")]
    [InlineData("smaller of 3 and 7", "3")] [InlineData("greatest common divisor of 20 and 30", "10")]
    public void RatiosAndLists(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("100 km/h to mph", "62.13711922 mph")] [InlineData("60 mph to kmh", "96.56064 km/h")]
    [InlineData("5 m/s to km/h", "18 km/h")] [InlineData("60 miles per hour to km/h", "96.56064 km/h")]
    [InlineData("60 mph * 2.5 hours", "150 mi")] [InlineData("90km/h * 20min", "30 km")] [InlineData("90km/h * 20min to km", "30 km")]
    [InlineData("100km / 2h to km/h", "50 km/h")] [InlineData("100km / 2h", "50 km/h")] [InlineData("100km / 50km/h to h", "2 hr")]
    public void Speeds(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("5/16 inch in mm", "7.9375 mm")] [InlineData("5/16 in to cm", "0.79375 cm")] [InlineData("3/8 in to mm", "9.525 mm")]
    [InlineData("1 1/2 cups to ml", "354.8823548 mL")] [InlineData("2 1/4 lb to g", "1,020.582833 g")]
    [InlineData("5/2 - 1/2", "2")]
    public void TightFractions(string query, string expected) => Assert.Equal(expected, Ask(query)?.Display);

    [Theory]
    [InlineData("1 << 64")] [InlineData("1 << -1")] [InlineData("1 << 63")] [InlineData("9007199254740993 & 1")]
    [InlineData("(1 == 1)kg")] [InlineData("-(1 == 1)")] [InlineData("sqrt(1 == 1)")] [InlineData("1.5 & 1")] [InlineData("<3")]
    [InlineData("1 < 2 < 3")] [InlineData("split screen")] [InlineData("120 split 0")] [InlineData("split")]
    [InlineData("average of 5")] [InlineData("10,5")] [InlineData("ratio of a to b")] [InlineData("1 1/2")]
    [InlineData("sum of all fears")] [InlineData("best of 3, maybe")] [InlineData("R&D")] [InlineData("a -> b")]
    public void StaySilent(string query) => Assert.Null(Ask(query));

    /// <summary>About a second of nonsense built from the words the grammars listen for.</summary>
    [Fact]
    public void RandomInputNeverThrowsAndStaysQuick()
    {
        string[] pieces =
        [
            "0", "1", "3", "9", "25", "2026", "99999999999", ".", ",", "+", "-", "*", "/", "^", "%", "(", ")", "!", "=", "<", ">",
            "&", "|", "~", ":", "?", " ", " ", " ", " ", " ", "am", "pm", "t", "z", "st", "th", "may", "march", "dec", "monday",
            "sat", "paris", "tokyo", "new york", "london", "utc", "europe/", "today", "tomorrow", "now", "next", "last", "end of",
            "week", "month", "year", "days", "hours", "weekdays", "until", "since", "between", "and", "from", "to", "in", "at", "ago",
            "through", "christmas", "noon", "midnight", "unix", "date", "time", "zone", "what", "is", "it", "of", "weekday",
            "١", "é", "\uD800", "average of", "median of", "ratio of", "split", "people", "km/h", "mph", "cup", "xor",
        ];
        var random = new Random(11);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vienna");
        var culture = CultureInfo.GetCultureInfo("en-GB");
        var watch = System.Diagnostics.Stopwatch.StartNew();

        for (var i = 0; i < 40_000; i++)
        {
            var words = Enumerable.Range(0, random.Next(1, 10)).Select(_ => pieces[random.Next(pieces.Length)]);
            var query = string.Concat(words);
            var now = i % 100 == 0 ? DateTimeOffset.MaxValue.AddDays(-2) : Now;
            var error = Record.Exception(() => Calculator.Evaluate(query, now, zone, culture));
            Assert.True(error is null, $"\"{query}\" threw {error}");
        }

        Assert.InRange(watch.Elapsed.TotalSeconds, 0, 10);
    }
}
