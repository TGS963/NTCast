// Expected values are Tinycast's own (AGPL-3.0): ArithmeticTests, UnitsTests and PhrasesTests.
using NTCast.Core.Calc;
using Xunit;

namespace NTCast.Core.Tests;

public class CalculatorTests
{
    [Theory]
    [InlineData("2+2", "4")] [InlineData("5*7", "35")] [InlineData("100/4", "25")] [InlineData("2^10", "1,024")]
    [InlineData("2^3^2", "512")] [InlineData("2**10", "1,024")] [InlineData("(5+2)*3", "21")] [InlineData("5!", "120")]
    [InlineData("3!!", "720")] [InlineData("-5+3", "-2")] [InlineData("-2^2", "-4")] [InlineData("10/4", "2.5")]
    [InlineData("1/3", "0.3333333333")] [InlineData("1,000 + 234", "1,234")] [InlineData("2 square root of 9", "6")]
    [InlineData("10k", "10,000")] [InlineData("2.5K", "2,500")] [InlineData("10k + 500", "10,500")] [InlineData("10k * 2", "20,000")]
    [InlineData("13 million", "13,000,000")] [InlineData("2 Thousand + 1", "2,001")] [InlineData("3million / 2", "1,500,000")]
    [InlineData("10% of 2 million", "200,000")] [InlineData("1e6 + 1", "1,000,001")] [InlineData("1.5e-3 * 2", "0.003")]
    [InlineData("1e3k + 1", "1,000,001")] [InlineData("2^50", "1,125,899,906,842,624")]
    [InlineData("999999999999999 + 1", "1,000,000,000,000,000")] [InlineData("123456789 * 123456789", "1.524157875e+16")]
    [InlineData("sqrt(64)", "8")] [InlineData("sqrt 64 + 36", "44")] [InlineData("log(1000)", "3")] [InlineData("ln(e)", "1")]
    [InlineData("sin(30deg)", "0.5")] [InlineData("cos(60deg)", "0.5")] [InlineData("tan(45deg)", "1")] [InlineData("sin(pi/2)", "1")]
    [InlineData("round(2.5)", "3")] [InlineData("SQRT(64)", "8")] [InlineData("2*pi", "6.283185307")] [InlineData("e^2", "7.389056099")]
    [InlineData("4(2+3)", "20")] [InlineData("(2+3)(2+3)", "25")] [InlineData("2pi", "6.283185307")] [InlineData("2π", "6.283185307")]
    [InlineData("2sqrt(9)", "6")] [InlineData("2(3+1)+1", "9")] [InlineData("10π ^e", "224.5915772")] [InlineData("3x3", "9")]
    [InlineData("3 x 3", "9")] [InlineData("3 x -2", "-6")] [InlineData("2xpi", "6.283185307")] [InlineData("2xsin(pi/2)", "2")]
    [InlineData("6/2x(1+2)", "9")] [InlineData("10 x", "10")] [InlineData("2e10/2", "10,000,000,000")] [InlineData("2e", "5.436563657")]
    [InlineData("20% of 450", "90")] [InlineData("450 + 20%", "540")] [InlineData("450 - 15%", "382.5")] [InlineData("20%", "0.2")]
    [InlineData("450 + 20% - 5", "535")] [InlineData("10 mod 3", "1")] [InlineData("-10 mod 3", "-1")] [InlineData("2 + 10 % 3", "3")]
    [InlineData("10 % 3", "1")] [InlineData("(2 + 3) % 2", "1")] [InlineData("12%(2+3)", "0.6")] [InlineData("20% off 500", "400")]
    [InlineData("15% decrease from 813", "691.05")] [InlineData("15% increase on 813", "934.95")] [InlineData("15% on 80", "92")]
    [InlineData("15% tip on 42", "6.3")] [InlineData("20% tip of 80", "16")] [InlineData("50 as % of 200", "25%")]
    [InlineData("50 is what % of 200", "25%")] [InlineData("30 is 20% of what", "150")]
    [InlineData("hypot(3,4)", "5")] [InlineData("2hypot(3,4)", "10")] [InlineData("round(3.14159,2)", "3.14")] [InlineData("round(1234,-2)", "1,200")]
    [InlineData("log(8,2)", "3")] [InlineData("gcd(12,18,8)", "2")] [InlineData("lcm(4,6)", "12")] [InlineData("root(-8,3)", "-2")]
    [InlineData("hypot(3m,400cm)", "5 m")] [InlineData("sum(1km,500m)", "1.5 km")] [InlineData("round(2.567km,1)", "2.6 km")]
    [InlineData("cot(1)", "0.6420926159")] [InlineData("2 tau", "12.56637061")] [InlineData("phi * 2", "3.236067977")]
    [InlineData("10 +", "10")] [InlineData("10 /", "10")] [InlineData("20% of 450 +", "90")] [InlineData("10kg *", "10 kg")]
    [InlineData("4 squared", "16")] [InlineData("3 cubed + 1", "28")] [InlineData("2 to the power of 10", "1,024")] [InlineData("2 power 3 power 2", "512")]
    [InlineData("-0 * 1234", "0")] [InlineData("2\u00A0+\u20092", "4")]
    public void Sums(string query, string expected) => Assert.Equal(expected, Calculator.Evaluate(query)?.Display);

