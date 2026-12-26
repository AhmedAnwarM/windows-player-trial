using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinRT;

namespace CodeOnly;

/// <summary>A button with its own look, and a row of 20,000 cards that only makes the ones on screen.</summary>
internal sealed partial class MainWindow : Window
{
    public const int Cards = 20_000;

    public MainWindow()
    {
        Title = "Code only";
        Press = new Button { Content = "Press", Style = Look.Button(), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(40) };
        Press.Click += (_, _) => Presses++;
        Factory = new CardFactory();
        Row = new ItemsRepeater
        {
            ItemsSource = Enumerable.Range(0, Cards).Select(index => $"Card {index}").ToList(),
            ItemTemplate = Factory,
            Layout = new StackLayout { Orientation = Orientation.Horizontal, Spacing = 12 },
        };
        Scroller = new ScrollViewer
        {
            Content = Row,
            HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        Page = new Grid { Style = Look.Page(), RowDefinitions = { new() { Height = GridLength.Auto }, new() } };
        Grid.SetRow(Scroller, 1);
        Page.Children.Add(Press);
        Page.Children.Add(Scroller);
        Content = Page;
    }

    public Grid Page { get; }

    public Button Press { get; }

    public ItemsRepeater Row { get; }

    public ScrollViewer Scroller { get; }

    public CardFactory Factory { get; }

    public int Presses { get; private set; }
}

/// <summary>Makes a card, or fills one that scrolled away.</summary>
internal sealed partial class CardFactory : IElementFactory
{
    private readonly Stack<Button> _spare = new();

    public int Made { get; private set; }

    public UIElement GetElement(ElementFactoryGetArgs args)
    {
        if (!_spare.TryPop(out var card))
        {
            card = new Button { Width = 160, Height = 220 };
            Made++;
        }
        card.Content = args.Data;
        return card;
    }

    [DynamicWindowsRuntimeCast(typeof(Button))]
    public void RecycleElement(ElementFactoryRecycleArgs args)
    {
        if (args.Element is Button card) _spare.Push(card);
    }
}
