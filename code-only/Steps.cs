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
            // One part alone, while something new is being tried.
            if (Environment.GetEnvironmentVariable("ONLY") == "stage")
            {
                await StageAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "package")
            {
                await PackageAsync(window, report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "rate")
            {
                await RateAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "mode")
            {
                await ModeAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "shop")
            {
                await ShopAsync(window, report);
                await TickAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "board")
            {
                await BoardAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "ink")
            {
                await InkAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "trip")
            {
                await TripAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "rest")
            {
                await RestAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "pad")
            {
                await PadAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "once")
            {
                await OnceAsync(window, report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "life")
            {
                await LifeAsync(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("ONLY") == "finder")
            {
                await PanelAsync(report);
                await FinderAsync(report);
                return;
            }
            window.AppWindow.MoveAndResize(Area);
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1500);
            await PicturesAsync(report);
            await LookAsync(window, report);
            Protect(report);
            await SidebarAsync(report);
            await MirroredAsync(report);
            await FormAsync(report);
            await PartsAsync(report);
            await WebAsync(report);
            await StageAsync(report);
            await TripAsync(report);
            await BannerAsync(report);
            await RowsAsync(report);
            await BoardAsync(report);
            await FinderAsync(report);
            await PanelAsync(report);
            await InkAsync(report);
            await LifeAsync(report);
        }
        catch (Exception error)
        {
            report.Fail("the steps", error.ToString());
        }
        finally
        {
            window.Close();
            Application.Current.Exit();
        }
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

    /// <summary>Encrypts, reads it back, and leaves the file for the other user the workflow makes.</summary>
    private static void Protect(Report report)
    {
        var secret = "a made-up secret"u8.ToArray();
        var closed = Protection.Protect(secret);
        File.WriteAllBytes(report.PathOf("secret.bin"), closed);
        report.Check("encrypted for this user", closed.AsSpan().IndexOf(secret) < 0, $"{closed.Length} bytes");
        report.Check("read back", Protection.Unprotect(closed).AsSpan().SequenceEqual(secret) && Protection.Unprotect(Protection.Protect([])).Length == 0, "also an empty one");
        closed[^1] ^= 1;
        var said = "";
        try
        {
            Protection.Unprotect(closed);
        }
        catch (System.Security.Cryptography.CryptographicException error)
        {
            said = $"{error.HResult:X8}";
        }
        report.Check("a damaged one is refused", said.Length > 0, said);
    }

    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    [DynamicWindowsRuntimeCast(typeof(Microsoft.UI.Xaml.Controls.NavigationViewItem))]
    private static async Task SidebarAsync(Report report)
    {
        var window = new SidebarWindow(FlowDirection.LeftToRight);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        await PictureAsync(report, "7-sidebar.png");
        var second = (FrameworkElement)window.Sidebar.MenuItems[1];
        var (x, y) = Middle(window, second);
        var pane = ColourAt(x, y + Scaled(window, 150));
        report.Check("the sidebar's own colour", IsNear(pane, SidebarWindow.Colors.Pane), $"{pane}");
        SidebarWindow.Repaint(SidebarWindow.Colors.Other);
        await Task.Delay(300);
        pane = ColourAt(x, y + Scaled(window, 150));
        report.Check("changing the brush repaints it", IsNear(pane, SidebarWindow.Colors.Other), $"{pane}");
        window.Root.RequestedTheme = ElementTheme.Light;
        await Task.Delay(300);
        pane = ColourAt(x, y + Scaled(window, 150));
        report.Check("the same brush in the light theme", IsNear(pane, SidebarWindow.Colors.Other), $"{pane}");
        report.Check("the packed font", Math.Abs(window.Words.ActualWidth - window.Plain.ActualWidth) > 10, $"{window.Words.ActualWidth:0} and {window.Plain.ActualWidth:0} wide");

        Screen.SetCursorPos(x, y);
        await Task.Delay(1200);
        report.Check("nothing opens under the pointer", window.Changes == 0, $"{window.Changes} changes");
        await Screen.ClickAsync(x, y);
        await Task.Delay(400);
        report.Check("a click opens it", window.Changes == 1 && ReferenceEquals(window.Sidebar.SelectedItem, second), $"{window.Changes} changes");
        await Screen.PressAsync((char)0x28);
        await Task.Delay(400);
        var focused = FocusManager.GetFocusedElement(window.Content.XamlRoot) as FrameworkElement;
        report.Check("an arrow key only moves", window.Changes == 1 && focused != second, $"{window.Changes} changes, on {(focused as Microsoft.UI.Xaml.Controls.NavigationViewItem)?.Content}");
        await PictureAsync(report, "8-light.png");

        window.AppWindow.Resize(new SizeInt32(700, 600));
        await Task.Delay(800);
        report.Note("a narrow window", $"{window.Sidebar.DisplayMode}");
        await PictureAsync(report, "10-narrow.png");

        SetContrast(true);
        await Task.Delay(3000);
        report.Check("a contrast theme is noticed", window.ContrastChanges > 0 && window.IsContrast, $"{window.ContrastChanges} times, text {window.ContrastText}");
        await PictureAsync(report, "11-contrast.png");
        SetContrast(false);
        await Task.Delay(2000);
        report.Check("and its end", !window.IsContrast, $"{window.ContrastChanges} times");
        window.Close();
    }

    /// <summary>A window that is right to left from the start, its title bar too.</summary>
    [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
    private static async Task MirroredAsync(Report report)
    {
        var window = new SidebarWindow(FlowDirection.RightToLeft);
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        SetWindowLongPtrW(handle, ExtendedStyle, GetWindowLongPtrW(handle, ExtendedStyle) | LayoutRightToLeft);
        window.AppWindow.MoveAndResize(new RectInt32(Area.X, Area.Y, 1000, 600));
        window.Activate();
        Screen.SetForegroundWindow(handle);
        await Task.Delay(1500);
        report.Note("right to left", $"title bar insets {window.AppWindow.TitleBar.LeftInset} and {window.AppWindow.TitleBar.RightInset}");
        await PictureAsync(report, "9-right-to-left.png");
        // Close to the right edge is the sidebar's first item.
        await Screen.ClickAsync(Area.X + 1000 - 30, Area.Y + 58);
        await Task.Delay(400);
        report.Check("a click there", window.Changes == 1, $"{window.Changes} changes");
        window.Sidebar.IsPaneOpen = true;
        await Task.Delay(700);
        await PictureAsync(report, "12-open.png");
        window.Close();
    }

    private static unsafe void SetContrast(bool isOn)
    {
        const uint Set = 0x43;
        var contrast = new Contrast { Size = (uint)sizeof(Contrast), Flags = isOn ? 1u : 0u };
        fixed (char* scheme = "High Contrast Black")
        {
            contrast.Scheme = scheme;
            SystemParametersInfoW(Set, contrast.Size, &contrast, 2);
        }
    }

    private static Task PictureAsync(Report report, string name) => Screen.Take(Area).SaveAsync(report.PathOf(name));

    private static int Scaled(Window window, double length) => (int)(length * window.Content.XamlRoot.RasterizationScale);

    private static (int X, int Y) Middle(Window window, FrameworkElement element)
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

    private const int ExtendedStyle = -20;
    private const nint LayoutRightToLeft = 0x400000;

    [LibraryImport("user32")]
    private static partial nint GetWindowLongPtrW(nint window, int index);

    [LibraryImport("user32")]
    private static partial nint SetWindowLongPtrW(nint window, int index, nint value);

    private unsafe struct Contrast
    {
        public uint Size;
        public uint Flags;
        public char* Scheme;
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool SystemParametersInfoW(uint action, uint size, Contrast* contrast, uint saved);

    /// <summary>Turns a place in a window into a place on the screen.</summary>
    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClientToScreen(nint window, ref Place place);
}
