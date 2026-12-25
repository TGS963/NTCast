namespace NTCast.Views;

// The page that asks for a short alias, in the search box.
public sealed partial class PaletteWindow
{
    private const int LongestAlias = 20;

    /// <summary>What is being given an alias, and the page to go back to.</summary>
    private (string Key, string Title, Page From) aliasTarget;

    private void AskForAlias(Row row)
    {
        aliasTarget = (row.Key!, row.Title, page);
        Open(Page.Alias);
    }

    private List<Row> AliasRows(string query)
    {
        var typed = query.Trim();
        if (typed.Length > 0) return [SetAliasRow(typed)];
        if (model.AliasOf(aliasTarget.Key) is { } current) return [RemoveAliasRow(current)];
        return [];
    }

    private Row SetAliasRow(string alias) => new()
    {
        Title = $"Set alias “{alias}”", Subtitle = aliasTarget.Title, Kind = "Alias", Glyph = "\uE8AC", Hint = "Set  ↵",
        Run = _ =>
        {
            if (AliasProblem(alias) is { } problem) Status.Text = problem;
            else
            {
                model.SetAlias(aliasTarget.Key, alias);
                CloseAliasPage("Alias set");
            }
            return Task.CompletedTask;
        },
    };

    private Row RemoveAliasRow(string alias) => new()
    {
        Title = $"Remove alias “{alias}”", Subtitle = aliasTarget.Title, Kind = "Alias", Glyph = "\uE74D", Hint = "Remove  ↵",
        Run = _ =>
        {
            model.RemoveAlias(aliasTarget.Key);
            CloseAliasPage("Alias removed");
            return Task.CompletedTask;
        },
    };

    private string? AliasProblem(string alias)
    {
        if (alias.Any(char.IsWhiteSpace)) return "An alias cannot contain spaces.";
        if (alias.Length > LongestAlias) return $"An alias can be {LongestAlias} characters at most.";
        return model.AliasOwner(alias, aliasTarget.Key) is { } owner ? $"“{owner}” already has that alias." : null;
    }

    private void CloseAliasPage(string message)
    {
        Open(aliasTarget.From);
        Status.Text = message;
    }
}
