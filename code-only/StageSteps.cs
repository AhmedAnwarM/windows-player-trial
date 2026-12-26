using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;

namespace CodeOnly;

/// <summary>A dark stage over the whole window: one click and two, a drag, the wheel, a pointer that goes away, the media keys, and the window's shapes.</summary>
internal static partial class Steps
{
    private static async Task StageAsync(Report report)
    {
        var window = new StageWindow(FlowDirection.LeftToRight);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1200);
        report.Check("the stage takes the keyboard", window.Stage.Focus(FocusState.Programmatic), $"{window.Stage.FocusState}");
        var (x, y) = Middle(window, window.Stage);

        await Screen.ClickAsync(x, y);
        await Task.Delay(700);
        Tell("a click on the stage", ["tap"]);
        await Screen.ClickAsync(x, y);
        await Task.Delay(40);
        await Screen.ClickAsync(x, y);
        await Task.Delay(500);
        Tell("two clicks", ["tap", "double"]);

        var (onX, onY) = Middle(window, window.Press);
        await Screen.ClickAsync(onX, onY);
        await Task.Delay(300);
        Tell("a click on a button is only the button's", ["button"]);
        report.Note("the keyboard is then on", $"{FocusManager.GetFocusedElement(window.Content.XamlRoot)?.GetType().Name ?? "nothing"}");
        window.Stage.KeepKeyboard();
        await Screen.ClickAsync(onX, onY);
        await Task.Delay(300);
        report.Check("the stage takes the keyboard back", window.Stage.FocusState != FocusState.Unfocused, $"{FocusManager.GetFocusedElement(window.Content.XamlRoot)?.GetType().Name ?? "nothing"}");
        window.Did.Clear();
        await PressAsync(0x20);
        await Task.Delay(200);
        Tell("a key goes to the stage", ["Space down", "Space up"]);

        var (lineX, lineY) = Middle(window, window.Line);
        Screen.SetCursorPos(lineX, lineY);
        await Task.Delay(60);
        mouse_event(0x2, 0, 0, 0, 0);
        for (var step = 1; step <= 10; step++)
        {
            await Task.Delay(20);
            // Off the line, too: it is still held.
            MoveTo(lineX + Scaled(window, step * 20), lineY - step * 6);
        }
        await Task.Delay(60);
        mouse_event(0x4, 0, 0, 0, 0);
        await Task.Delay(400);
        var expected = 0.5 + (200 / window.Line.ActualWidth);
        report.Check("a line is dragged", Math.Abs(window.Share - expected) < 0.02, $"{window.Share:0.000} of {expected:0.000}");
        Tell("held and let go, and no click", ["held", "let go"]);

        Screen.SetCursorPos(x, y);
        await Task.Delay(100);
        mouse_event(0x800, 0, 0, 120, 0);
        await Task.Delay(300);
        Tell("the wheel", ["wheel 120"]);

        // The pointer.
        window.Moves = 0;
        await Task.Delay(600);
        report.Note("a pointer that rests", $"moved {window.Moves} times");
        foreach (var (name, show) in ((string, Action)[])[("a cross", window.Stage.ShowCross), ("a closed one", window.Stage.ShowClosed), ("an empty one", () => window.Stage.ShowPointer(false)), ("none asked", () => window.Stage.ShowPointer(true))])
        {
            show();
            await Task.Delay(300);
            var rests = Painted();
            MoveTo(x + 10, y + 10);
            await Task.Delay(200);
            MoveTo(x, y);
            await Task.Delay(200);
            report.Note($"the pointer, {name}", $"at rest {rests}, moved {Painted()}");
        }
        var before = IsPointerSeen();
        window.Stage.ShowPointer(false);
        await Task.Delay(300);
        var isGone = !IsPointerSeen();
        MoveTo(x + 30, y + 30);
        await Task.Delay(300);
        var moved = !IsPointerSeen();
        window.Stage.ShowPointer(true);
        await Task.Delay(300);
        var back = IsPointerSeen();
        MoveTo(x + 60, y + 30);
        await Task.Delay(300);
        report.Check("the pointer goes and comes back", before && moved && IsPointerSeen(), $"there {before}, gone at rest {isGone}, gone when moved {moved}, back at rest {back}, back when moved {IsPointerSeen()}");

        // The media keys.
        try
        {
            window.TakeMedia();
            await Task.Delay(500);
            window.Did.Clear();
            keybd_event(0xB3, 0, 1, 0);
            keybd_event(0xB3, 0, 3, 0);
            await Task.Delay(800);
            report.Note("the media key", string.Join(", ", window.Did));
            report.Check("Windows' media panel takes a title", window.Media is not null, window.Media?.DisplayUpdater.VideoProperties.Title ?? "none");
        }
        catch (Exception error)
        {
            report.Fail("the media keys", error.ToString());
        }
        var (asked, undone) = window.AskForSleep();
        report.Check("Windows will say when it sleeps", (asked, undone) == (0u, 0u), $"{asked}, {undone}");
        var was = SetThreadExecutionState(0x80000003);
        report.Check("the screen can be kept on", was != 0 && SetThreadExecutionState(0x80000000) == 0x80000003, $"{was:X}");

