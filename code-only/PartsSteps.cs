using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PlayerTrial.Trial;
using Windows.UI;

namespace CodeOnly;

/// <summary>Small parts of a page: room between hidden parts, a drawing that goes on under the next part, a drawing with lines, parts in a text.</summary>
internal static partial class Steps
{
    private const string Drawing = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 200"><path fill="#ff0000" d="M0 0h100v100H0z"/><path fill="#0000ff" fill-opacity="0.5" d="M0 100h100v100H0z"/></svg>
        """;

    private static async Task PartsAsync(Report report)
    {
        var (red, green, page) = (Color.FromArgb(255, 200, 40, 40), Color.FromArgb(255, 40, 160, 60), Color.FromArgb(255, 20, 20, 40));
        var column = new StackPanel { Spacing = 20, Children = { Block(30), Block(30), Block(30) } };
        column.Children[1].Visibility = Visibility.Collapsed;

        // Twice as high as the room it is given, and wider than the page: its end stays in sight.
        var behind = new Border { Background = new SolidColorBrush(green), Width = 1400, Height = 160 };
        var room = new Grid { Height = 80, Children = { new Canvas { Children = { behind } } } };
        room.SizeChanged += (_, _) => Canvas.SetLeft(behind, room.ActualWidth - 1400);
        var next = new Border { Background = new SolidColorBrush(red), Width = 100, Height = 30, HorizontalAlignment = HorizontalAlignment.Left };

        var file = report.PathOf("drawing.svg");
        await File.WriteAllTextAsync(file, Drawing);
        var drawing = new SvgImageSource(new Uri(file)) { RasterizePixelHeight = 200 };
        var opened = "nothing";
        drawing.Opened += (_, _) => opened = "opened";
        drawing.OpenFailed += (_, failed) => opened = $"{failed.Status}";
        var picture = new Image { Source = drawing, Height = 100, HorizontalAlignment = HorizontalAlignment.Left };

        var pixels = new WriteableBitmap(100, 50);
        var faded = new byte[100 * 50 * 4];
        for (var at = 0; at < faded.Length; at += 4) (faded[at + 2], faded[at + 3]) = ((byte)(at / 4 % 100 * 255 / 99), (byte)(at / 4 % 100 * 255 / 99));
        faded.CopyTo(pixels.PixelBuffer);
        pixels.Invalidate();
        var fades = new Image { Source = pixels, Width = 100, Height = 50, HorizontalAlignment = HorizontalAlignment.Left };

        var pill = new Border { Background = new SolidColorBrush(red), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1, 6, 1), Child = new TextBlock { Text = "4K", FontSize = 12 } };
        var words = new Paragraph { Inlines = { new Run { Text = "1999 · 2 h " }, new InlineUIContainer { Child = pill } } };
        var line = new RichTextBlock { Blocks = { words }, FontSize = 18 };

        var glass = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0), Opacity = 0.5 };
        glass.GradientStops.Add(new Microsoft.UI.Xaml.Media.GradientStop { Offset = 0, Color = red });
        glass.GradientStops.Add(new Microsoft.UI.Xaml.Media.GradientStop { Offset = 1, Color = red });
        var band = new Border { Background = glass, Height = 40 };

        var window = new Window
        {
            Title = "Parts",
            Content = new Grid { Background = new SolidColorBrush(page), RequestedTheme = ElementTheme.Dark, Children = { new ScrollViewer { Content = new StackPanel { Children = { room, next, column, picture, fades, line, band } } } } },
        };
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        await PictureAsync(report, "60-parts.png");
        report.Check("a hidden part leaves no room", Math.Abs(column.ActualHeight - 80) < 1, $"{column.ActualHeight:0}");
        var (x, y) = Middle(window, next);
        report.Check("the next part lies over it", IsNear(ColourAt(x, y), red), $"{ColourAt(x, y)}");
        report.Check("and it goes on beside", IsNear(ColourAt(x + Scaled(window, 400), y), green), $"{ColourAt(x + Scaled(window, 400), y)}");
        (x, y) = Middle(window, picture);
        report.Check("a drawing with lines", opened == "opened" && IsNear(ColourAt(x, y - Scaled(window, 25)), Color.FromArgb(255, 255, 0, 0)), $"{opened}, {picture.ActualWidth:0} by {picture.ActualHeight:0}, {ColourAt(x, y - Scaled(window, 25))} {ColourAt(x, y + Scaled(window, 25))}");
        (x, y) = Middle(window, fades);
        report.Note("a picture that fades", $"{ColourAt(x - Scaled(window, 45), y)} {ColourAt(x, y)} {ColourAt(x + Scaled(window, 45), y)}");
        (x, y) = Middle(window, pill);
        report.Check("a part in a text", pill.ActualHeight > 10 && line.ActualHeight < 40, $"{pill.ActualWidth:0} by {pill.ActualHeight:0} in a line of {line.ActualHeight:0}");
        (x, y) = Middle(window, band);
        report.Check("a half see-through colour", IsNear(ColourAt(x, y), Color.FromArgb(255, 110, 30, 40)), $"{ColourAt(x, y)}");
        window.Close();

        static Border Block(double height) => new() { Height = height, Width = 40, Background = new SolidColorBrush(Color.FromArgb(255, 90, 90, 90)), HorizontalAlignment = HorizontalAlignment.Left };
    }
}
