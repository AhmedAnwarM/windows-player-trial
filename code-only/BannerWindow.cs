using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace CodeOnly;

/// <summary>A page that starts with one big picture, as high as the window, that is a button and steps through others.</summary>
internal sealed partial class BannerWindow : Window
{
    public static readonly Color Page = Color.FromArgb(255, 12, 16, 28);

    private readonly Grid _slides = new();
    private TextBlock _room = new();
    private bool _isSwiped;

    public BannerWindow(FlowDirection direction)
    {
        Title = "Banner";
        Press = new Button
        {
            Content = _slides,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            FocusVisualMargin = new Thickness(8),
            ManipulationMode = ManipulationModes.TranslateX | ManipulationModes.System,
        };
        Press.Click += (_, _) => Did.Add(_isSwiped ? "click after a swipe" : "opened");
        Press.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => _isSwiped = false), true);
        Press.ManipulationStarted += (_, _) => _isSwiped = true;
        Press.ManipulationCompleted += (_, swipe) =>
        {
            Did.Add($"swiped {swipe.Cumulative.Translation.X:0}");
            if (Math.Abs(swipe.Cumulative.Translation.X) > 48) Show(Place + 1);
        };
        Press.KeyDown += (_, key) =>
        {
            if (key.Key != Windows.System.VirtualKey.Right) return;
            key.Handled = true;
            Show(Place + 1);
        };
        Arrow = new Button { Content = ">", Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsTabStop = false };
        Arrow.Click += (_, _) => Show(Place + 1);
        Banner = new Grid { RequestedTheme = ElementTheme.Dark, Children = { Press, Arrow, new Button { Content = "Over it", VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(32) } } };
        Below = new Button { Content = "Below" };
        Scroller = new ScrollViewer { Content = new StackPanel { Children = { Banner, Below, new Border { Height = 900 } }, XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled } };
        Scroller.SizeChanged += (_, size) => Banner.Height = size.NewSize.Height;
        Content = new Grid { RequestedTheme = ElementTheme.Light, FlowDirection = direction, Background = new SolidColorBrush(Color.FromArgb(255, 245, 245, 245)), Children = { Scroller } };
        Show(0);
    }

    public Button Press { get; }

    public Button Arrow { get; }

    public Button Below { get; }

    public Grid Banner { get; }

    public ScrollViewer Scroller { get; }

    public int Place { get; private set; }

    public List<string> Did { get; } = [];

    public int Slides => _slides.Children.Count;

    public Border? Poster { get; private set; }

    public (double Line, double Room) Facts => (Line?.ActualHeight ?? 0, _room.ActualHeight);

    private RichTextBlock? Line { get; set; }

    private async void Show(int place)
    {
        Place = place;
        var picture = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
        var fade = new Border { VerticalAlignment = VerticalAlignment.Bottom };
        var fading = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        foreach (var (at, share) in ((double, double)[])[(0, 0), (0.55, 0.7), (1, 1)])
            fading.GradientStops.Add(new GradientStop { Offset = at, Color = Color.FromArgb((byte)(255 * share), Page.R, Page.G, Page.B) });
        fade.Background = fading;
        Poster = new Border { Background = new SolidColorBrush(Color.FromArgb(255, 60, 60, 70)), CornerRadius = new CornerRadius(12), HorizontalAlignment = HorizontalAlignment.Left };
        Line = WordsLine();
        _room = new TextBlock { Text = " \n ", FontSize = 15, LineHeight = 22, Opacity = 0 };
        var words = new StackPanel
        {
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(32, 0, 32, 48),
            Children = { Poster, new TextBlock { Text = $"Slide {place}", FontSize = 32 }, new Grid { Children = { _room, Line } } },
        };
        var slide = new Grid { Children = { picture, fade, words } };
        var poster = Poster;
        slide.SizeChanged += (_, size) =>
        {
            fade.Height = size.NewSize.Height * 0.6;
            var others = words.ActualHeight - (poster.Visibility == Visibility.Visible ? poster.ActualHeight + words.Spacing : 0);
            var room = Math.Min(240, size.NewSize.Height - others - 48 - 100);
            poster.Visibility = room < 120 ? Visibility.Collapsed : Visibility.Visible;
            if (room >= 120) (poster.Width, poster.Height) = (room / 1.5, room);
        };
        _slides.Children.Add(slide);
        var bitmap = new BitmapImage();
        using var stream = new MemoryStream(RowsWindow.WidePicture, writable: false).AsRandomAccessStream();
        await bitmap.SetSourceAsync(stream);
        picture.Source = bitmap;
        if (_slides.Children.Count == 1) return;
        var show = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromMilliseconds(300)) };
        Storyboard.SetTarget(show, slide);
        Storyboard.SetTargetProperty(show, "Opacity");
        var board = new Storyboard { Children = { show } };
        board.Completed += (_, _) =>
        {
            for (var under = _slides.Children.IndexOf(slide); under > 0; under--) _slides.Children.RemoveAt(0);
        };
        board.Begin();
    }

    /// <summary>Words, then a drawing in the line and a number in its colour.</summary>
    private static RichTextBlock WordsLine()
    {
        var gold = new SolidColorBrush(Color.FromArgb(255, 255, 190, 90));
        var line = new Paragraph();
        line.Inlines.Add(new Run { Text = string.Join(" · ", Enumerable.Range(0, 14).Select(number => $"Words {number}")) + " · " });
        line.Inlines.Add(new InlineUIContainer { Child = new Viewbox { Width = 11, Height = 11, Child = new SymbolIcon(Symbol.Favorite) { Foreground = gold } } });
        line.Inlines.Add(new Run { Text = "\u2060\u2009\u20608.4", Foreground = gold });
        return new RichTextBlock { FontSize = 15, LineHeight = 22, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis, IsTextSelectionEnabled = false, Blocks = { line } };
    }
}
