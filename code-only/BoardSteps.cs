using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlayerTrial.Trial;
using Windows.Graphics;
using Windows.UI;
using WinRT;

namespace CodeOnly;

/// <summary>Whether what stays at a board's edges moves with it, in both directions of reading, and how the keyboard goes through it.</summary>
internal static partial class Steps
{
    private static async Task BoardAsync(Report report)
    {
        foreach (var direction in (FlowDirection[])[FlowDirection.LeftToRight, FlowDirection.RightToLeft])
        {
            var words = direction == FlowDirection.LeftToRight ? "" : ", right to left";
            var number = direction == FlowDirection.LeftToRight ? 7 : 8;
            var window = new BoardWindow(direction);
            window.AppWindow.MoveAndResize(Area);
            window.Activate();
            Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
            await Task.Delay(1500);
            await PictureAsync(report, $"{number}0-board.png");
            Tell("at the start");
            window.Scroller.ChangeView(1000, 700, null, true);
            await Task.Delay(500);
            await PictureAsync(report, $"{number}1-board.png");
            Tell("moved at once");
            window.Scroller.ChangeView(2600, 1900, null);
            await MovingAsync("on its way");
            await PictureAsync(report, $"{number}2-board.png");
            Tell("at the end of its way");

            var (x, y) = Middle(window, window.Scroller);
            Screen.SetCursorPos(x, y);
            var (left, top) = (window.Scroller.HorizontalOffset, window.Scroller.VerticalOffset);
            mouse_event(Wheel, 0, 0, unchecked((uint)-360), 0);
            await MovingAsync("the wheel");
            report.Check($"the wheel goes down{words}", window.Scroller.VerticalOffset > top && window.Scroller.HorizontalOffset == left, $"{top:0} to {window.Scroller.VerticalOffset:0}");
            keybd_event(Shift, 0, 0, 0);
            await Task.Delay(50);
            mouse_event(Wheel, 0, 0, unchecked((uint)-240), 0);
            await Task.Delay(700);
            keybd_event(Shift, 0, 2, 0);
            report.Note($"Shift and the wheel{words}", $"{left:0} to {window.Scroller.HorizontalOffset:0}");
            left = window.Scroller.HorizontalOffset;
            mouse_event(SideWheel, 0, 0, 240, 0);
            await Task.Delay(700);
            report.Note($"a wheel that tilts to the right{words}", $"{left:0} to {window.Scroller.HorizontalOffset:0}");

            var (nameX, nameY) = Middle(window, window.Names);
            var row = (int)((window.Scroller.VerticalOffset + window.Names.ActualHeight / 2) / BoardWindow.RowHeight);
            await Screen.ClickAsync(nameX, nameY);
            await Task.Delay(300);
            report.Check($"a click on a name{words}", window.Named == row, $"{window.Named} of {row}");

            // The keyboard comes from outside, to a cell that scrolled away.
            window.Above.Focus(FocusState.Keyboard);
            await Task.Delay(200);
            await PressAsync(Tab);
            await Task.Delay(500);
            On("Tab comes to the cell it was on", "3, 2");
            await PressAsync(0x28);
            await PressAsync(0x28);
            On("down", "5, 2");
            await PressAsync(direction == FlowDirection.LeftToRight ? Right : (byte)0x25);
            On("on", "5, 3");
            for (var press = 0; press < 12; press++) await PressAsync(0x28);
            On("far down", "17, 3");
            await Task.Delay(300);
            Tell("after the keys");
            await PictureAsync(report, $"{number}3-board.png");
            mouse_event(Wheel, 0, 0, unchecked((uint)-2400), 0);
            await Task.Delay(1000);
            On("the keyboard stays on a cell that scrolled away", "17, 3");
            await PressAsync(0x28);
            On("and goes on from it", "18, 3");
            await PressAsync(Tab);
            await Task.Delay(200);
            report.Check($"Tab leaves the board{words}", window.Below.FocusState != FocusState.Unfocused, $"{Focused()}");
            window.Scroller.ChangeView(null, 900_000, null, true);
            await Task.Delay(700);
            Tell("far away");
            report.Check($"only the cells on screen{words}", window.Made < 160, $"{window.Made} made, {window.Shown} there, {window.Views} moves");
            window.Close();

            void On(string step, string cell) => report.Check($"{step}{words}", Focused() == cell, Focused());

            [DynamicWindowsRuntimeCast(typeof(Button))]
            string Focused() => (FocusManager.GetFocusedElement(window.Content.XamlRoot) as Button)?.Content as string ?? "nothing";

            void Tell(string step)
            {
                var (across, down, seen) = Apart(window);
                report.Check($"the edges, {step}{words}", Math.Abs(across) <= 1 && Math.Abs(down) <= 1, $"{across} across, {down} down; {seen}");
            }

            async Task MovingAsync(string step)
            {
                List<string> found = [];
                var most = 0;
                for (var look = 0; look < 14; look++)
                {
                    await Task.Delay(30);
                    var (across, down, _) = Apart(window);
                    most = Math.Max(most, Math.Max(Math.Abs(across), Math.Abs(down)));
                    found.Add($"{across}/{down} at {window.Scroller.HorizontalOffset:0}");
                }
                report.Check($"the edges, {step}{words}", most <= 1, string.Join(", ", found));
                await Task.Delay(400);
            }
        }
    }

