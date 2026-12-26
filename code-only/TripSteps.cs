using Microsoft.UI.Xaml;
using PlayerTrial.Trial;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;

namespace CodeOnly;

/// <summary>Whether a picture lands exactly where the next page shows it, and words roll the way they should, in both directions of reading.</summary>
internal static partial class Steps
{
    private static async Task TripAsync(Report report)
    {
        foreach (var isMirrored in (bool[])[false, true])
        {
            var name = isMirrored ? "right to left" : "left to right";
            var area = new RectInt32(0, 0, 900, 640);
            var window = new TripWindow(isMirrored);
            window.AppWindow.MoveAndResize(area);
            window.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1200);

            foreach (var words in (string[])["Short", "A name of exactly two lines", "A much longer name that takes four or five lines on a card as narrow as this one", "اسم أطول بكثير يحتاج إلى أربعة أو خمسة أسطر على بطاقة ضيقة مثل هذه"])
            {
                window.Words.Text = words;
                var atOnce = window.Words.IsTextTrimmed;
                await Task.Delay(100);
                var (measured, drawn) = window.WidthOf(words);
                report.Note($"{name}: cut off, {words.Length} letters", $"{window.Words.IsTextTrimmed} (at once {atOnce}), one line of {measured:0.0}, drawn {drawn:0.0}");
            }
            foreach (var step in (double[])[60, -60])
            {
                window.Roll(step, TimeSpan.FromSeconds(4));
                await Task.Delay(1000);
                var before = Find(window, TripWindow.Strip);
                await Task.Delay(2300);
                var after = Find(window, TripWindow.Strip);
                var moved = after.X - before.X;
                report.Check($"{name}: rolls by {step}", Math.Sign(moved) == Math.Sign(step) && Math.Abs(moved) is > 20 and < 60, $"moved {moved:0.0}, from {before} to {after}");
                window.Card.Children.RemoveAt(1);
            }

            var start = TripWindow.PlaceOf(window.From, window.Layer);
            var shown = Find(window, TripWindow.Mark);
            report.Check($"{name}: a place in the layer is the place on the screen", IsAt(shown, start), $"{Said(start)}, on the screen {Said(shown)}");
            Rect middle = default;
            var trip = await window.GoAsync(TimeSpan.FromMilliseconds(1200), _ => middle = Find(window, TripWindow.Mark));
            var landed = Find(window, TripWindow.Mark);
            window.To.Opacity = 1;
            window.Layer.Children.Clear();
            await Task.Delay(200);
            var own = Find(window, TripWindow.Mark);
            report.Note($"{name}: the place was known", $"after {trip.Layouts} layouts; at rest {Said(trip.AtRest)}, drawn then at {Said(trip.Drawn)}");
            report.Check($"{name}: half of the way", middle.Width > Math.Min(shown.Width, own.Width) && middle.Width < Math.Max(shown.Width, own.Width), $"{Said(middle)}");
            report.Check($"{name}: lands on the page's own", IsAt(landed, own) && IsAt(own, trip.AtRest), $"{Said(landed)}, its own {Said(own)}");
            Rect low = default;
            await window.FillAsync(160, TimeSpan.FromSeconds(3), () => low = Find(window, TripWindow.Strip));
            await Task.Delay(100);
            var full = Find(window, TripWindow.Strip);
            report.Check($"{name}: rises behind a wave", low.Width >= 158 && low.Height is > 60 and < 140, $"{Said(low)}");
            report.Check($"{name}: and is whole at the end", Math.Abs(full.Width - 160) < 2 && Math.Abs(full.Height - 160) < 2, $"{Said(full)}");
            await Screen.Take(area).SaveAsync(report.PathOf(isMirrored ? "131-trip.png" : "130-trip.png"));
            window.Close();
            await Task.Delay(300);
        }
    }

    private static bool IsAt(Rect one, Rect other) =>
        Math.Abs(one.X - other.X) <= 1.5 && Math.Abs(one.Y - other.Y) <= 1.5 && Math.Abs(one.Width - other.Width) <= 2 && Math.Abs(one.Height - other.Height) <= 2;

    private static string Said(Rect place) => $"{place.X:0.0},{place.Y:0.0} {place.Width:0.0}×{place.Height:0.0}";

    /// <summary>Where the window shows this colour, in its own points.</summary>
    private static Rect Find(Window window, Color colour)
    {
        var scale = window.Content.XamlRoot.RasterizationScale;
        var corner = Corner(window);
        var shot = Screen.Take(new RectInt32(corner.X, corner.Y, (int)(window.Content.XamlRoot.Size.Width * scale), (int)(window.Content.XamlRoot.Size.Height * scale)));
        var (left, top, right, bottom) = (int.MaxValue, int.MaxValue, -1, -1);
        for (var y = 0; y < shot.Height; y++)
        {
            for (var x = 0; x < shot.Width; x++)
            {
                var (red, green, blue) = shot.At(x, y);
                if (Math.Abs(red - colour.R) + Math.Abs(green - colour.G) + Math.Abs(blue - colour.B) > 24) continue;
                (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
            }
        }
        return right < 0 ? default : new Rect(left / scale, top / scale, (right - left + 1) / scale, (bottom - top + 1) / scale);
    }
}
