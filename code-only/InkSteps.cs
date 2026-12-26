using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using PlayerTrial.Trial;
using Windows.Graphics;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace CodeOnly;

/// <summary>Whether a drawing can be uncovered along a line, sharp and the same as the drawing itself, and what else the compositor moves.</summary>
internal static partial class Steps
{
    private static async Task InkAsync(Report report)
    {
        var area = new RectInt32(0, 0, 1000, 740);
        var window = new InkWindow();
        window.AppWindow.MoveAndResize(area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        report.Note("the pen's pieces", $"{window.Pieces}");
        await Screen.Take(area).SaveAsync(report.PathOf("120-ink.png"));
        report.Check("nothing is uncovered yet, shortened strokes", Uncovered(window, window.Covered) == 0, $"{Uncovered(window, window.Covered)} points");
        report.Check("nothing is uncovered yet, strokes without width", Uncovered(window, window.Sure) == 0, $"{Uncovered(window, window.Sure)} points");

        // The colours of the line at eight places around the box, for four places of a quarter of it.
        foreach (var offset in (float[])[0, 0.25f, 0.5f, 0.9f, 1.4f])
        {
            (window.Line!.TrimStart, window.Line.TrimEnd, window.Line.TrimOffset) = (0, 0.25f, offset);
            await Task.Delay(200);
            report.Note($"a quarter of the box from {offset}", Around(window));
        }
        await Screen.Take(area).SaveAsync(report.PathOf("121-ink.png"));

        var compositor = window.Compositor;
        var way = compositor.CreateScalarKeyFrameAnimation();
        way.InsertKeyFrame(1, 1, compositor.CreateCubicBezierEasingFunction(new Vector2(1 / 3f, 0), new Vector2(2 / 3f, 1)));
        way.Duration = TimeSpan.FromSeconds(1.6);
        // Around once and a bit: the end runs ahead, then the start follows.
        var end = compositor.CreateScalarKeyFrameAnimation();
        end.InsertKeyFrame(0, 0.04f);
        end.InsertKeyFrame(0.5f, 1);
        end.InsertKeyFrame(1, 0.04f);
        end.Duration = TimeSpan.FromSeconds(1.8);
        var turn = compositor.CreateScalarKeyFrameAnimation();
        turn.InsertKeyFrame(0, 0);
        turn.InsertKeyFrame(0.5f, 0);
        turn.InsertKeyFrame(1, 1.16f);
        turn.Duration = TimeSpan.FromSeconds(1.8);
        var grow = compositor.CreateVector3KeyFrameAnimation();
        grow.InsertKeyFrame(0, new Vector3(0, 0, 1));
        grow.InsertKeyFrame(1, Vector3.One);
        (grow.Duration, grow.DelayTime, grow.DelayBehavior) = (TimeSpan.FromMilliseconds(150), TimeSpan.FromSeconds(1.5), AnimationDelayBehavior.SetInitialValueBeforeDelay);
        var mark = ElementCompositionPreview.GetElementVisual(window.Mark);
        mark.CenterPoint = new Vector3(50, 50, 0);
        var done = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        var hasEnded = false;
        done.Completed += (_, _) => hasEnded = true;
        window.Pen.StartAnimation("Way", way);
        window.Line!.StartAnimation("TrimEnd", end);
        window.Line.StartAnimation("TrimOffset", turn);
        mark.StartAnimation("Scale", grow);
        done.End();
        // The program is busy, as while it builds its pages.
        Thread.Sleep(800);
        var midway = Screen.Take(area);
        await midway.SaveAsync(report.PathOf("122-ink.png"));
        var half = Uncovered(window, window.Sure);
        await Task.Delay(300);
        report.Note("still drawing", $"{half} points while the program was busy, then {Uncovered(window, window.Sure)}");
        report.Check("the drawing goes on while the program is busy", half > 1000, $"{half} points");
        await Task.Delay(1500);
        report.Check("its end is told", hasEnded, "");
        await Screen.Take(area).SaveAsync(report.PathOf("123-ink.png"));
        Same(report, window, "shortened strokes", 20, 20, window.Covered, 1);
        Same(report, window, "strokes without width", 20, 20, window.Sure, 1);
        Same(report, window, "twice the size", 20, 140, window.Large, 2);
        report.Check("a mark grew", IsNear(ColourAt(ScreenX(window, 290), ScreenY(window, 610)), InkWindow.Left), "");
        report.Note("a round glow, its middle and near its edge", $"{ColourAt(ScreenX(window, 430), ScreenY(window, 610))}, {ColourAt(ScreenX(window, 475), ScreenY(window, 610))}");
        window.Close();
        await SoundAsync(report);
    }

    /// <summary>A short sound of the program's own, quieter than full, and not in Windows' media panel.</summary>
    private static async Task SoundAsync(Report report)
    {
        var file = report.PathOf("tone.wav");
        const int rate = 44100;
        var samples = new short[rate / 2];
        for (var sample = 0; sample < samples.Length; sample++) samples[sample] = (short)(6000 * Math.Sin(sample * 2 * Math.PI * 440 / rate));
        using (var writer = new BinaryWriter(File.Create(file)))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + samples.Length * 2);
            writer.Write("WAVEfmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(samples.Length * 2);
            foreach (var sample in samples) writer.Write(sample);
        }
        List<string> heard = [];
        using var player = new MediaPlayer { Volume = 0.8, AudioCategory = MediaPlayerAudioCategory.SoundEffects };
        player.CommandManager.IsEnabled = false;
        player.MediaOpened += (_, _) => heard.Add("opened");
        player.MediaEnded += (_, _) => heard.Add("ended");
        player.MediaFailed += (_, failure) => heard.Add($"failed: {failure.Error}");
        player.Source = MediaSource.CreateFromUri(new Uri(file));
        player.Play();
        await Task.Delay(2500);
        report.Note("a sound (these machines have no speakers)", string.Join(", ", heard));
    }

