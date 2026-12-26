using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace CodeOnly;

/// <summary>A page of rows that scroll sideways, and a page with one long grid. Only what is near the screen is made.</summary>
internal sealed partial class RowsWindow : Window
{
    public const int Rows = 60, CardsInRow = 20, InGrid = 20_000;

    public static readonly Color Page = Color.FromArgb(255, 24, 28, 38);
    public static readonly Color MenuColour = Color.FromArgb(255, 30, 90, 70);
    public static readonly Color Painted = Color.FromArgb(255, 210, 150, 40);

    public RowsWindow(FlowDirection direction)
    {
        Title = "Rows";
        List = new Parts<Shelf>(new StackLayout { Spacing = 24 }, () => new Shelf(this), (shelf, place) => shelf.Fill(place), shelf => shelf.Empty()) { Count = Rows };
        List.List.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        // Its own way is one stop for all it holds.
        List.List.TabFocusNavigation = KeyboardNavigationMode.Local;
        Scroller = new ScrollViewer { Content = new StackPanel { Children = { new Button { Content = "First" }, List.List } } };
        Grid = new Parts<Card>(Layout, () => new Card(this) { Width = Layout.MinItemWidth }, (card, place) => card.Fill($"{place}"), card => card.Empty());
        Grid.List.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        Grid.List.SizeChanged += (_, size) => Fit(size.NewSize.Width);
        GridScroller = new ScrollViewer { Content = Grid.List, Visibility = Visibility.Collapsed };
        Content = new Grid { RequestedTheme = ElementTheme.Dark, FlowDirection = direction, Background = new SolidColorBrush(Page), Children = { Scroller, GridScroller } };
        Fit(400);
    }

    public Parts<Shelf> List { get; }

    public ScrollViewer Scroller { get; }

    public Parts<Card> Grid { get; }

    public ScrollViewer GridScroller { get; }

    public UniformGridLayout Layout { get; } = new() { MinRowSpacing = 20, MinColumnSpacing = 20, MinItemWidth = 150 };

    /// <summary>What was asked of a card: "opened 3.4", "menu 3.4 at a place".</summary>
    public List<string> Asked { get; } = [];

    /// <summary>Where each row was scrolled to when it left.</summary>
    public Dictionary<int, double> Offsets { get; } = [];

    public MenuFlyout? Menu { get; private set; }

    private void Fit(double width)
    {
        var columns = Math.Max(1, (int)((width + 20) / 170));
        var each = Math.Floor((width - (columns - 1) * 20) / columns);
        if (Layout.MinItemWidth == each && Layout.MaximumRowsOrColumns == columns) return;
        (Layout.MinItemWidth, Layout.MaximumRowsOrColumns) = (each, columns);
        foreach (var card in Grid.Made) card.Width = each;
    }

    public void ShowMenu(Card card, Windows.Foundation.Point? place)
    {
        var frame = new Style(typeof(MenuFlyoutPresenter));
        frame.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(MenuColour)));
        frame.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(16)));
        Menu = new MenuFlyout { MenuFlyoutPresenterStyle = frame, SystemBackdrop = null };
        foreach (var words in (string[])["One thing", "Another thing"]) Menu.Items.Add(new MenuFlyoutItem { Text = words });
        Menu.ShowAt(card, place is { } point ? new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions { Position = point } : new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions());
    }

    /// <summary>A wide picture, 320 by 180, as a server would send it.</summary>
    public static byte[] WidePicture { get; } = Drawn(320, 180);

    private static byte[] Drawn(int width, int height)
    {
        var data = new byte[54 + width * height * 4];
        using var writer = new BinaryWriter(new MemoryStream(data));
        writer.Write((ushort)0x4D42);
        writer.Write(data.Length);
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(width);
        writer.Write(height);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(new byte[24]);
        for (var pixel = 0; pixel < width * height; pixel++) writer.Write(Painted.B | (Painted.G << 8) | (Painted.R << 16) | unchecked((int)0xFF000000));
        return data;
    }
}

/// <summary>One row: its name over cards that scroll sideways. The wheel is the page's, unless Shift is held.</summary>
internal sealed partial class Shelf : StackPanel
{
    private readonly TextBlock _name = new() { FontSize = 20 };

