using Microsoft.UI.Xaml;
using NTCast.Core.Snippets;

namespace NTCast.Views;

// The page where a snippet is written.
public sealed partial class PaletteWindow
{
    private Snippet? edited;

    private void Edit(Snippet? snippet)
    {
        edited = snippet;
        EditorTitle.Text = snippet is null ? "New snippet" : "Edit snippet";
        (NameBox.Text, KeywordBox.Text, TextBox.Text) = (snippet?.Name ?? "", snippet?.Keyword ?? "", snippet?.Text ?? "");
        Open(Page.Editor);
        // The boxes cannot take focus until they have been laid out.
        DispatcherQueue.TryEnqueue(() => NameBox.Focus(FocusState.Programmatic));
    }

    private void OnSave(object sender, RoutedEventArgs e) => SaveSnippet();

    private void SaveSnippet()
    {
        string name = NameBox.Text.Trim(), keyword = KeywordBox.Text.Trim(), text = TextBox.Text.ReplaceLineEndings("\n");
        Status.Text = name.Length == 0 ? "Give the snippet a name."
            : text.Length == 0 ? "The snippet has no text yet."
            : keyword.Length == 1 || keyword.Any(char.IsWhiteSpace) ? "A keyword needs two or more characters and no spaces."
            : model.KeywordOwner(keyword, edited) is { } owner ? $"“{owner.Name}” already uses that keyword."
            : "";
        if (Status.Text.Length > 0) return;
        model.SaveSnippet(new Snippet(edited?.Id ?? Guid.NewGuid().ToString("N"), name, text, keyword.Length == 0 ? null : keyword));
        Open(Page.Snippets);
        Status.Text = "Saved";
    }
}