    private static int ScreenX(Window window, double x) => Corner(window).X + Scaled(window, x);

    private static int ScreenY(Window window, double y) => Corner(window).Y + Scaled(window, y);

    private static Place Corner(Window window)
    {
        var corner = new Place();
        ClientToScreen(WinRT.Interop.WindowNative.GetWindowHandle(window), ref corner);
        return corner;
    }

    /// <summary>How many points inside the place aren't the page's colour.</summary>
    private static int Uncovered(InkWindow window, FrameworkElement place)
    {
        var at = place.TransformToVisual(window.Root).TransformPoint(new(0, 0));
        var picture = Screen.Take(new RectInt32(ScreenX(window, at.X), ScreenY(window, at.Y), (int)InkWindow.RibbonWidth, (int)InkWindow.RibbonHeight));
        var points = 0;
        for (var y = 0; y < (int)InkWindow.RibbonHeight; y++)
        {
            for (var x = 0; x < (int)InkWindow.RibbonWidth; x++)
            {
                var (red, green, blue) = picture.At(x, y);
                if (!IsNear(Windows.UI.Color.FromArgb(255, red, green, blue), InkWindow.Page)) points++;
            }
        }
        return points;
    }

    /// <summary>What was uncovered against the drawing itself, point by point.</summary>
    private static void Same(Report report, InkWindow window, string name, double x, double y, FrameworkElement place, int size)
    {
        var at = place.TransformToVisual(window.Root).TransformPoint(new(0, 0));
        var (width, height) = ((int)InkWindow.RibbonWidth * size, (int)InkWindow.RibbonHeight * size);
        var own = Screen.Take(new RectInt32(ScreenX(window, x), ScreenY(window, y), width, height));
        var shown = Screen.Take(new RectInt32(ScreenX(window, at.X), ScreenY(window, at.Y), width, height));
        var (other, most) = (0, 0);
        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var (one, two) = (own.At(column, row), shown.At(column, row));
                var apart = Math.Max(Math.Abs(one.Item1 - two.Item1), Math.Max(Math.Abs(one.Item2 - two.Item2), Math.Abs(one.Item3 - two.Item3)));
                if (apart > 12) other++;
                most = Math.Max(most, apart);
            }
        }
        report.Check($"uncovered, it is the drawing itself: {name}", other < 200 * size, $"{other} points of {width * height} differ, at most by {most}");
    }

    /// <summary>What is on the box's line at eight places: the middle of its sides and its corners, from the top left on.</summary>
    private static string Around(InkWindow window)
    {
        (string Name, double X, double Y)[] places =
        [
            ("top", 60, 0), ("top right", 111.2, 8.8), ("right", 120, 45), ("bottom right", 111.2, 81.2), ("bottom", 60, 90), ("bottom left", 8.8, 81.2), ("left", 0, 45),
            ("top left", 8.8, 8.8),
        ];
        return string.Join(", ", places.Where(place => !IsNear(ColourAt(ScreenX(window, 30 + place.X), ScreenY(window, 570 + place.Y)), InkWindow.Page)).Select(place => place.Name));
    }
}
