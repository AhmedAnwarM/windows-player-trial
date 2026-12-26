using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using WinRT;

namespace CodeOnly;

/// <summary>
/// A board that scrolls both ways, 20,000 rows high, with a column of names and a line of marks that stay at its edges. It makes only the
/// cells on screen, and the arrow keys go from cell to cell.
/// </summary>
internal sealed partial class BoardWindow : Window
{
    public const double RowHeight = 60, Step = 150, Gap = 6, NameWidth = 120, MarkHeight = 40;
    public const int Rows = 20_000, Steps = 300;
    public static readonly Color Cell = Color.FromArgb(255, 40, 70, 150), Mark = Color.FromArgb(255, 60, 160, 80), Name = Color.FromArgb(255, 200, 120, 40), Page = Color.FromArgb(255, 20, 20, 28);

    private readonly Canvas _cells = new() { Width = Steps * Step, Height = Rows * RowHeight };
    private readonly Canvas _names = new() { Height = Rows * RowHeight, Width = NameWidth };
    private readonly Canvas _marks = new() { Width = Steps * Step, Height = MarkHeight };
    private readonly Dictionary<(int Row, int At), Button> _shown = [];
    private readonly Dictionary<int, Border> _named = [];
    private readonly Stack<Button> _spare = new();

    public BoardWindow(FlowDirection direction)
    {
        Title = "Board";
        Scroller = new ScrollViewer
        {
            Content = _cells,
            HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            IsTabStop = false,
        };
        Names = Edge(_names);
        Marks = Edge(_marks);
        for (var step = 0; step < Steps; step++) Put(_marks, new Border { Width = 4, Height = MarkHeight, Background = new SolidColorBrush(Mark) }, step * Step, 0);
        Grid.SetRow(Scroller, 2);
        Grid.SetColumn(Scroller, 1);
        Grid.SetRow(Names, 2);
        Grid.SetRow(Marks, 1);
        Grid.SetColumn(Marks, 1);
        Above = new Button { Content = "Above" };
        Below = new Button { Content = "Below" };
        Grid.SetRow(Below, 3);
        Root = new Grid
        {
            Background = new SolidColorBrush(Page),
            RequestedTheme = ElementTheme.Dark,
            FlowDirection = direction,
            ColumnDefinitions = { new() { Width = new GridLength(NameWidth) }, new() },
            RowDefinitions = { new() { Height = GridLength.Auto }, new() { Height = new GridLength(MarkHeight) }, new(), new() { Height = GridLength.Auto } },
            Children = { Above, Marks, Names, Scroller, Below },
        };
        Content = Root;
        Scroller.ViewChanged += (_, view) =>
        {
            Views++;
            Fill();
        };
        Scroller.SizeChanged += (_, _) => Fill();
        Scroller.TabFocusNavigation = KeyboardNavigationMode.Once;
        Scroller.GettingFocus += (_, focus) => Redirect(focus);
        Scroller.PreviewKeyDown += (_, key) => key.Handled = Go(key.Key);
        Scroller.Loaded += (_, _) => Tie();
        Names.Background = new SolidColorBrush(Page);
        Names.Tapped += (_, tap) => Named = (int)((Scroller.VerticalOffset + tap.GetPosition(Names).Y) / RowHeight);
        Names.PointerWheelChanged += (_, turn) =>
        {
            turn.Handled = true;
            Scroller.ChangeView(null, Scroller.VerticalOffset - turn.GetCurrentPoint(Names).Properties.MouseWheelDelta, null);
        };
    }

    public Grid Root { get; }

    public ScrollViewer Scroller { get; }

    public Grid Names { get; }

    public Grid Marks { get; }

    public Button Above { get; }

    public Button Below { get; }

    public (int Row, int At) Here { get; private set; } = (3, 2);

    /// <summary>The row whose name was clicked.</summary>
    public int Named { get; private set; } = -1;

    public int Views { get; private set; }

    public int Made { get; private set; }

    public int Shown => _shown.Count;

    public Button? At(int row, int at) => _shown.GetValueOrDefault((row, at));

    /// <summary>What stays at an edge is cut there.</summary>
    private static Grid Edge(Canvas inside)
    {
        var edge = new Grid { Children = { inside } };
        edge.SizeChanged += (_, size) => edge.Clip = new RectangleGeometry { Rect = new Rect(0, 0, size.NewSize.Width, size.NewSize.Height) };
        return edge;
    }

    private static void Put(Canvas on, FrameworkElement part, double x, double y)
    {
        Canvas.SetLeft(part, x);
        Canvas.SetTop(part, y);
        if (part.Parent is null) on.Children.Add(part);
    }

