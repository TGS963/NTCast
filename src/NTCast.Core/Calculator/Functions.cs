namespace NTCast.Core.Calc;

/// <summary>The named functions: sqrt, round, sin, gcd and the rest.</summary>
public static partial class Calculator
{
    private static class Functions
    {
        private static readonly HashSet<string> Names =
        [
            "sqrt", "cbrt", "root", "abs", "floor", "ceil", "round", "trunc", "sign", "exp", "ln", "log", "log2", "log10",
            "sin", "cos", "tan", "cot", "sec", "csc", "asin", "acos", "atan", "arcsin", "arccos", "arctan", "atan2", "sinh", "cosh", "tanh",
            "hypot", "min", "max", "sum", "gcd", "lcm",
        ];

        public static bool IsFunction(string name) => Names.Contains(name.ToLowerInvariant());

        public static double? Factorial(double n)
        {
            if (n < 0 || n != Math.Truncate(n) || n > 170) return null;
            var product = 1.0;
            for (var i = 2; i <= n; i++) product *= i;
            return product;
        }

        public static Value? Apply(string name, List<Value> arguments)
        {
            // Trigonometry reads an angle; the functions below keep the first unit; the rest need plain numbers.
            var unit = arguments[0].Unit;
            if (unit?.Category == "angle" && name is "sin" or "cos" or "tan" or "cot" or "sec" or "csc")
                (arguments[0], unit) = (new Value(arguments[0].Number * arguments[0].Unit!.Factor), null);
            if (unit is not null)
            {
                if (name is not ("abs" or "floor" or "ceil" or "round" or "trunc" or "hypot" or "min" or "max" or "sum")) return null;
                arguments = [.. arguments.Select((a, i) => i == 0 || (name == "round" && a.Unit is null) ? a : a.Unit is null ? throw new CalcException("mixed") : Convert(a, unit))];
            }
            else if (arguments.Any(a => a.Unit is not null)) return null;
            var n = arguments.Select(a => a.Number).ToArray();
            return Compute(name, n) is { } result && double.IsFinite(result) ? new Value(result, unit) : null;
        }

        private static double? Compute(string name, double[] n) => (name, n.Length) switch
        {
            ("sqrt", 1) => Math.Sqrt(n[0]),
            ("cbrt", 1) => Math.Cbrt(n[0]),
            ("root", 2) => n[0] < 0 && n[1] % 2 != 0 ? -Math.Pow(-n[0], 1 / n[1]) : Math.Pow(n[0], 1 / n[1]),
            ("abs", 1) => Math.Abs(n[0]),
            ("floor", 1) => Math.Floor(n[0]),
            ("ceil", 1) => Math.Ceiling(n[0]),
            ("trunc", 1) => Math.Truncate(n[0]),
            ("round", 1) => Math.Round(n[0], MidpointRounding.AwayFromZero),
            ("round", 2) when Math.Abs(n[1]) <= 15 => Round(n[0], (int)n[1]),
            ("sign", 1) => Math.Sign(n[0]),
            ("exp", 1) => Math.Exp(n[0]),
            ("ln", 1) => Math.Log(n[0]),
            ("log" or "log10", 1) => Math.Log10(n[0]),
            ("log2", 1) => Math.Log2(n[0]),
            ("log", 2) => Math.Log(n[0]) / Math.Log(n[1]),
            ("sin", 1) => Math.Sin(n[0]),
            ("cos", 1) => Math.Cos(n[0]),
            ("tan", 1) => Math.Tan(n[0]),
            ("cot", 1) => 1 / Math.Tan(n[0]),
            ("sec", 1) => 1 / Math.Cos(n[0]),
            ("csc", 1) => 1 / Math.Sin(n[0]),
            ("asin" or "arcsin", 1) => Math.Asin(n[0]),
            ("acos" or "arccos", 1) => Math.Acos(n[0]),
            ("atan" or "arctan", 1) => Math.Atan(n[0]),
            ("atan2", 2) => Math.Atan2(n[0], n[1]),
            ("sinh", 1) => Math.Sinh(n[0]),
            ("cosh", 1) => Math.Cosh(n[0]),
            ("tanh", 1) => Math.Tanh(n[0]),
            ("hypot", 2) => Math.Sqrt(n[0] * n[0] + n[1] * n[1]),
            ("min", _) => n.Min(),
            ("max", _) => n.Max(),
            ("sum", _) => n.Sum(),
            ("gcd", > 1) => Integers(n)?.Aggregate(Gcd),
            ("lcm", > 1) => Integers(n)?.Aggregate((a, b) => a == 0 || b == 0 ? 0 : a / Gcd(a, b) * b),
            _ => null,
        };

        private static double Round(double value, int digits)
        {
            var scale = Math.Pow(10, digits);
            return Math.Round(value * scale, MidpointRounding.AwayFromZero) / scale;
        }

        private static double[]? Integers(double[] n) =>
            n.All(v => v == Math.Truncate(v) && Math.Abs(v) <= 9007199254740992) ? n.Select(Math.Abs).ToArray() : null;

        private static double Gcd(double a, double b)
        {
            while (b != 0) (a, b) = (b, a % b);
            return a;
        }
    }
}
