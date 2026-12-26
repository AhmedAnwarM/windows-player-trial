using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using WinRT;

namespace CodeOnly;

/// <summary>Goes through the rows and the grid as a person does.</summary>
internal static partial class Steps
{
    private const byte Shift = 0x10, Right = 0x27, Tab = 0x09, MenuKey = 0x5D;
    private const uint Wheel = 0x800, SideWheel = 0x1000;

    private static async Task RowsAsync(Report report)
    {
        var window = new RowsWindow(FlowDirection.LeftToRight);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        await PictureAsync(report, "30-rows.png");
        report.Check("only the rows near the screen", window.List.Made.Count is > 1 and < 12, $"{window.List.Made.Count} rows, {Cards(window)} cards made");
        var (first, second) = (window.List.At(0)!, window.List.At(1)!);
        var (x, y) = Middle(window, first.Cards.At(2)!.Frame);
        report.Check("a wide picture fills a poster", IsNear(ColourAt(x, y), RowsWindow.Painted) && IsNear(ColourAt(x, y - Scaled(window, 100)), RowsWindow.Painted), $"{ColourAt(x, y)}");

        // The wheel
        Screen.SetCursorPos(x, y);
        mouse_event(1, 2, 0, 0, 0);
        await Task.Delay(300);
        report.Check("arrows show under the pointer", first.Arrow.Visibility == Visibility.Visible, $"{first.Arrow.Visibility}");
        mouse_event(Wheel, 0, 0, unchecked((uint)-120), 0);
        await Task.Delay(700);
        report.Check("the wheel over a row scrolls the page", window.Scroller.VerticalOffset > 0 && first.Scroll.HorizontalOffset == 0, $"page {window.Scroller.VerticalOffset:0}, row {first.Scroll.HorizontalOffset:0}");
        window.Scroller.ChangeView(null, 0, null, true);
        await Task.Delay(300);
        keybd_event(Shift, 0, 0, 0);
        await Task.Delay(50);
        mouse_event(Wheel, 0, 0, unchecked((uint)-120), 0);
        await Task.Delay(700);
        keybd_event(Shift, 0, 2, 0);
        report.Check("Shift and the wheel moves the row", window.Scroller.VerticalOffset == 0 && first.Scroll.HorizontalOffset > 0, $"page {window.Scroller.VerticalOffset:0}, row {first.Scroll.HorizontalOffset:0}");
        var before = first.Scroll.HorizontalOffset;
        mouse_event(SideWheel, 0, 0, 120, 0);
        await Task.Delay(700);
        report.Check("a wheel that tilts", first.Scroll.HorizontalOffset > before, $"row {before:0}, then {first.Scroll.HorizontalOffset:0}");
        before = first.Scroll.HorizontalOffset;
        first.Seen.Clear();
        (x, y) = Middle(window, first.Arrow);
        await Screen.ClickAsync(x, y);
        await Task.Delay(900);
        report.Check("the arrow moves it", first.Scroll.HorizontalOffset > before + 300, $"row {before:0}, then {first.Scroll.HorizontalOffset:0}, {first.Clicks} clicks, {string.Join(' ', first.Seen)}, {first.Scroll.ViewportWidth:0} of {first.Scroll.ExtentWidth:0}");
        before = first.Scroll.HorizontalOffset;
        first.Scroll.ScrollBy(700, 0);
        await Task.Delay(900);
        report.Check("as far without the mouse", first.Scroll.HorizontalOffset > before + 300, $"row {before:0}, then {first.Scroll.HorizontalOffset:0}");
        await Screen.ClickAsync(x, y);
        await Task.Delay(900);
        report.Note("the arrow once more", $"row {first.Scroll.HorizontalOffset:0}, {first.Clicks} clicks, {string.Join(' ', first.Seen)}");
        await PictureAsync(report, "31-moved.png");

        // A row that comes back is where it was left
        var left = first.Scroll.HorizontalOffset;
        window.Scroller.ChangeView(null, 6000, null, true);
        await Task.Delay(700);
        report.Check("far down", window.List.At(0) is null || window.List.At(0)!.Place != 0, $"row 0 left at {window.Offsets.GetValueOrDefault(0):0}");
        window.Scroller.ChangeView(null, 0, null, true);
        await Task.Delay(900);
        first = window.List.At(0)!;
        report.Check("a row comes back where it was", Math.Abs(first.Scroll.HorizontalOffset - left) < 2, $"{left:0}, then {first.Scroll.HorizontalOffset:0}");
        first.Scroll.ScrollTo(0, 0, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
        await Task.Delay(400);

        await RowKeysAsync(window, report);
        await CardMenuAsync(window, report);

        // All the way down, a step at a time
        for (var step = 1; step <= 60; step++)
        {
            window.Scroller.ChangeView(null, window.Scroller.ScrollableHeight * step / 60, null, true);
            await Task.Delay(16);
        }
        await Task.Delay(500);
        var last = window.List.At(RowsWindow.Rows - 1);
        report.Check("to the end", last is { Place: RowsWindow.Rows - 1 } && last.Cards.At(0)?.Words == $"{RowsWindow.Rows - 1}.0", $"{window.List.Made.Count} rows, {Cards(window)} cards made");
        await PictureAsync(report, "33-end.png");

        await GridAsync(window, report);
        window.Close();

        window = new RowsWindow(FlowDirection.RightToLeft);
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1500);
        first = window.List.At(0)!;
        first.Cards.At(0)!.Focus(FocusState.Keyboard);
        await HoldAsync(0, Left);
        await Task.Delay(500);
        report.Check("right to left: the left arrow goes on", On(window) == "0.1", On(window));
        before = first.Scroll.HorizontalOffset;
        (x, y) = Middle(window, first.Cards.At(1)!.Frame);
        Screen.SetCursorPos(x, y);
        mouse_event(1, 2, 0, 0, 0);
        await Task.Delay(300);
        (x, y) = Middle(window, first.Arrow);
        await Screen.ClickAsync(x, y);
        await Task.Delay(900);
        report.Check("right to left: the arrow moves it", first.Scroll.HorizontalOffset > before + 300, $"{before:0}, then {first.Scroll.HorizontalOffset:0}");
        await PictureAsync(report, "36-rows-right-to-left.png");
        window.Close();
    }

