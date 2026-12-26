using Microsoft.UI.System;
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

    private readonly SolidColorBrush _pane = new(Colors.Pane);
    private readonly SolidColorBrush _text = new(Colors.Text);
    private readonly ThemeSettings _settings;
    private readonly UISettings _windows = new();

    public SidebarWindow(ResourceDictionary app)
    {
        foreach (var theme in (string[])["Light", "Default"])
        {
            app.ThemeDictionaries[theme] = new ResourceDictionary
            {
                ["NavigationViewDefaultPaneBackground"] = _pane,
                ["NavigationViewExpandedPaneBackground"] = _pane,
                ["NavigationViewItemForeground"] = _text,
                ["NavigationViewItemForegroundSelected"] = _text,
            };
        }
        ExtendsContentIntoTitleBar = true;
        Words = new TextBlock { Text = "Hamburgefonstiv", FontSize = 40, FontFamily = new FontFamily("ms-appx:///Fonts/Pacifico-Regular.ttf#Pacifico") };
        Plain = new TextBlock { Text = "Hamburgefonstiv", FontSize = 40 };
        Page = new ContentControl { Content = new StackPanel { Padding = new Thickness(40), Children = { Words, Plain } } };
        Sidebar = new NavigationView
        {
            PaneTitle = "Sample",
            IsSettingsVisible = false,
            IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
            SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Disabled,
            Content = Page,
            MenuItems = { Item("First", Ring), Item("Second", Dot), Item("Third", Ring) },
            FooterMenuItems = { Item("Last", Dot) },
        };
        Sidebar.SelectionChanged += (_, _) => Changes++;
        Root = new Grid { RequestedTheme = ElementTheme.Dark, Children = { Sidebar } };
        Content = Root;
        _settings = ThemeSettings.CreateForWindowId(AppWindow.Id);
        _settings.Changed += (_, _) => ContrastChanges++;
    }

    public Grid Root { get; }

    public NavigationView Sidebar { get; }

    public ContentControl Page { get; }

    public TextBlock Words { get; }

    public TextBlock Plain { get; }

    public int Changes { get; private set; }

    public int ContrastChanges { get; private set; }

    public bool IsContrast => _settings.HighContrast;

    public Color ContrastText => _windows.UIElementColor(UIElementType.WindowText);

    public void Repaint(Color pane) => _pane.Color = pane;

    [DynamicWindowsRuntimeCast(typeof(Geometry))]
    private static NavigationViewItem Item(string name, string drawing) => new()
    {
        Content = name,
        Tag = name.Length,
        Icon = new PathIcon { Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), drawing), Width = 24, Height = 24 },
    };

    internal static class Colors
    {
        public static readonly Color Pane = Color.FromArgb(255, 60, 20, 90);
        public static readonly Color Other = Color.FromArgb(255, 20, 90, 40);
        public static readonly Color Text = Color.FromArgb(255, 250, 240, 120);
    }
}
