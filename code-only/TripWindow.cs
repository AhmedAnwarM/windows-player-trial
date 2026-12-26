using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Numerics;
using Windows.Foundation;
using Windows.UI;

namespace CodeOnly;

/// <summary>A picture that travels from one page to a place on the next, and words that roll on a narrow card.</summary>
internal sealed partial class TripWindow : Window
{
    public static readonly Color Page = Color.FromArgb(255, 16, 20, 40), Mark = Color.FromArgb(255, 255, 120, 80), Strip = Color.FromArgb(255, 80, 120, 255);

    private readonly WriteableBitmap _picture = new(200, 100);

    public TripWindow(bool isMirrored)
    {
        var pixels = new byte[200 * 100 * 4];
        for (var index = 0; index < pixels.Length; index += 4) (pixels[index], pixels[index + 1], pixels[index + 2], pixels[index + 3]) = (Mark.B, Mark.G, Mark.R, 255);
        using (var stream = _picture.PixelBuffer.AsStream()) stream.Write(pixels);
        From = new Image { Source = _picture, Width = 100, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(40, 0, 0, 40) };
        To = new Image { MaxHeight = 80, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(300, 60, 0, 0) };
        Ground = new Grid { Background = new SolidColorBrush(Page), Children = { new Grid { Children = { To } } } };
        Around = new Grid { Children = { new Grid { Background = new SolidColorBrush(Page), Children = { From } } } };
        Words = new TextBlock { MaxLines = 2, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 16 };
        Card = new Grid { Width = 160, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 40, 40), Children = { Words } };
        Content = new Grid
        {
            FlowDirection = isMirrored ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            Background = new SolidColorBrush(Page),
            Children = { Around, Card, Layer },
        };
    }

    public Image From { get; }

    public Image To { get; }

    public Grid Ground { get; }

    public Grid Around { get; }

    public Grid Card { get; }

    public TextBlock Words { get; }

    public Canvas Layer { get; } = new() { IsHitTestVisible = false, FlowDirection = FlowDirection.LeftToRight };

    /// <summary>The next page comes a hair smaller and grows, and what the last one showed travels to its place there.</summary>
    /// <returns>How often the page was laid out before the place was known, where that is, and where it is drawn at that moment.</returns>
    public async Task<(int Layouts, Rect AtRest, Rect Drawn)> GoAsync(TimeSpan duration, Action<Image> halfway)
    {
        var start = PlaceOf(From, Layer);
        var flyer = new Image { Source = _picture, Stretch = Stretch.Uniform };
        Put(flyer, start);
        From.Opacity = 0;
        Around.Children.Add(Ground);
        var size = new ScaleTransform();
        (Ground.RenderTransform, Ground.RenderTransformOrigin) = (size, new Point(0.5, 0.5));
        var growing = new Storyboard();
        foreach (var side in (string[])["ScaleX", "ScaleY"]) Add(growing, size, side, 0.9, 1, duration);
        growing.Begin();
        To.Opacity = 0;
        To.Source = _picture;
        var (layouts, known) = (0, new TaskCompletionSource());
        To.LayoutUpdated += Laid;
        await known.Task;
        var rest = Around.TransformToVisual(Layer).TransformBounds(PlaceOf(To, Ground));
        var drawn = PlaceOf(To, Layer);
        Put(flyer, rest);
        var way = new CompositeTransform();
        flyer.RenderTransform = way;
        var board = new Storyboard();
        Add(board, way, "TranslateX", start.X - rest.X, 0, duration);
        Add(board, way, "TranslateY", start.Y - rest.Y, 0, duration);
        Add(board, way, "ScaleX", start.Width / rest.Width, 1, duration);
        Add(board, way, "ScaleY", start.Width / rest.Width, 1, duration);
        var landed = new TaskCompletionSource();
        board.Completed += (_, _) => landed.SetResult();
        board.Begin();
        await Task.Delay(duration / 2);
        halfway(flyer);
        await landed.Task;
        return (layouts, rest, drawn);

        void Laid(object? sender, object laidOut)
        {
            layouts++;
            if (!To.IsLoaded || To.ActualWidth <= 0) return;
            To.LayoutUpdated -= Laid;
            known.SetResult();
        }
    }

    /// <summary>A strip under the words that moves by so much, over and over, after a wait of half its time.</summary>
    public void Roll(double step, TimeSpan cycle)
    {
        var strip = new Canvas { Children = { new Border { Width = 20, Height = 20, Background = new SolidColorBrush(Strip) } } };
        Canvas.SetLeft(strip.Children[0], 70);
        var track = new Canvas { FlowDirection = FlowDirection.LeftToRight, Children = { strip }, Clip = new RectangleGeometry { Rect = new Rect(0, 0, 160, 20) } };
        Words.Opacity = 0;
        Card.Children.Add(track);
        ElementCompositionPreview.SetIsTranslationEnabled(strip, true);
        var visual = ElementCompositionPreview.GetElementVisual(strip);
        var roll = visual.Compositor.CreateVector3KeyFrameAnimation();
        roll.InsertKeyFrame(0, Vector3.Zero);
        roll.InsertKeyFrame(0.5f, Vector3.Zero, visual.Compositor.CreateLinearEasingFunction());
        roll.InsertKeyFrame(1, new Vector3((float)step, 0, 0), visual.Compositor.CreateLinearEasingFunction());
        (roll.Duration, roll.IterationBehavior) = (cycle, AnimationIterationBehavior.Forever);
        visual.StartAnimation("Translation", roll);
    }

    /// <summary>A square cut into narrow strips, each at its own height, that all rise together: a wave made of straight cuts.</summary>
    public Task FillAsync(double side, TimeSpan duration, Action halfway)
    {
        const int count = 16;
        var (level, wave, width) = (new TranslateTransform { Y = side }, side * 0.12, side / count);
        for (var strip = 0; strip < count; strip++)
        {
            var left = strip * width;
            var piece = new Border
            {
                Width = side,
                Height = side,
                Background = new SolidColorBrush(Strip),
                Clip = new RectangleGeometry { Rect = new Rect(left - width / 2, wave - wave * Math.Sin(2 * Math.PI * (left + width / 2) / side), 2 * width, 2 * side), Transform = level },
            };
            Canvas.SetLeft(piece, 400);
            Canvas.SetTop(piece, 200);
            Layer.Children.Add(piece);
        }
        var board = new Storyboard();
        var rise = new DoubleAnimation { From = side, To = -2 * wave, Duration = new Duration(duration), EnableDependentAnimation = true };
        Storyboard.SetTarget(rise, level);
        Storyboard.SetTargetProperty(rise, "Y");
        board.Children.Add(rise);
        var done = new TaskCompletionSource();
        board.Completed += (_, _) => done.SetResult();
        board.Begin();
        _ = LookAsync();
        return done.Task;

        async Task LookAsync()
        {
            await Task.Delay(duration / 2);
            halfway();
        }
    }

    /// <summary>The words' own width on one line, and what a copy of them on a canvas takes.</summary>
    public (double Measured, double Drawn) WidthOf(string words)
    {
        var copy = new TextBlock { Text = words, FontSize = 16, TextWrapping = TextWrapping.NoWrap };
        copy.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var measured = copy.DesiredSize.Width;
        Layer.Children.Add(copy);
        Layer.UpdateLayout();
        var drawn = copy.ActualWidth;
        Layer.Children.Remove(copy);
        return (measured, drawn);
    }

    public static Rect PlaceOf(FrameworkElement part, UIElement inside) => part.TransformToVisual(inside).TransformBounds(new Rect(0, 0, part.ActualWidth, part.ActualHeight));

    private void Put(Image flyer, Rect place)
    {
        (flyer.Width, flyer.Height) = (place.Width, place.Height);
        Canvas.SetLeft(flyer, place.X);
        Canvas.SetTop(flyer, place.Y);
        if (flyer.Parent is null) Layer.Children.Add(flyer);
    }

    private static void Add(Storyboard board, DependencyObject what, string property, double from, double to, TimeSpan duration)
    {
        var change = new DoubleAnimation { From = from, To = to, Duration = new Duration(duration) };
        Storyboard.SetTarget(change, what);
        Storyboard.SetTargetProperty(change, property);
        board.Children.Add(change);
    }
}