    /// <summary>How far the marks are from the cells' beginnings, and the names from their rows, in the screen's pixels.</summary>
    private static (int Across, int Down, string Seen) Apart(BoardWindow window)
    {
        var picture = Screen.Take(Area);
        var isMirrored = window.Root.FlowDirection == FlowDirection.RightToLeft;
        var (middleX, _) = Middle(window, window.Marks);
        var (_, markY) = Middle(window, window.Marks);
        var (nameX, _) = Middle(window, window.Names);
        var (cellX, cellY) = Middle(window, window.Scroller);
        var half = (int)(window.Scroller.ActualWidth / 2) - 12;
        // Where a mark begins on its line, and where a cell begins on some row's line, both as read.
        List<int> marks = [], cells = [], names = [], rows = [];
        for (var x = middleX - half; x < middleX + half; x++)
        {
            if (Is(x, markY, BoardWindow.Mark) && !Is(x + (isMirrored ? 1 : -1), markY, BoardWindow.Mark)) marks.Add(x);
        }
        var high = (int)(window.Scroller.ActualHeight / 2) - 12;
        for (var y = cellY - high; y < cellY + high; y++)
        {
            if (Is(nameX, y, BoardWindow.Name) && !Is(nameX, y - 1, BoardWindow.Name)) names.Add(y);
            if (rows.Count == 0 || y - rows[^1] > 20)
                if (Enumerable.Range(0, 6).Any(part => Is(cellX - half + part * half / 3, y, BoardWindow.Cell) && !Is(cellX - half + part * half / 3, y - 1, BoardWindow.Cell)
                    // Not the end of a letter.
                    && !Is(cellX - half + part * half / 3, y - 4, BoardWindow.Cell) && Is(cellX - half + part * half / 3, y + 10, BoardWindow.Cell))) rows.Add(y);
        }
        if (rows.Count > 1)
        {
            var line = rows[1] + 4;
            for (var x = middleX - half; x < middleX + half; x++)
                if (Is(x, line, BoardWindow.Cell) && !Is(x + (isMirrored ? 1 : -1), line, BoardWindow.Cell)) cells.Add(x);
        }
        return (Nearest(cells, marks), Nearest(rows, names), $"{marks.Count} marks, {cells.Count} cells, {names.Count} names, {rows.Count} rows");

        bool Is(int x, int y, Color color)
        {
            var (red, green, blue) = picture.At(x - Area.X, y - Area.Y);
            return IsNear(Color.FromArgb(255, red, green, blue), color);
        }

        static int Nearest(List<int> some, List<int> others) =>
            some.Count == 0 || others.Count == 0 ? 999 : others.Min(other => Math.Abs(other - some[some.Count / 2]));
    }
}
