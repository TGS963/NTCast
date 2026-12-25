// Many rows are Tinycast's own (AGPL-3.0): SnippetsTests+Templates.swift.
using System.Globalization;
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class DateTests
{
    private static readonly DateTime Afternoon = new(2026, 7, 24, 13, 5, 0, DateTimeKind.Utc);

    private static string Expand(string template, string culture = "en-US", DateTime? now = null) => SnippetTemplate
        .Expand(new("root", "root", template), [], new ExpansionContext([], "", now ?? Afternoon, CultureInfo.GetCultureInfo(culture)))
        .Text;

    [Theory]
    [InlineData("{date format=w}", "30")]
    [InlineData("{date format=D}", "205")]
    [InlineData("{date format=Q}", "3")]
    [InlineData("{date format=QQQ}", "Q3")]
    [InlineData("{date format=Z}", "+0000")]
    [InlineData("{date format=ZZZZ}", "GMT")]
    [InlineData("{date format=ZZZZZ}", "Z")]
    [InlineData("{date format=d}", "24")]
    [InlineData("{date format=M}", "7")]
    [InlineData("{date format=LLLL d}", "July 24")]
    [InlineData("{date format=dEEE}", "24Fri")]
    [InlineData("{date format=\"d/M: 'day' ''yy''\"}", "24/7: day '26'")]
    public void Patterns(string template, string expected) => Assert.Equal(expected, Expand(template));

    [Theory]
    [InlineData("{date format=d MMMM}", "24 июля")] // Beside a day, the month takes the genitive.
    [InlineData("{date format=MMMM}", "июль")]
    [InlineData("{date format=d LLLL}", "24 июль")]
    public void RussianMonthsTakeTheRightForm(string template, string expected) => Assert.Equal(expected, Expand(template, "ru-RU"));

    [Theory]
    [InlineData("en-US", 2026, 12, 31, "1")] // The week that holds New Year's Day is week 1.
    [InlineData("de-DE", 2026, 12, 31, "53")]
    [InlineData("de-DE", 2027, 1, 1, "53")]
    public void WeeksFollowTheCulture(string culture, int year, int month, int day, string week) =>
        Assert.Equal(week, Expand("{date format=w}", culture, new DateTime(year, month, day)));

    // A bare placeholder follows the person's Windows format, on purpose; Tinycast writes "Jul 24, 2026".
    [Theory]
    [InlineData("{date}", "7/24/2026")]
    [InlineData("{time}", "1:05 PM")]
    [InlineData("{datetime}", "7/24/2026 1:05 PM")]
    [InlineData("{date locale=\"fr-FR\"}", "24/07/2026")]
    [InlineData("{date locale=en_US}", "7/24/2026")]
    [InlineData("{date offset=\"+1d\"}", "7/25/2026")]
    [InlineData("{time offset=\"+3h +30m\"}", "4:35 PM")]
    public void PlainPlaceholdersFollowTheCulture(string template, string expected) => Assert.Equal(expected, Expand(template));
}
