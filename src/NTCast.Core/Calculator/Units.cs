// The unit table (units.txt) is taken from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): CalcUnitCatalog.swift.
using System.Globalization;

namespace NTCast.Core.Calc;

/// <param name="Offset">Added after scaling, for temperatures measured from a different zero.</param>
public sealed record Unit(string Symbol, string Name, string Category, double Factor, double Offset = 0);

public static class Units
{
    private static readonly Dictionary<string, Unit> Table = Load();
    private static readonly int LongestName = Table.Keys.Max(k => k.Length);

    /// <summary>What a bare quantity such as "5ft" converts to.</summary>
    private static readonly Dictionary<string, string> Companions = new()
    {
        ["mm"] = "in", ["cm"] = "in", ["m"] = "ft", ["km"] = "mi", ["in"] = "cm", ["ft"] = "m", ["yd"] = "m", ["mi"] = "km",
        ["g"] = "oz", ["kg"] = "lb", ["oz"] = "g", ["lb"] = "kg", ["st"] = "kg", ["°C"] = "°F", ["°F"] = "°C",
        ["s"] = "min", ["min"] = "hr", ["hr"] = "min", ["day"] = "hr", ["week"] = "day", ["mo"] = "day", ["yr"] = "day",
        ["mL"] = "fl oz", ["L"] = "gal", ["gal"] = "L", ["cup"] = "mL", ["tbsp"] = "mL", ["tsp"] = "mL", ["fl oz"] = "mL",
        ["km/h"] = "mph", ["mph"] = "km/h", ["m²"] = "ft2", ["ft²"] = "m2", ["acre"] = "ha", ["ha"] = "acre",
        ["MB"] = "MiB", ["GB"] = "GiB", ["TB"] = "TiB", ["MiB"] = "MB", ["GiB"] = "GB", ["TiB"] = "TB",
    };

    /// <summary>Exact case first, so MW and mW stay apart; then any case.</summary>
    public static Unit? Find(string name) => Table.GetValueOrDefault(name) ?? Table.GetValueOrDefault(name.ToLowerInvariant());

    public static Unit? Companion(Unit unit) => Companions.TryGetValue(unit.Symbol, out var name) ? Find(name) : null;

    /// <summary>The longest unit name starting at a position and ending on a word boundary.</summary>
    public static (Unit Unit, int Length)? At(string text, int start)
    {
        for (var length = Math.Min(LongestName, text.Length - start); length > 0; length--)
        {
            var end = start + length;
            if (end < text.Length && char.IsLetterOrDigit(text[end]) && char.IsLetterOrDigit(text[end - 1])) continue;
            if (char.IsWhiteSpace(text[end - 1])) continue;
            if (Find(text.Substring(start, length)) is { } unit) return (unit, length);
        }
        return null;
    }

    private static Dictionary<string, Unit> Load()
    {
        var table = new Dictionary<string, Unit>(StringComparer.Ordinal);
        using var reader = new StreamReader(typeof(Units).Assembly.GetManifestResourceStream("units.txt")!);
        var category = "";
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0) continue;
            var fields = line.Split('|');
            if (fields.Length == 1) { category = line; continue; }
            double Number(int i) => double.Parse(fields[i], CultureInfo.InvariantCulture);
            var unit = new Unit(fields[0], fields[1], category, Number(2), fields.Length > 4 ? Number(4) : 0);
            foreach (var name in fields[3].Split(',')) table[name] = unit;
        }
        return table;
    }
}
