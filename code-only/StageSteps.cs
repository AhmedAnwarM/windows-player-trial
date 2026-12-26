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
        var before = IsPointerSeen();
        window.Stage.ShowPointer(false);
        await Task.Delay(300);
        var rests = !IsPointerSeen();
        MoveTo(x + 30, y + 30);
        await Task.Delay(300);
        var moved = !IsPointerSeen();
        window.Stage.ShowPointer(true);
        await Task.Delay(300);
        var back = IsPointerSeen();
        MoveTo(x + 60, y + 30);
        await Task.Delay(300);
        report.Check("the pointer goes and comes back", before && moved && IsPointerSeen(), $"there {before}, gone at rest {rests}, gone when moved {moved}, back at rest {back}, back when moved {IsPointerSeen()}");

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

    private static unsafe bool IsPointerSeen()
    {
        var pointer = new Pointer { Size = (uint)sizeof(Pointer) };
        return GetCursorInfo(&pointer) && (pointer.Flags & 1) != 0 && pointer.Shape != Ground.Blank;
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

    [LibraryImport("kernel32")]
    private static partial uint SetThreadExecutionState(uint state);
}
