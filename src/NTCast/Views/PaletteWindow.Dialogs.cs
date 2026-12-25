using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace NTCast.Views;

// Asking before doing something that cannot be undone.
public sealed partial class PaletteWindow
{
    private ContentDialog? dialog;

    private bool IsDialogOpen => dialog is not null;

    /// <summary>Cancel is the default, so a stray Enter does nothing.</summary>
    private async Task<bool> Confirm(Question question)
    {
        if (dialog is not null) return false;
        dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, RequestedTheme = App.Theme, Title = question.Title, Content = question.Content,
            PrimaryButtonText = question.YesButton, CloseButtonText = "Cancel", DefaultButton = ContentDialogButton.Close,
        };
        try { return await dialog.ShowAsync() == ContentDialogResult.Primary; }
        finally
        {
            dialog = null;
            SearchBox.Focus(FocusState.Programmatic);
        }
    }
}
