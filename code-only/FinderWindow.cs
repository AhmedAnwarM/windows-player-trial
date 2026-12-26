using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI;

namespace CodeOnly;

/// <summary>A page to look for things: a sidebar that opens it, a field with a picture in front, buttons with lists, and grids of tiles under each other.</summary>
internal sealed partial class FinderWindow : Window
{
    /// <summary>When the field asks for the keyboard after a click in the sidebar opened its page.</summary>
    public enum Moment
    {
        Next,
        NextAndLow,
        Loaded,
        LoadedAndLow,
    }

    private readonly StackPanel _choices = new() { Orientation = Orientation.Horizontal, Spacing = 8, TabFocusNavigation = KeyboardNavigationMode.Once };
    private readonly UniformGridLayout _layout = new() { MinRowSpacing = 16, MinColumnSpacing = 16 };

    public FinderWindow(FlowDirection direction, Moment moment = Moment.LoadedAndLow)
    {
        Field = new TextBox { PlaceholderText = "Look for something", Padding = new Thickness(44, 8, 8, 8) };
        Field.TextChanged += (_, _) => Changes++;
        Field.Loaded += (_, _) => Log.Add("loaded");
        Field.GotFocus += (_, _) => Log.Add("has it");
        Field.LostFocus += (_, _) => Log.Add("lost it");
        Field.KeyDown += (_, press) =>
        {
            if (press.Key != VirtualKey.Escape || Field.Text.Length == 0) return;
            press.Handled = true;
            Field.Text = "";
        };
        var mark = new Viewbox
        {
            Child = new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 20, Height = 20, Fill = new SolidColorBrush(Color.FromArgb(255, 200, 60, 60)) },
            Width = 20,
            Height = 20,
            Margin = new Thickness(12, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        var head = new Grid
        {
            Margin = new Thickness(24),
            ColumnDefinitions = { new() { MaxWidth = 560 } },
            Children = { Field, mark },
        };
        Tiles = new ItemsRepeater { Layout = _layout, ItemTemplate = new Factory(), ItemsSource = Enumerable.Range(0, 60).Select(place => (object)place).ToList() };
        var grid = new StackPanel { Margin = new Thickness(24, 0, 24, 0), Children = { new TextBlock { Text = "Sixty" }, Tiles } };
        grid.SizeChanged += (_, size) =>
        {
            var columns = Math.Max(1, (int)Math.Round((size.NewSize.Width + 16) / 176));
            (_layout.MaximumRowsOrColumns, _layout.MinItemWidth) = (columns, Math.Floor((size.NewSize.Width - 16 * (columns - 1)) / columns));
            Columns = columns;
        };
        Draw(null);
        Scroller = new ScrollViewer
        {
            Content = new Grid
            {
                Children = { new StackPanel { Spacing = 24, XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled, Children = { _choices, grid, new TextBlock { Text = "The end" } } } },
            },
        };
        Grid.SetRow(Scroller, 1);
        Finder = new Grid { RowDefinitions = { new() { Height = GridLength.Auto }, new() }, Children = { head, Scroller } };
        Page = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = new TextBlock { Text = "Another page" },
        };
        Sidebar = new NavigationView
        {
            PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
            OpenPaneLength = 200,
            IsSettingsVisible = false,
            IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
            SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Disabled,
            Content = Page,
            MenuItems = { new NavigationViewItem { Content = "First" }, new NavigationViewItem { Content = "Finder" } },
        };
        Sidebar.ItemInvoked += (_, asked) =>
        {
            var isFinder = asked.InvokedItem as string == "Finder";
            Page.Content = isFinder ? Finder : new TextBlock { Text = "Another page" };
            if (isFinder) Ask(moment);
        };
        var root = new Grid { FlowDirection = direction, RequestedTheme = ElementTheme.Dark, Children = { Sidebar } };
        root.KeyDown += (_, press) => Keys.Add($"{press.Key}");
        Content = root;
    }

    private void Ask(Moment moment)
    {
        switch (moment)
        {
            case Moment.Next: DispatcherQueue.TryEnqueue(Focus); break;
            case Moment.NextAndLow: DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, Focus); break;
            default:
                Field.Loaded += Loaded;
                break;
        }

        void Loaded(object sender, RoutedEventArgs loaded)
        {
            Field.Loaded -= Loaded;
            if (moment == Moment.Loaded) Focus();
            else DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, Focus);
        }

        void Focus() => Log.Add($"asked {Field.Focus(FocusState.Programmatic)}");
    }

    public List<string> Log { get; } = [];

    public NavigationView Sidebar { get; }

    public ContentControl Page { get; }

    public Grid Finder { get; }

    public TextBox Field { get; }

    public ScrollViewer Scroller { get; }

    public ItemsRepeater Tiles { get; }

    public int Columns { get; private set; }

    public int Changes { get; set; }

    public List<string> Keys { get; } = [];

    public string? Chosen { get; private set; }

    [WinRT.DynamicWindowsRuntimeCast(typeof(Control))]
    public Control Button(int place) => (Control)_choices.Children[place];

    /// <summary>New buttons each time, as the chosen one looks different. The keyboard goes to the new one.</summary>
    private void Draw(string? chosen)
    {
        Chosen = chosen;
        _choices.Children.Clear();
        foreach (var name in (string[])["Kind", "Year"])
        {
            var button = new DropDownButton { Content = name == "Year" && chosen is not null ? chosen : name };
            button.Click += async (_, _) =>
            {
                // What there is to choose is read first.
                await Task.Delay(30);
                var list = new MenuFlyout();
                foreach (var year in Enumerable.Range(1, 40)) list.Items.Add(Item(name, $"{year}"));
                list.ShowAt(button, new FlyoutShowOptions { Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft });
            };
            _choices.Children.Add(button);
        }
    }

    private RadioMenuFlyoutItem Item(string group, string words)
    {
        var item = new RadioMenuFlyoutItem { Text = words, GroupName = group, IsChecked = words == Chosen };
        item.Click += (_, _) =>
        {
            Draw(words);
            DispatcherQueue.TryEnqueue(() => Button(1).Focus(FocusState.Programmatic));
        };
        return item;
    }

    private sealed partial class Factory : IElementFactory
    {
        private readonly Stack<UIElement> _spare = new();

        public UIElement GetElement(ElementFactoryGetArgs args) =>
            _spare.TryPop(out var tile) ? tile : new Button { Content = $"{args.Data}", Height = 100, HorizontalAlignment = HorizontalAlignment.Stretch };

        public void RecycleElement(ElementFactoryRecycleArgs args) => _spare.Push(args.Element);
    }
}
