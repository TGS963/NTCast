using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using NTCast.Services;

namespace NTCast.Views;

// Icons load as rows come into view.
public sealed partial class PaletteWindow
{
    private async void OnRowShown(ListViewBase sender, ContainerContentChangingEventArgs e)
    {
        if (e.InRecycleQueue || e.Item is not Row { Icon: null } row) return;
        try
        {
            if (model.Icon(row.Item) is not { } loading || await loading is not { } pixels) return;
            var bitmap = new WriteableBitmap(pixels.Width, pixels.Height);
            using (var stream = bitmap.PixelBuffer.AsStream()) stream.Write(pixels.Bgra);
            row.Icon = bitmap;
        }
        catch (Exception error) { Log.Write(error); }
    }
}
