using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Windows.UI.ViewManagement;
using WinRT;

namespace CodeOnly;

/// <summary>Windows' sidebar with our own icons, a packed font, and brushes that change colour in place.</summary>
internal sealed partial class SidebarWindow : Window
{
    /// <summary>A ring over the whole square, and a dot in its far corner: shown at one scale, the dot stays small.</summary>
    private const string Ring = "F1 M 12 1 A 11 11 0 0 1 12 23 A 11 11 0 0 1 12 1 Z M 12 4 A 8 8 0 0 0 12 20 A 8 8 0 0 0 12 4 Z";
    private const string Dot = "F1 M 18 18 L 24 18 L 24 24 L 18 24 Z";

    private static readonly SolidColorBrush Pane = new();
    private static readonly SolidColorBrush ItemText = new(Colors.Text);

    private readonly ThemeSettings _settings;
    private readonly UISettings _windows = new();

    /// <summary>
    /// Our colours under WinUI's names. They work on the control itself, not on the app. The empty dictionary leaves a
    /// contrast theme to WinUI, which would use "Default" without it.
    /// </summary>
    private static void Paint(ResourceDictionary owner)
    {
        owner.ThemeDictionaries["HighContrast"] = new ResourceDictionary();
        foreach (var theme in (string[])["Light", "Default"])
        {
            owner.ThemeDictionaries[theme] = new ResourceDictionary
            {
                ["NavigationViewDefaultPaneBackground"] = Pane,
                ["NavigationViewExpandedPaneBackground"] = Pane,
                ["NavigationViewItemForeground"] = ItemText,
                ["NavigationViewItemForegroundSelected"] = ItemText,
            };
        }
    }

    public SidebarWindow(FlowDirection direction)
    {
        Pane.Color = Colors.Pane;
        ExtendsContentIntoTitleBar = true;
        Words = new TextBlock { Text = "Hamburgefonstiv", FontSize = 40, FontFamily = new FontFamily("ms-appx:///Fonts/Pacifico-Regular.ttf#Pacifico") };
        Plain = new TextBlock { Text = "Hamburgefonstiv", FontSize = 40 };
        Page = new ContentControl { Content = new StackPanel { Padding = new Thickness(40), Children = { Words, Plain } } };
        Sidebar = new NavigationView
        {
            IsPaneToggleButtonVisible = false,
            IsSettingsVisible = false,
            IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
            SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Disabled,
            Content = Page,
            MenuItems = { Item("First", Ring), Item("Second", Dot), Item("Third", Ring) },
            FooterMenuItems = { Item("Last", Dot) },
        };
        Sidebar.SelectionChanged += (_, _) => Changes++;
        Paint(Sidebar.Resources);
        Bar = new TitleBar { Title = "Sample", IsPaneToggleButtonVisible = true };
        Bar.PaneToggleRequested += (_, _) => Sidebar.IsPaneOpen = !Sidebar.IsPaneOpen;
        Root = new Grid
        {
            RequestedTheme = ElementTheme.Dark,
            FlowDirection = direction,
            Background = new SolidColorBrush(Colors.Page),
            RowDefinitions = { new() { Height = GridLength.Auto }, new() },
            Children = { Bar, Sidebar },
        };
        Grid.SetRow(Sidebar, 1);
        Content = Root;
        SetTitleBar(Bar);
        AppWindow.TitleBar.PreferredTheme = TitleBarTheme.Dark;
        _settings = ThemeSettings.CreateForWindowId(AppWindow.Id);
        _settings.Changed += (_, _) => ContrastChanges++;
    }

    public Grid Root { get; }

    public TitleBar Bar { get; }

    public NavigationView Sidebar { get; }

    public ContentControl Page { get; }

    public TextBlock Words { get; }

    public TextBlock Plain { get; }

    public int Changes { get; private set; }

    public int ContrastChanges { get; private set; }

    public bool IsContrast => _settings.HighContrast;

    public Color ContrastText => _windows.UIElementColor(UIElementType.WindowText);

    public static void Repaint(Color pane) => Pane.Color = pane;

    [DynamicWindowsRuntimeCast(typeof(Geometry))]
    private static NavigationViewItem Item(string name, string drawing) => new()
    {
        Content = name,
        Tag = name.Length,
        Icon = new PathIcon { Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), drawing), Width = 24, Height = 24 },
    };

    internal static class Colors
    {
        public static readonly Color Page = Color.FromArgb(255, 20, 20, 30);
        public static readonly Color Pane = Color.FromArgb(255, 60, 20, 90);
        public static readonly Color Other = Color.FromArgb(255, 20, 90, 40);
        public static readonly Color Text = Color.FromArgb(255, 250, 240, 120);
    }
}
