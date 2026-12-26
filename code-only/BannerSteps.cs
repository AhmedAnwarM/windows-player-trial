using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;

namespace CodeOnly;

/// <summary>The big picture on top of a page: a click, the keys, its arrow, a finger, and a smaller window.</summary>
internal static partial class Steps
{
    private static async Task BannerAsync(Report report)
    {
        var window = new BannerWindow(FlowDirection.LeftToRight);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        await PictureAsync(report, "40-banner.png");
        report.Check("as high as the window", Math.Abs(window.Banner.ActualHeight - window.Scroller.ViewportHeight) < 1, $"{window.Banner.ActualHeight:0} of {window.Scroller.ViewportHeight:0}");
        var (x, y) = Middle(window, window.Banner);
        var (wide, high) = (Scaled(window, window.Banner.ActualWidth / 2) - 12, Scaled(window, window.Banner.ActualHeight / 2) - 6);
        report.Check("its picture reaches the edges", IsNear(ColourAt(x - wide, y - high), RowsWindow.Painted) && IsNear(ColourAt(x + wide, y - high), RowsWindow.Painted), $"{ColourAt(x - wide, y - high)}, {ColourAt(x + wide, y - high)}");
        report.Check("and fades into the page", IsNear(ColourAt(x, y + high), BannerWindow.Page), $"{ColourAt(x, y + high)}");
        report.Check("a poster's shape", window.Poster is { ActualHeight: > 119 } poster && Math.Abs(poster.ActualHeight / poster.ActualWidth - 1.5) < 0.02, $"{window.Poster?.ActualWidth:0} by {window.Poster?.ActualHeight:0}");
        report.Check("two lines and no more", window.Facts.Line <= window.Facts.Room + 1 && window.Facts.Line > window.Facts.Room / 2, $"{window.Facts.Line:0} in room for {window.Facts.Room:0}");

        await Screen.ClickAsync(x, y);
        await Task.Delay(300);
        report.Check("a click opens it", window.Did is ["opened"], string.Join(", ", window.Did));
        window.Did.Clear();
        var (toX, toY) = Middle(window, window.Arrow);
        await Screen.ClickAsync(toX, toY);
        await Task.Delay(100);
        report.Note("while it changes", $"{window.Slides} slides");
        await Task.Delay(700);
        report.Check("its arrow only steps", window is { Place: 1, Slides: 1, Did.Count: 0 }, $"at {window.Place}, {window.Slides} slides, {string.Join(", ", window.Did)}");
        window.Press.Focus(FocusState.Keyboard);
        await PressAsync(Right);
        await Task.Delay(700);
        report.Check("a key steps", window is { Place: 2, Slides: 1 }, $"at {window.Place}, on {On(window)}");
        await PictureAsync(report, "41-banner-keyboard.png");
        await PressAsync(Enter);
        report.Check("Enter opens the picture", window.Did is ["opened"], string.Join(", ", window.Did));
        await PressAsync(Down);
        await Task.Delay(700);
        report.Check("down goes to what is under it", window.Below.FocusState != FocusState.Unfocused && window.Scroller.VerticalOffset > 0, $"on {On(window)}, page at {window.Scroller.VerticalOffset:0}");
        window.Scroller.ChangeView(null, 0, null, true);
        await Task.Delay(400);

        window.Did.Clear();
        var canTouch = await DragAsync(x + 150, y, -300, 0);
        await Task.Delay(900);
        if (canTouch) report.Check("a finger sideways steps, and opens nothing", window.Place == 3 && !window.Did.Contains("opened"), $"at {window.Place}, {string.Join(", ", window.Did)}, page at {window.Scroller.VerticalOffset:0}");
        else report.Note("a finger", $"not possible on this machine ({Marshal.GetLastPInvokeError()})");
        window.Did.Clear();
        if (canTouch)
        {
            await DragAsync(x, y + 100, 0, -200);
            await Task.Delay(1200);
            report.Check("a finger upwards scrolls the page", window.Place == 3 && window.Scroller.VerticalOffset > 50 && !window.Did.Contains("opened"), $"at {window.Place}, {string.Join(", ", window.Did)}, page at {window.Scroller.VerticalOffset:0}");
            window.Scroller.ChangeView(null, 0, null, true);
            await Task.Delay(400);
            window.Did.Clear();
            await DragAsync(x, y, 0, 0);
            await Task.Delay(500);
            report.Check("a tap opens it", window.Did is ["opened"], string.Join(", ", window.Did));
        }

        window.AppWindow.Resize(new(700, 420));
        await Task.Delay(900);
        await PictureAsync(report, "42-banner-low.png");
        report.Check("a low window", Math.Abs(window.Banner.ActualHeight - window.Scroller.ViewportHeight) < 1, $"{window.Banner.ActualHeight:0} high, poster {window.Poster?.Visibility} {window.Poster?.ActualHeight:0}");
        window.Close();

        window = new BannerWindow(FlowDirection.RightToLeft);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        await Task.Delay(1200);
        await PictureAsync(report, "43-banner-right-to-left.png");
        window.Close();
    }

    /// <summary>A finger put down, moved and lifted.</summary>
    private static async Task<bool> DragAsync(int x, int y, int byX, int byY)
    {
        const uint Down = 0x10006, Move = 0x20006, Up = 0x40000;
        if (!InitializeTouchInjection(1, 3) || !Touch(x, y, Down)) return false;
        for (var step = 1; step <= 12; step++)
        {
            await Task.Delay(12);
            Touch(x + byX * step / 12, y + byY * step / 12, Move);
        }
        await Task.Delay(12);
        return Touch(x + byX, y + byY, Up);
    }

    private static unsafe bool Touch(int x, int y, uint flags)
    {
        var finger = new Finger { Type = 2, Flags = flags, X = x, Y = y, Mask = 1, Left = x - 2, Top = y - 2, Right = x + 2, Bottom = y + 2 };
        return InjectTouchInput(1, &finger);
    }

    /// <summary>Windows' POINTER_TOUCH_INFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Finger
    {
        public uint Type, Id, Frame, Flags;
        public nint Device, Window;
        public int X, Y, FineX, FineY, RawX, RawY, FineRawX, FineRawY;
        public uint Time, History;
        public int Data;
        public uint Keys;
        public ulong Counter;
        public int Change;
        public uint TouchFlags, Mask;
        public int Left, Top, Right, Bottom, RawLeft, RawTop, RawRight, RawBottom;
        public uint Orientation, Pressure;
    }

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool InitializeTouchInjection(uint most, uint feedback);

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool InjectTouchInput(uint count, Finger* fingers);
}
