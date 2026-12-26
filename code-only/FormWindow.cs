using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using WinRT;

namespace CodeOnly;

/// <summary>Pages over each other with a form: going back, keys, our colours in fields, buttons and dialogs.</summary>
internal sealed partial class FormWindow : Window
{
    private const string Arrow = "F1 M 0 12 L 12 0 L 12 24 Z";

    public static readonly Color Page = Color.FromArgb(255, 20, 20, 30);
    public static readonly Color FieldColour = Color.FromArgb(255, 70, 20, 60);
    public static readonly Color Resting = Color.FromArgb(255, 20, 90, 110);
    public static readonly Color Hovered = Color.FromArgb(255, 110, 90, 20);
    public static readonly Color DialogColour = Color.FromArgb(255, 30, 70, 40);
    public static readonly Color ArrowColour = Color.FromArgb(255, 250, 240, 120);

    private readonly ContentControl _shown = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch,
        IsTabStop = false,
        ContentTransitions = [new ContentThemeTransition()],
    };

    private readonly StackPanel _parts;

    public FormWindow(FlowDirection direction)
    {
        ExtendsContentIntoTitleBar = true;
        Field = Painted(new TextBox { PlaceholderText = "address", FlowDirection = FlowDirection.LeftToRight });
        Secret = Painted(new PasswordBox { Password = "a made-up word", PasswordRevealMode = PasswordRevealMode.Hidden });
        Go = Button("Go on", () => Clicks++);
        Pick = Button("Pick", () => { });
        var menu = new MenuFlyout();
        foreach (var name in (string[])["One", "Two"])
        {
            var item = new RadioMenuFlyoutItem { Text = name, GroupName = "pick" };
            item.Click += (_, _) => Picked = name;
            menu.Items.Add(item);
        }
        Pick.Flyout = menu;
        Drawing = new PathIcon { Data = Shape(Arrow), Width = 24, Height = 24, Foreground = new SolidColorBrush(ArrowColour) };
        Mark = new Viewbox { Width = 96, Height = 96, Child = Drawing, HorizontalAlignment = HorizontalAlignment.Left };
        Field.KeyDown += (_, press) =>
        {
            if (press.Key != VirtualKey.Enter) return;
            press.Handled = true;
            Entered++;
            Secret.Focus(FocusState.Programmatic);
        };
        _parts = new StackPanel { Spacing = 12, MaxWidth = 500, Children = { Field, Secret, Go, Pick, Mark } };
        Unturned = new Viewbox { Width = 96, Height = 96, Child = new PathIcon { Data = Shape(Arrow), Width = 24, Height = 24, Foreground = new SolidColorBrush(ArrowColour), FlowDirection = FlowDirection.LeftToRight }, HorizontalAlignment = HorizontalAlignment.Left };
        _parts.Children.Add(Unturned);
        First = new ScrollViewer { Content = new Grid { Padding = new Thickness(30), Children = { _parts } } };
        Second = new StackPanel { Children = { Button("Only here", () => { }) } };
        Sidebar = new NavigationView
        {
            IsPaneToggleButtonVisible = false,
            IsSettingsVisible = false,
            IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
            SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Disabled,
            Content = _shown,
            MenuItems = { Item("First", 0), Item("Second", 1) },
        };
        Sidebar.ItemInvoked += (_, chosen) => Invoked.Add(chosen.InvokedItemContainer?.Tag is int tag ? tag : -1);
        Bar = new TitleBar { Title = "Sample", IsBackButtonVisible = true, IsBackButtonEnabled = true, IsPaneToggleButtonVisible = true };
        Bar.BackRequested += (_, _) => Backs++;
        Root = new Grid
        {
            RequestedTheme = ElementTheme.Dark,
            FlowDirection = direction,
            Background = new SolidColorBrush(Page),
            RowDefinitions = { new() { Height = GridLength.Auto }, new() },
            Children = { Bar, Sidebar },
        };
        Grid.SetRow(Sidebar, 1);
        Root.KeyDown += (_, press) => Keys.Add($"{(Held(VirtualKey.Control) ? "Ctrl+" : "")}{(Held(VirtualKey.Menu) ? "Alt+" : "")}{press.Key}{(press.Handled ? " handled" : "")}");
        Root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, press) =>
        {
            if (press.GetCurrentPoint(Root).Properties.PointerUpdateKind == PointerUpdateKind.XButton1Pressed) SideButtons++;
        }), true);
        Content = Root;
        SetTitleBar(Bar);
        Show(First);
    }

    public Grid Root { get; }

    public TitleBar Bar { get; }

    public NavigationView Sidebar { get; }

    public TextBox Field { get; }

    public PasswordBox Secret { get; }

    public Button Go { get; }

    public Button Pick { get; }

    public PathIcon Drawing { get; }

    public Viewbox Mark { get; }

    public Viewbox Unturned { get; }

    public StackPanel Parts => _parts;

    public FrameworkElement First { get; }

    public FrameworkElement Second { get; }

    public List<int> Invoked { get; } = [];

    public List<string> Keys { get; } = [];

    public string Picked { get; private set; } = "";

    public int Clicks { get; private set; }

    public int Backs { get; private set; }

    public int Entered { get; private set; }

    public int SideButtons { get; private set; }

    public void Show(FrameworkElement page) => _shown.Content = page;

    /// <summary>Finds items by their class in lists that belong to WinUI, as LINQ does it.</summary>
    [DynamicWindowsRuntimeCast(typeof(NavigationViewItem))]
    [DynamicWindowsRuntimeCast(typeof(Button))]
    public string Found()
    {
        var item = Sidebar.MenuItems.Concat(Sidebar.FooterMenuItems).OfType<NavigationViewItem>().FirstOrDefault(item => item.Tag is int tag && tag == 1);
        var buttons = _parts.Children.OfType<Button>().Count();
        Sidebar.SelectedItem = item;
        return $"{item?.Content}, {buttons} buttons, selected {(Sidebar.SelectedItem is NavigationViewItem chosen ? chosen.Content : "nothing")}";
    }

    [DynamicWindowsRuntimeCast(typeof(UIElement))]
    public bool Say(string words)
    {
        AutomationPeer? peer = null;
        for (DependencyObject? place = _parts; place is not null && peer is null; place = VisualTreeHelper.GetParent(place))
            if (place is UIElement element) peer = FrameworkElementAutomationPeer.CreatePeerForElement(element);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.ImportantMostRecent, words, "Sample");
        return peer is not null;
    }

    public (ContentDialog Dialog, TextBox Field) Question()
    {
        var field = Painted(new TextBox());
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            RequestedTheme = Root.ActualTheme,
            FlowDirection = Root.FlowDirection,
            Title = new TextBlock { Text = "A question" },
            Content = field,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
        };
        Colour(dialog, new() { ["ContentDialogBackground"] = DialogColour, ["ContentDialogTopOverlay"] = DialogColour, ["AccentButtonBackground"] = Hovered, ["ButtonBackground"] = FieldColour });
        field.KeyDown += (_, press) =>
        {
            if (press.Key != VirtualKey.Enter) return;
            press.Handled = true;
            dialog.Hide();
        };
        dialog.Opened += (_, _) => field.Focus(FocusState.Programmatic);
        return (dialog, field);
    }

    private static bool Held(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static NavigationViewItem Item(string name, int tag) => new() { Content = name, Tag = tag };

    private static T Painted<T>(T field) where T : Control
    {
        Colour(field, new()
        {
            ["TextControlBackground"] = FieldColour,
            ["TextControlBackgroundPointerOver"] = FieldColour,
            ["TextControlBackgroundFocused"] = FieldColour,
        });
        return field;
    }

    private static Button Button(string name, Action clicked)
    {
        var button = new Button { Content = new TextBlock { Text = name }, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Stretch };
        Colour(button, new() { ["ButtonBackground"] = Resting, ["ButtonBackgroundPointerOver"] = Hovered });
        button.Click += (_, _) => clicked();
        return button;
    }

    private static void Colour(FrameworkElement control, Dictionary<string, Color> colours)
    {
        foreach (var theme in (string[])["Light", "Default"])
        {
            var own = new ResourceDictionary();
            foreach (var (name, colour) in colours) own[name] = new SolidColorBrush(colour);
            control.Resources.ThemeDictionaries[theme] = own;
        }
        control.Resources.ThemeDictionaries["HighContrast"] = new ResourceDictionary();
    }

    [DynamicWindowsRuntimeCast(typeof(Geometry))]
    private static Geometry Shape(string path) => (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), path);
}