    [Theory]
    [InlineData("255 to hex", "0xFF")] [InlineData("255 to binary", "0b11111111")] [InlineData("0xff to decimal", "255")]
    [InlineData("255 to octal", "0o377")] [InlineData("0xff", "255")] [InlineData("2*128 to hex", "0x100")] [InlineData("256 as hex", "0x100")]
    [InlineData("10km to mi", "6.213711922 mi")] [InlineData("10 km in miles", "6.213711922 mi")] [InlineData("5ft in cm", "152.4 cm")]
    [InlineData("10 cm in in", "3.937007874 in")] [InlineData("10 in in cm", "25.4 cm")] [InlineData("16 oz to lb", "1 lb")]
    [InlineData("100 C to F", "212 °F")] [InlineData("32F to C", "0 °C")] [InlineData("273.15K to C", "0 °C")] [InlineData("0 F to C", "-17.77777778 °C")]
    [InlineData("90min to hr", "1.5 hr")] [InlineData("1day to sec", "86,400 s")] [InlineData("3.5 years to days", "1,278.34875 day")]
    [InlineData("1mo -> s", "2,629,746 s")] [InlineData("2 acre to m2", "8,093.712845 m²")] [InlineData("1 m² to ft²", "10.76391042 ft²")]
    [InlineData("2L -> mL", "2,000 mL")] [InlineData("1 GiB to MB", "1,073.741824 MB")] [InlineData("2*5 km to mi", "6.213711922 mi")]
    [InlineData("250 sq ft to m2", "23.22576 m²")] [InlineData("2 nautical miles to km", "3.704 km")] [InlineData("10 km as m", "10,000 m")]
    [InlineData("(1 year + 6 months) to days", "547.86375 day")] [InlineData("1hr", "60 min")] [InlineData("3 weeks", "21 day")]
    [InlineData("5ft", "1.524 m")] [InlineData("100g", "3.527396195 oz")] [InlineData("20 celsius", "68 °F")] [InlineData("10ºC", "50 °F")]
    [InlineData("2*3 kg", "6 kg")] [InlineData("2(3)kg", "6 kg")] [InlineData("10kg + 5kg", "15 kg")] [InlineData("10kg + 500g", "10,500 g")]
    [InlineData("500g + 1kg", "1.5 kg")] [InlineData("10lb + 5kg", "9.5359237 kg")] [InlineData("30 sec + 1 min", "1.5 min")]
    public void ConversionsAndBases(string query, string expected) => Assert.Equal(expected, Calculator.Evaluate(query)?.Display);

    [Theory]
    [InlineData("safari")] [InlineData("1password")] [InlineData("45")] [InlineData("3.14")] [InlineData("pi")] [InlineData("e")]
    [InlineData("10km to")] [InlineData("10 to mi")] [InlineData("sqrt()")] [InlineData("2.5!")] [InlineData("")] [InlineData("x3")]
    [InlineData("1e400")] [InlineData("1e308k")] [InlineData("10 mod 0")] [InlineData("15% 80")] [InlineData("10%3")] [InlineData("10% 20%")]
    [InlineData("+")] [InlineData("10 + nonsense")] [InlineData("10 + (")] [InlineData("10 of")] [InlineData("gcd(1.5,2)")] [InlineData("1/0")]
    [InlineData("round is next round to")] [InlineData("is what % of")] [InlineData("tip on")] [InlineData("7-zip")] [InlineData("notepad++")]
    public void NotACalculation(string query) => Assert.Null(Calculator.Evaluate(query));

    [Theory]
    [InlineData("10kg to sec", "Cannot convert Weight to Time.")] [InlineData("1 GB to hr", "Cannot convert Digital Storage to Time.")]
    public void MismatchedUnitsExplainThemselves(string query, string message)
    {
        var result = Calculator.Evaluate(query);
        Assert.True(result?.IsError);
        Assert.Equal(message, result?.Display);
    }

    [Fact]
    public void TheCopyIsUngrouped() => Assert.Equal("1234567", Calculator.Evaluate("1234567*1")?.Copy);

    [Fact]
    public void LongAndDeepInputIsSafe()
    {
        Assert.Equal("101", Calculator.Evaluate(string.Concat(Enumerable.Repeat("1+", 100)) + "1")?.Display);
        Assert.Null(Calculator.Evaluate(new string('(', 400) + "1"));
        Assert.Null(Calculator.Evaluate("1" + new string('-', 400) + "1"));
        Assert.Null(Calculator.Evaluate(new string('9', 5000) + "+1"));
    }

    [Fact]
    public void RandomInputNeverThrows()
    {
        var random = new Random(7);
        const string alphabet = "0123456789.,+-*/^%!()eExXkm °πinto sqrtlogcf\"$0x#";
        for (var i = 0; i < 100_000; i++)
            Calculator.Evaluate(new string([.. Enumerable.Range(0, random.Next(1, 16)).Select(_ => alphabet[random.Next(alphabet.Length)])]));
    }
}