    /// <summary>The names and the marks move with the board in the same frame, also while Windows moves it on its own.</summary>
    private void Tie()
    {
        var moves = ElementCompositionPreview.GetScrollViewerManipulationPropertySet(Scroller);
        Follow(_names, "Translation.Y", "moves.Translation.Y");
        Follow(_marks, "Translation.X", "moves.Translation.X");

        void Follow(UIElement part, string what, string how)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(part, true);
            var visual = ElementCompositionPreview.GetElementVisual(part);
            var follow = visual.Compositor.CreateExpressionAnimation(how);
            follow.SetReferenceParameter("moves", moves);
            visual.StartAnimation(what, follow);
        }
    }

    /// <summary>Every row has a cell of one step, then one of two, and so on.</summary>
    private static (double X, double Width) Place(int at) => (at / 2 * 3 * Step + (at % 2 * Step), (at % 2 + 1) * Step);

    private static int CellAt(double x)
    {
        var three = (int)(x / (3 * Step));
        return Math.Max(0, 2 * three + (x - three * 3 * Step >= Step ? 1 : 0));
    }

    [DynamicWindowsRuntimeCast(typeof(Button))]
    private void Fill()
    {
        var (top, bottom) = ((int)(Scroller.VerticalOffset / RowHeight) - 1, (int)((Scroller.VerticalOffset + Scroller.ViewportHeight) / RowHeight) + 1);
        var (first, last) = (CellAt(Scroller.HorizontalOffset - Step), CellAt(Scroller.HorizontalOffset + Scroller.ViewportWidth + Step));
        var focused = Root.XamlRoot is { } root ? FocusManager.GetFocusedElement(root) as Button : null;
        foreach (var ((row, at), cell) in _shown.ToList())
        {
            if ((row >= top && row <= bottom && at >= first && at <= last) || cell == focused) continue;
            _shown.Remove((row, at));
            cell.Visibility = Visibility.Collapsed;
            _spare.Push(cell);
        }
        foreach (var row in _named.Keys.Where(row => row < top || row > bottom).ToList())
        {
            _names.Children.Remove(_named[row]);
            _named.Remove(row);
        }
        for (var row = Math.Max(0, top); row <= Math.Min(Rows - 1, bottom); row++)
        {
            if (!_named.ContainsKey(row))
            {
                var name = _named[row] = new Border { Width = NameWidth - Gap, Height = RowHeight - Gap, Background = new SolidColorBrush(Name), Child = new TextBlock { Text = $"Row {row}" } };
                Put(_names, name, 0, row * RowHeight);
            }
            for (var at = first; at <= last; at++)
            {
                if (_shown.ContainsKey((row, at))) continue;
                if (!_spare.TryPop(out var cell))
                {
                    Made++;
                    cell = Painted();
                }
                var (x, width) = Place(at);
                (cell.Width, cell.Height, cell.Content, cell.Visibility) = (width - Gap, RowHeight - Gap, $"{row}, {at}", Visibility.Visible);
                Put(_cells, cell, x, row * RowHeight);
                _shown[(row, at)] = cell;
            }
        }
    }

    private static Button Painted()
    {
        var cell = new Button { CornerRadius = new CornerRadius(0), BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center };
        foreach (var name in (string[])["ButtonBackground", "ButtonBackgroundPointerOver", "ButtonBackgroundPressed"]) cell.Resources[name] = new SolidColorBrush(Cell);
        return cell;
    }

    /// <summary>Into the board from outside: to the cell they were on, which may have scrolled away.</summary>
    [DynamicWindowsRuntimeCast(typeof(Button))]
    private void Redirect(GettingFocusEventArgs focus)
    {
        if (focus.OldFocusedElement is Button { Content: string } old && _shown.ContainsValue(old)) return;
        if (focus.FocusState == FocusState.Pointer) return;
        Bring();
        if (At(Here.Row, Here.At) is { } cell && cell != focus.NewFocusedElement) focus.TrySetNewFocusedElement(cell);
    }

    private bool Go(VirtualKey key)
    {
        var goesOn = Root.FlowDirection == FlowDirection.LeftToRight ? VirtualKey.Right : VirtualKey.Left;
        var (row, at) = Here;
        switch (key)
        {
            case VirtualKey.Down: row++; break;
            case VirtualKey.Up: row--; break;
            case VirtualKey.PageDown: row += 8; break;
            case VirtualKey.Left or VirtualKey.Right: at += key == goesOn ? 1 : -1; break;
            default: return false;
        }
        if (row is < 0 or >= Rows || at < 0) return false;
        Here = (row, at);
        Bring();
        At(row, at)?.Focus(FocusState.Keyboard);
        return true;
    }

    /// <summary>The cell is there at once; the board moves to it.</summary>
    private void Bring()
    {
        var (x, width) = Place(Here.At);
        var (left, top) = (Scroller.HorizontalOffset, Scroller.VerticalOffset);
        if (x < left || x + width > left + Scroller.ViewportWidth) left = x;
        top = Math.Clamp(top, (Here.Row + 1) * RowHeight - Scroller.ViewportHeight, Here.Row * RowHeight);
        if (left == Scroller.HorizontalOffset && top == Scroller.VerticalOffset) return;
        Scroller.ChangeView(left, top, null, disableAnimation: true);
        Scroller.UpdateLayout();
        Fill();
    }
}
