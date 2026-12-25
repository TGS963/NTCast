namespace NTCast.Views;

/// <summary>NTCast's own commands. These are listed before anything is typed.</summary>
internal static class NTCastCommands
{
    public static readonly Command[] All =
    [
        new("clipboard", "Clipboard History", "\uE77F", ["paste", "copied"]),
        new("snippets", "Snippets", "\uE943", ["text", "templates"]),
        new("new-snippet", "Create Snippet", "\uE710", ["new", "add"]),
        new("windows", "Switch Window", "\uE737", ["windows", "open", "tasks"]),
        new("settings", "NTCast Settings", "\uE713", ["preferences", "options", "hotkey"]),
        new("hidden", "Hidden Apps", "\uED1A", ["hide", "restore", "unhide"]),
        new("clear-clipboard", "Clear Clipboard History", "\uE74D", ["delete", "erase"]),
        new("data", "Open NTCast’s Data Folder", "\uE8B7", ["files", "storage"]),
        new("quit", "Quit NTCast", "\uE7E8", ["exit", "close"]),
    ];
}