    private static async Task RowKeysAsync(RowsWindow window, Report report)
    {
        var first = window.List.At(0)!;
        first.Cards.At(0)!.Focus(FocusState.Keyboard);
        await PressAsync(Right);
        report.Check("the right arrow", On(window) == "0.1", On(window));
        await PressAsync(Down);
        report.Check("down goes to the next row", On(window).StartsWith("1.", StringComparison.Ordinal), On(window));
        await PictureAsync(report, "32-keyboard.png");
        await PressAsync(Tab);
        report.Check("Tab goes to the row after", On(window).StartsWith("2.", StringComparison.Ordinal), On(window));
        await PressAsync(Tab);
        report.Note("and Tab again", On(window));
        for (var step = 0; step < RowsWindow.CardsInRow + 3; step++) await PressAsync(Right);
        await Task.Delay(500);
        var row = window.List.Made.FirstOrDefault(shelf => On(window).StartsWith($"{shelf.Place}.", StringComparison.Ordinal));
        report.Check("to the last card, and no further", On(window).EndsWith($".{RowsWindow.CardsInRow - 1}", StringComparison.Ordinal) && row?.Scroll.HorizontalOffset > 0, $"{On(window)}, row at {row?.Scroll.HorizontalOffset:0} of {row?.Scroll.ScrollableWidth:0}, page at {window.Scroller.VerticalOffset:0}");
        window.Asked.Clear();
        await PressAsync(Enter);
        report.Check("Enter opens it", window.Asked is [var only] && only.StartsWith("opened", StringComparison.Ordinal), string.Join(", ", window.Asked));
    }

