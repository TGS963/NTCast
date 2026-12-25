namespace NTCast.Core.Calc;

public static partial class Calculator
{
    /// <summary>Speed over time: "60 mph * 2.5 hours" is a distance, "100 km / 2 h" is a speed.</summary>
    private static class Rates
    {
        private const double SecondsPerHour = 3600;

        public static Value? Distance(Value left, Value right)
        {
            var (speed, time) = left.Unit?.Category == "speed" ? (left, right) : (right, left);
            if (speed.Unit?.Category != "speed" || time.Unit?.Category != "time") return null;

            var unit = Units.Find(DistanceName(speed.Unit))!;
            var meters = speed.Number * speed.Unit.Factor * time.Number * time.Unit.Factor;
            return new Value(meters / unit.Factor, unit);
        }

        /// <summary>A length divided by a time is a speed; divided by a speed, a time.</summary>
        public static Value? Quotient(Value left, Value right)
        {
            if (left.Unit?.Category != "length" || right.Unit is null) return null;
            var meters = left.Number * left.Unit.Factor;

            if (right.Unit.Category == "time")
            {
                var unit = Units.Find(SpeedName(left.Unit))!;
                return new Value(meters / (right.Number * right.Unit.Factor) / unit.Factor, unit);
            }
            if (right.Unit.Category != "speed") return null;

            var hours = Units.Find("hr")!;
            return new Value(meters / (right.Number * right.Unit.Factor) / SecondsPerHour, hours);
        }

        private static string DistanceName(Unit speed) => speed.Symbol switch
        {
            "km/h" or "km/s" => "km",
            "mph" => "mi",
            "kn" => "nmi",
            "ft/s" or "ft/min" => "ft",
            "in/s" => "in",
            _ => "m",
        };

        private static string SpeedName(Unit length) => length.Symbol switch
        {
            "km" => "km/h",
            "mi" => "mph",
            _ => "m/s",
        };
    }
}