    public Shelf(RowsWindow window)
    {
        Spacing = 8;
        Cards = new Parts<Card>(new StackLayout { Orientation = Orientation.Horizontal, Spacing = 20 }, () => new Card(window) { Width = 150 }, (card, place) => card.Fill($"{Place}.{place}"), card => card.Empty());
        Cards.List.TabFocusNavigation = KeyboardNavigationMode.Once;
        Cards.List.Margin = new Thickness(40, 4, 40, 4);
        Scroll = new ScrollView
        {
            Content = Cards.List,
            ContentOrientation = ScrollingContentOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollingScrollMode.Disabled,
            IgnoredInputKinds = ScrollingInputKinds.MouseWheel,
        };
        Arrow = new Button { Content = ">", Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsTabStop = false, Visibility = Visibility.Collapsed };
        Arrow.Click += (_, _) =>
        {
            Clicks++;
            Scroll.ScrollBy(Scroll.ViewportWidth * 0.8, 0);
        };
        Arrow.AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => Seen.Add("pressed")), true);
        Arrow.AddHandler(PointerReleasedEvent, new PointerEventHandler((_, _) => Seen.Add("released")), true);
        var strip = new Grid { Children = { Scroll, Arrow } };
        // Windows says the pointer left also while it is still there, now and then between a press and its release. Hiding the
        // arrow then loses the click, so it goes a moment later, unless the pointer is back.
        var visit = 0;
        strip.PointerEntered += (_, _) =>
        {
            Seen.Add("in");
            visit++;
            Arrow.Visibility = Visibility.Visible;
        };
        strip.PointerExited += async (_, left) =>
        {
            var place = left.GetCurrentPoint(strip);
            Seen.Add($"out({place.Position.X:0},{place.Position.Y:0} of {strip.ActualWidth:0},{strip.ActualHeight:0}{(place.IsInContact ? " held" : "")} from {left.OriginalSource?.GetType().Name})");
            var now = ++visit;
            await Task.Delay(200);
            if (now == visit) Arrow.Visibility = Visibility.Collapsed;
        };
        // At a row's end the arrow keys would go on to another row.
        Cards.List.KeyDown += (_, key) =>
        {
            if (key.Key is not (Windows.System.VirtualKey.Left or Windows.System.VirtualKey.Right)) return;
            var goesOn = key.Key == Windows.System.VirtualKey.Right == (FlowDirection == FlowDirection.LeftToRight);
            key.Handled = At(goesOn ? Cards.Count - 1 : 0) is { FocusState: not FocusState.Unfocused };
        };
        strip.PointerWheelChanged += (_, turn) =>
        {
            var wheel = turn.GetCurrentPoint(this).Properties;
            if (!turn.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Shift) && !wheel.IsHorizontalMouseWheel) return;
            turn.Handled = true;
            Scroll.ScrollBy(wheel.IsHorizontalMouseWheel ? wheel.MouseWheelDelta : -wheel.MouseWheelDelta, 0);
        };
        Children.Add(_name);
        Children.Add(strip);
        Window = window;
    }

    public RowsWindow Window { get; }

    public int Place { get; private set; } = -1;

    public Parts<Card> Cards { get; }

    public ScrollView Scroll { get; }

    public Button Arrow { get; }

    public int Clicks { get; private set; }

    /// <summary>What the pointer did, in order.</summary>
    public List<string> Seen { get; } = [];

    private Card? At(int place) => Cards.At(place);

    public void Fill(int place)
    {
        Place = place;
        _name.Text = $"Row {place}";
        Cards.Count = RowsWindow.CardsInRow;
        Scroll.ScrollTo(Window.Offsets.GetValueOrDefault(place), 0, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
    }

    public void Empty()
    {
        Window.Offsets[Place] = Scroll.HorizontalOffset;
        Place = -1;
        Cards.Count = 0;
    }
}

internal sealed partial class Card : Button
{
    private readonly Image _picture = new() { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _name = new();
    private readonly Border _frame;

    public Card(RowsWindow window)
    {
        _frame = new Border { CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(255, 60, 60, 70)), Child = _picture };
        Content = new StackPanel { Children = { _frame, _name } };
        Padding = new Thickness(0);
        BorderThickness = new Thickness(0);
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        SizeChanged += (_, size) => _frame.Height = Math.Round(size.NewSize.Width * 1.5);
        Click += (_, _) => window.Asked.Add($"opened {Words}");
        ContextRequested += (_, asked) =>
        {
            asked.Handled = true;
            var hasPlace = asked.TryGetPosition(this, out var place);
            window.Asked.Add($"menu {Words}{(hasPlace ? " at a place" : "")}");
            window.ShowMenu(this, hasPlace ? place : null);
        };
    }

    public string Words { get; private set; } = "";

    public FrameworkElement Frame => _frame;

    public async void Fill(string words)
    {
        (Words, _name.Text) = (words, words);
        var picture = new BitmapImage { DecodePixelHeight = 225 };
        await Task.Delay(30);
        if (Words != words) return;
        using var stream = new MemoryStream(RowsWindow.WidePicture, writable: false).AsRandomAccessStream();
        await picture.SetSourceAsync(stream);
        if (Words == words) _picture.Source = picture;
    }

    public void Empty() => (Words, _picture.Source) = ("", null);
}

/// <summary>A long list that makes only the parts near the screen, and fills them again as it scrolls.</summary>
internal sealed partial class Parts<T> : IElementFactory where T : UIElement
{
    private readonly Func<T> _make;
    private readonly Stack<T> _spare = new();
    private readonly Dictionary<UIElement, T> _made = [];

    public Parts(Layout layout, Func<T> make, Action<T, int> fill, Action<T> empty)
    {
        _make = make;
        List = new ItemsRepeater { Layout = layout, ItemTemplate = this };
        List.ElementPrepared += (_, part) => fill(_made[part.Element], part.Index);
        List.ElementClearing += (_, part) => empty(_made[part.Element]);
    }

    public ItemsRepeater List { get; }

    public IReadOnlyCollection<T> Made => _made.Values;

    public int Count
    {
        get;
        set
        {
            field = value;
            List.ItemsSource = Enumerable.Range(0, value).Select(place => (object)place).ToList();
        }
    }

    public T? At(int place) => place >= 0 && place < Count && List.TryGetElement(place) is { } part ? _made.GetValueOrDefault(part) : null;

    public UIElement GetElement(ElementFactoryGetArgs args)
    {
        if (_spare.TryPop(out var part)) return part;
        part = _make();
        _made[part] = part;
        return part;
    }

    public void RecycleElement(ElementFactoryRecycleArgs args)
    {
        if (_made.TryGetValue(args.Element, out var part)) _spare.Push(part);
    }
}
