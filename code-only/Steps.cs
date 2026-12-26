using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;
using WinRT;

namespace CodeOnly;

/// <summary>Uses the window as a person does, and looks at the screen for the answer.</summary>
internal static partial class Steps
{
    private static readonly RectInt32 Area = new(20, 20, 960, 600);

    public static async Task RunAsync(MainWindow window, Report report)
    {
        try
        {
            window.AppWindow.MoveAndResize(Area);
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1500);
            await LookAsync(window, report);
        }
        catch (Exception error)
        {
            report.Fail("the steps", error.ToString());
        }
        window.Close();
        Application.Current.Exit();
    }

    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    private static async Task LookAsync(MainWindow window, Report report)
    {
        await PictureAsync(report, "1-start.png");
        window.Page.RequestedTheme = ElementTheme.Dark;
        await Task.Delay(400);
        var dark = PageColour(window);
        report.Check("dark theme", IsNear(dark, Look.DarkPage), $"{dark}");
        await PictureAsync(report, "2-dark.png");
        window.Page.RequestedTheme = ElementTheme.Light;
        await Task.Delay(400);
        var light = PageColour(window);
        report.Check("light theme", IsNear(light, Look.LightPage), $"{light}");

        var (x, y) = Middle(window, window.Press);
        var resting = ColourAt(x - Scaled(window, 30), y);
        report.Check("the button's own look", IsNear(resting, Look.Resting), $"{resting}");
        await Screen.ClickAsync(x, y);
        await Task.Delay(400);
        var hovered = ColourAt(x - Scaled(window, 30), y);
        report.Check("a real click", window.Presses == 1, $"{window.Presses} press");
        report.Check("its look under the pointer", IsNear(hovered, Look.Hovered), $"{hovered}");
        await PictureAsync(report, "3-light-hover.png");

        report.Check("a row of 20,000 cards", window.Factory.Made is > 3 and < 60, $"{window.Factory.Made} cards made for a full window");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var step = 1; step <= 60; step++)
        {
            window.Scroller.ChangeView(step * 400, null, null, true);
            await Task.Delay(16);
        }
        await Task.Delay(400);
        report.Check("scrolling it reuses cards", window.Factory.Made < 80, $"{window.Factory.Made} cards made after 24,000 pixels, {watch.ElapsedMilliseconds} ms");
        await PictureAsync(report, "4-scrolled.png");

        window.Scroller.ChangeView(0, null, null, true);
        window.Page.FlowDirection = FlowDirection.RightToLeft;
        await Task.Delay(600);
        var (mirrored, _) = Middle(window, window.Press);
        report.Check("right to left", mirrored > Area.X + Area.Width / 2, $"the button moved from {x} to {mirrored}");
        await PictureAsync(report, "5-right-to-left.png");

        window.Press.Focus(FocusState.Programmatic);
        await Screen.PressAsync((char)0x09);
        await Task.Delay(300);
        var focused = FocusManager.GetFocusedElement(window.Content.XamlRoot);
        report.Check("Tab moves on", focused is FrameworkElement element && element != window.Press, $"{focused?.GetType().Name}");
        await PictureAsync(report, "6-keyboard.png");
    }

    private static Task PictureAsync(Report report, string name) => Screen.Take(Area).SaveAsync(report.PathOf(name));

    private static int Scaled(MainWindow window, double length) => (int)(length * window.Content.XamlRoot.RasterizationScale);

    private static (int X, int Y) Middle(MainWindow window, FrameworkElement element)
    {
        var point = element.TransformToVisual(null).TransformPoint(new Point(element.ActualWidth / 2, element.ActualHeight / 2));
        var corner = new Place();
        ClientToScreen(WinRT.Interop.WindowNative.GetWindowHandle(window), ref corner);
        return (corner.X + Scaled(window, point.X), corner.Y + Scaled(window, point.Y));
    }

    private static Color PageColour(MainWindow window)
    {
        var (x, y) = Middle(window, window.Press);
        return ColourAt(x + Scaled(window, 400), y);
    }

    private static Color ColourAt(int x, int y)
    {
        var (red, green, blue) = Screen.Take(new RectInt32(x, y, 1, 1)).At(0, 0);
        return Color.FromArgb(255, red, green, blue);
    }

    private static bool IsNear(Color one, Color other) =>
        Math.Abs(one.R - other.R) < 8 && Math.Abs(one.G - other.G) < 8 && Math.Abs(one.B - other.B) < 8;

    private struct Place
    {
        public int X;
        public int Y;
    }

    /// <summary>Turns a place in a window into a place on the screen.</summary>
    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClientToScreen(nint window, ref Place place);
}
