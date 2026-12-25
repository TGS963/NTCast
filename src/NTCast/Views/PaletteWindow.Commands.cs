namespace NTCast.Views;

// What happens when a command is chosen.
public sealed partial class PaletteWindow
{
    private async Task RunCommand(Command command)
    {
        if (command.Perform is null) await RunNTCastCommand(command.Id);
        else await RunSystemCommand(command, command.Perform);
    }

    private async Task RunNTCastCommand(string id)
    {
        switch (id)
        {
            case "clipboard": Open(Page.Clipboard); break;
            case "clear-clipboard": await ClearHistory(); break;
            case "snippets": Open(Page.Snippets); break;
            case "new-snippet": Edit(null); break;
            case "windows": Open(Page.Windows); break;
            case "hidden": Open(Page.Hidden); break;
            case "settings": OpenSettings(); break;
            case "data": OpenDataFolder(); break;
            case "quit": App.Quit(); break;
        }
    }

    private async Task ClearHistory()
    {
        var question = new Question("Clear clipboard history?", "Pinned clips stay. The rest cannot be brought back.", "Clear");
        if (await Confirm(question)) model.ClearHistory();
    }

    private void OpenSettings()
    {
        Dismiss();
        App.ShowSettings();
    }

    private void OpenDataFolder()
    {
        Dismiss();
        System.Diagnostics.Process.Start("explorer.exe", [Services.Storage.Folder]);
    }

    private async Task RunSystemCommand(Command command, Func<Task> perform)
    {
        if (command.AskFirst is { } question && !await Confirm(question)) return;
        Dismiss();
        await perform();
    }
}