        // What slides ends where it was sent, and can be put elsewhere after that.
        window.Did.Clear();
        window.Slide(0);
        await Task.Delay(150);
        report.Note("on its way", $"{window.Height:0}");
        window.Slide(160);
        await Task.Delay(150);
        window.Slide(0);
        await Task.Delay(700);
        report.Check("it slides up, changing its mind twice", window.Height == 0, $"{window.Height}, {string.Join(", ", window.Did)}");
        var (underX, underY) = Middle(window, window.Under);
        report.Check("and is seen there", IsNear(ColourAt(underX, underY), StageWindow.Lit), $"{ColourAt(underX, underY)}");
        await PictureAsync(report, "50-stage.png");
        window.Put(80);
        await Task.Delay(100);
        report.Check("and can be put elsewhere", window.Height == 80, $"{window.Height}");
        window.Did.Clear();

        // Shapes.
        foreach (var size in Enum.GetValues<CompactOverlaySize>())
        {
            var small = CompactOverlayPresenter.Create();
            small.InitialSize = size;
            window.AppWindow.SetPresenter(small);
            await Task.Delay(600);
            report.Note($"a small window, {size}", $"{window.AppWindow.Size.Width} by {window.AppWindow.Size.Height}");
        }
        foreach (var kind in (AppWindowPresenterKind[])[AppWindowPresenterKind.CompactOverlay, AppWindowPresenterKind.FullScreen, AppWindowPresenterKind.Default])
        {
            window.AppWindow.SetPresenter(kind);
            await Task.Delay(900);
            var size = window.AppWindow.Size;
            var kindNow = window.AppWindow.Presenter.Kind;
            report.Check($"shape {kind}", kind == AppWindowPresenterKind.Default || kindNow == kind, $"{kindNow}, {size.Width} by {size.Height}, the stage {window.Stage.ActualWidth:0} by {window.Stage.ActualHeight:0}");
            await PressAsync(0x20);
            await Task.Delay(200);
            Tell("a key still arrives", ["Space down", "Space up"]);
        }
        window.Close();

        void Tell(string what, string[] wanted)
        {
            report.Check(what, window.Did.SequenceEqual(wanted), string.Join(", ", window.Did));
            window.Did.Clear();
        }
    }

    private static bool IsPointerSeen() => Painted() > 0;

    /// <summary>How many points of the pointer that shows now have a colour: 0 for an empty one, or for none.</summary>
    private static unsafe int Painted()
    {
        var pointer = new Pointer { Size = (uint)sizeof(Pointer) };
        if (!GetCursorInfo(&pointer) || (pointer.Flags & 1) == 0 || pointer.Shape == 0) return 0;
        var screen = GetDC(0);
        var page = CreateCompatibleDC(screen);
        var paper = CreateCompatibleBitmap(screen, 32, 32);
        var old = SelectObject(page, paper);
        var painted = 0;
        // An arrow is white and black: on grey both show.
        const uint grey = 0x808080;
        for (var place = 0; place < 1024; place++) SetPixel(page, place % 32, place / 32, grey);
        DrawIconEx(page, 0, 0, pointer.Shape, 32, 32, 0, 0, 3);
        for (var place = 0; place < 1024; place++) painted += GetPixel(page, place % 32, place / 32) == grey ? 0 : 1;
        SelectObject(page, old);
        DeleteObject(paper);
        DeleteDC(page);
        ReleaseDC(0, screen);
        return painted;
    }

    /// <summary>As a mouse moves it: Windows tells the window of every step, also while a button is held.</summary>
    private static void MoveTo(int x, int y)
    {
        const uint Move = 0x1, Whole = 0x8000;
        var (wide, high) = (GetSystemMetrics(0), GetSystemMetrics(1));
        mouse_event(Move | Whole, ((x * 65536) + 32768) / wide, ((y * 65536) + 32768) / high, 0, 0);
    }

    /// <summary>Windows' CURSORINFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Pointer
    {
        public uint Size, Flags;
        public nint Shape;
        public int X, Y;
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetCursorInfo(Pointer* pointer);

    [LibraryImport("user32")]
    private static partial int GetSystemMetrics(int what);

    [LibraryImport("user32")]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32")]
    private static partial int ReleaseDC(nint window, nint page);

    [LibraryImport("user32")]
    private static partial int DrawIconEx(nint page, int x, int y, nint icon, int width, int height, uint step, nint brush, uint how);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleDC(nint page);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleBitmap(nint page, int width, int height);

    [LibraryImport("gdi32")]
    private static partial nint SelectObject(nint page, nint thing);

    [LibraryImport("gdi32")]
    private static partial int DeleteObject(nint thing);

    [LibraryImport("gdi32")]
    private static partial int DeleteDC(nint page);

    [LibraryImport("gdi32")]
    private static partial uint SetPixel(nint page, int x, int y, uint colour);

    [LibraryImport("gdi32")]
    private static partial uint GetPixel(nint page, int x, int y);

    [LibraryImport("kernel32")]
    private static partial uint SetThreadExecutionState(uint state);
}
