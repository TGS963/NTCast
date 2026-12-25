namespace NTCast.Services;

/// <summary>What settings.json holds. A missing field keeps its default and an impossible value is corrected.</summary>
internal sealed record Settings
{
    public const string FileName = "settings.json";
    public const string DefaultHotkey = "Alt+Space";
    public const string SystemAppearance = "System", LightAppearance = "Light", DarkAppearance = "Dark";
    public const int MinimumHistoryDays = 1, MaximumHistoryDays = 365;
    public const int MinimumHistoryItems = 10, MaximumHistoryItems = 5000;

    public static IReadOnlyList<string> Appearances { get; } = [SystemAppearance, LightAppearance, DarkAppearance];

    /// <summary>The preferred shortcut. Another one is in use while a different program owns this one.</summary>
    public string Hotkey { get; init => field = value ?? DefaultHotkey; } = DefaultHotkey;

    public bool ClipboardHistory { get; init; } = true;

    public int HistoryDays { get; init => field = Math.Clamp(value, MinimumHistoryDays, MaximumHistoryDays); } = 30;

    public int HistoryItems { get; init => field = Math.Clamp(value, MinimumHistoryItems, MaximumHistoryItems); } = 500;

    public string Appearance { get; init => field = KnownAppearance(value); } = SystemAppearance;

    private static string KnownAppearance(string? text) =>
        Appearances.FirstOrDefault(name => name.Equals(text, StringComparison.OrdinalIgnoreCase)) ?? SystemAppearance;
}
