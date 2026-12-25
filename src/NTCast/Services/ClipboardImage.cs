using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace NTCast.Services;

/// <summary>Converts pictures between the clipboard's forms and the PNG the history stores.</summary>
internal static class ClipboardImage
{
    private const int MaximumBytes = 20 << 20;

    /// <returns>Null when there is no picture, or it is too large to keep.</returns>
    public static async Task<(byte[] Png, int Width, int Height)?> ReadPng()
    {
        var content = Clipboard.GetContent();
        if (!content.Contains(StandardDataFormats.Bitmap)) return null;
        using var source = await (await content.GetBitmapAsync()).OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(source);
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        if (output.Size > MaximumBytes) return null;
        var bytes = new byte[output.Size];
        // Encoding leaves the stream at its end, so read from the start explicitly.
        using var start = output.GetInputStreamAt(0);
        await start.ReadAsync(bytes.AsBuffer(), (uint)output.Size, InputStreamOptions.None);
        return (bytes, bitmap.PixelWidth, bitmap.PixelHeight);
    }

    /// <summary>A bottom-up 32-bit bitmap with its header.</summary>
    public static async Task<byte[]> ToDib(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var decoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
        var data = await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
        int width = (int)decoder.PixelWidth, height = (int)decoder.PixelHeight;
        var (pixels, stride) = (data.DetachPixelData(), width * 4);
        var dib = new byte[40 + pixels.Length];
        using (var writer = new BinaryWriter(new MemoryStream(dib)))
            foreach (var field in new[] { 40, width, height, 1 | (32 << 16), 0, pixels.Length, 0, 0, 0, 0 }) writer.Write(field);
        for (var y = 0; y < height; y++) Array.Copy(pixels, y * stride, dib, 40 + (height - 1 - y) * stride, stride);
        return dib;
    }
}