    private static async Task CardMenuAsync(RowsWindow window, Report report)
    {
        window.Asked.Clear();
        await PressAsync(MenuKey);
        await Task.Delay(500);
        report.Check("the menu key", window.Asked is [var asked] && asked.StartsWith("menu", StringComparison.Ordinal), string.Join(", ", window.Asked));
        await PictureAsync(report, "34-menu-from-keys.png");
        var isOwn = Holds(Screen.Take(Area), RowsWindow.MenuColour, 0.05, 0.98);
        report.Check("a menu's own colour", isOwn, "seen in the picture");
        await PressAsync(Escape);
        await Task.Delay(400);
        foreach (var shelf in window.List.Made) shelf.Scroll.ScrollTo(0, 0, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
        report.Note("after the menu", On(window));
        window.Asked.Clear();
        window.Scroller.ChangeView(null, 0, null, true);
        await Task.Delay(400);
        var (x, y) = Middle(window, window.List.At(0)!.Cards.At(1)!.Frame);
        Screen.SetCursorPos(x, y);
        mouse_event(8, 0, 0, 0, 0);
        mouse_event(16, 0, 0, 0, 0);
        await Task.Delay(700);
        report.Check("a right click", window.Asked is ["menu 0.1 at a place"], string.Join(", ", window.Asked));
        await PictureAsync(report, "35-menu.png");
        await PressAsync(Escape);
        await Task.Delay(300);
    }

    private static async Task GridAsync(RowsWindow window, Report report)
    {
        window.Scroller.Visibility = Visibility.Collapsed;
        window.GridScroller.Visibility = Visibility.Visible;
        window.Grid.Count = RowsWindow.InGrid;
        await Task.Delay(900);
        await PictureAsync(report, "37-grid.png");
        report.Check("a grid of 20,000", window.Grid.Made.Count is > 5 and < 80, $"{window.Grid.Made.Count} made, {window.Layout.MaximumRowsOrColumns} in a line, {window.Layout.MinItemWidth} wide");
        window.Grid.At(0)!.Focus(FocusState.Keyboard);
        await PressAsync(Right);
        await PressAsync(Down);
        report.Check("arrows in a grid", On(window) == $"{window.Layout.MaximumRowsOrColumns + 1}", On(window));
        window.AppWindow.Resize(new(700, 600));
        await Task.Delay(900);
        var wide = window.Grid.At(0)!.ActualWidth;
        report.Check("a narrower window", Math.Abs(wide - window.Layout.MinItemWidth) < 1, $"{window.Layout.MaximumRowsOrColumns} in a line, {wide:0} wide");
        await PictureAsync(report, "38-grid-narrow.png");
        window.GridScroller.ChangeView(null, window.GridScroller.ScrollableHeight, null, true);
        await Task.Delay(900);
        report.Check("its end", window.Grid.At(RowsWindow.InGrid - 1)?.Words == $"{RowsWindow.InGrid - 1}", $"{window.Grid.Made.Count} made, {window.GridScroller.ScrollableHeight:0} high");
        await PictureAsync(report, "39-grid-end.png");
        window.Grid.Count = 50;
        window.GridScroller.ChangeView(null, 0, null, true);
        await Task.Delay(600);
        report.Check("another list", window.Grid.At(0)?.Words == "0" && window.GridScroller.VerticalOffset == 0, $"at {window.GridScroller.VerticalOffset:0}");
    }

    private static int Cards(RowsWindow window) => window.List.Made.Sum(shelf => shelf.Cards.Made.Count);

    /// <summary>The words of the card the keyboard is on.</summary>
    private static string On(Window window)
    {
        var on = FocusManager.GetFocusedElement(window.Content.XamlRoot);
        return on is Card card ? card.Words : on?.GetType().Name ?? "nothing";
    }

    private static async Task PressAsync(byte key)
    {
        await Screen.PressAsync((char)key);
        await Task.Delay(120);
    }
}
