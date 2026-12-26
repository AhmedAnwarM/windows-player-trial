using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using PlayerTrial.Trial;
using Windows.Graphics.Imaging;

namespace CodeOnly;

/// <summary>Reads pictures, and a part of one. Each is 80 by 40: red, green, blue and nothing in its four quarters.</summary>
internal static partial class Steps
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAFAAAAAoCAYAAABpYH0BAAAAgUlEQVR4nO3ZsQ3DQAwEQVL99/zuQMkEegM7FRwWzLhn5szF9up1M8/XA/5dAVEBUQFRAVEBUQFRAVEBUQFRAVEBUQFRAVEBUQFRAVEBUQHRzpzLvw67Xy940wWiAqICogKiAqICogKiAqICogKiAqICogKiAqICogKiAqICogKiH4frBU1nL85JAAAAAElFTkSuQmCC";
    private const string WebP = "UklGRjoAAABXRUJQVlA4TC0AAAAvT8AJEB8gEEjaH3qN+RcQFPk/2vwH8KWASIDEk570pI1MjOj/BBwOulcY6B4A";
    private const string WebPLossy = "UklGRuIAAABXRUJQVlA4WAoAAAAQAAAATwAAJwAAQUxQSBcAAAABDzD/ERGCTNom/k3XwfZG9H8C+hKsBwBWUDggpAAAABAIAJ0BKlAAKAA+bS6RRaQioZiO/ABABsSgDRBcD+AfgBtW3APwl/ZXjAfED+AfhXd/92AfysDubJ9hxhSkFHXRCdhtbLRzTygA/vCbEPSajMwR/4SDn+Pd74jvBf/5odN6gpcpK43Yg/I6vysO5nh5mDzbDR7sH/xkvfB5LXMA0/TeTh29EcK1l65uNrXNtQaSQtn/Aj3/0TeBchUqUMdoAAAA";

    private static async Task PicturesAsync(Report report)
    {
        foreach (var (name, picture) in ((string, string)[])[("PNG", Png), ("WebP", WebP), ("WebP with loss", WebPLossy)])
        {
            try
            {
                using var shown = Opened(picture);
                var image = new BitmapImage { DecodePixelHeight = 20 };
                await image.SetSourceAsync(shown);
                report.Check($"{name} to show", image.PixelWidth > 0, $"{image.PixelWidth} by {image.PixelHeight}");
            }
            catch (Exception error)
            {
                report.Check($"{name} to show", false, $"{error.GetType().Name} {error.HResult:X8}");
            }
            try
            {
                using var read = Opened(picture);
                var decoder = await BitmapDecoder.CreateAsync(read);
                // Half as large, then its green quarter.
                var part = new BitmapTransform { ScaledWidth = 40, ScaledHeight = 20, InterpolationMode = BitmapInterpolationMode.Fant, Bounds = new BitmapBounds { X = 20, Y = 0, Width = 20, Height = 10 } };
                var pixels = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, part, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
                var middle = (5 * 20 + 10) * 4;
                report.Check($"{name}: made smaller, then cut", pixels.Length == 800 && pixels[middle] < 40 && pixels[middle + 1] > 180 && pixels[middle + 2] < 40 && pixels[middle + 3] == 255, $"{pixels.Length} bytes, {pixels[middle]} {pixels[middle + 1]} {pixels[middle + 2]} {pixels[middle + 3]}");
                var whole = new BitmapTransform { ScaledWidth = 80, ScaledHeight = 40 };
                var all = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Rgba8, BitmapAlphaMode.Straight, whole, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
                var empty = (30 * 80 + 60) * 4;
                report.Note($"{name}: red first", $"{all[0]} {all[1]} {all[2]} {all[3]}, nothing {all[empty + 3]}");
                foreach (var alpha in (BitmapAlphaMode[])[BitmapAlphaMode.Straight, BitmapAlphaMode.Premultiplied])
                {
                    all = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, alpha, whole, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
                    var blue = 30 * 80 * 4;
                    report.Check($"{name}: blue first, {alpha}", all[2] > 180 && all[0] < 40 && all[blue] > 180 && all[blue + 2] < 40 && all[3] == 255 && all[empty + 3] == 0, $"red {all[0]} {all[1]} {all[2]} {all[3]}, blue {all[blue]} {all[blue + 1]} {all[blue + 2]}, nothing {all[empty + 3]}");
                }
                var made = new WriteableBitmap(20, 10);
                pixels.CopyTo(made.PixelBuffer);
                made.Invalidate();
                report.Check($"{name}: a picture from pixels", made.PixelBuffer.ToArray()[middle + 1] == pixels[middle + 1], $"{made.PixelWidth} by {made.PixelHeight}");
            }
            catch (Exception error)
            {
                report.Check($"{name} to read", false, $"{error.GetType().Name} {error.HResult:X8}");
            }
        }
    }

    private static Windows.Storage.Streams.IRandomAccessStream Opened(string picture) =>
        new MemoryStream(Convert.FromBase64String(picture), writable: false).AsRandomAccessStream();
}
