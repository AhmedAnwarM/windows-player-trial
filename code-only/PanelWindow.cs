using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace CodeOnly;

/// <summary>Rows with a switch at their end, and a dialog that takes four digits as they are typed.</summary>
internal sealed partial class PanelWindow : Window
{
    public static readonly Color On = Color.FromArgb(255, 200, 90, 30);
    public static readonly Color Off = Color.FromArgb(255, 30, 60, 120);

    public PanelWindow(FlowDirection direction, bool byCharacter = true)
    {
        _byCharacter = byCharacter;
        Switch = new ToggleSwitch { OnContent = "", OffContent = "", MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Right };
        AutomationProperties.SetName(Switch, "One");
        foreach (var theme in (string[])["Light", "Default"])
        {
            var colours = new ResourceDictionary();
            foreach (var state in (string[])["", "PointerOver", "Pressed"])
            {
                colours[$"ToggleSwitchFillOn{state}"] = colours[$"ToggleSwitchStrokeOn{state}"] = new SolidColorBrush(On);
                colours[$"ToggleSwitchFillOff{state}"] = new SolidColorBrush(Off);
            }
            Switch.Resources.ThemeDictionaries[theme] = colours;
        }
        Switch.Toggled += (_, _) => Toggles++;
        Grid.SetColumn(Switch, 1);
        Row = new Grid
        {
            Width = 500,
            Padding = new Thickness(12),
            Background = new SolidColorBrush(Color.FromArgb(255, 40, 40, 50)),
            ColumnDefinitions = { new(), new() { Width = GridLength.Auto } },
            Children = { new TextBlock { Text = "One", VerticalAlignment = VerticalAlignment.Center }, Switch },
        };
        Opener = new Button { Content = "Ask" };
        Opener.Click += (_, _) => Ask();
        Content = new Grid
        {
            FlowDirection = direction,
            RequestedTheme = ElementTheme.Dark,
            Background = new SolidColorBrush(Color.FromArgb(255, 20, 20, 30)),
            Children = { new StackPanel { Margin = new Thickness(24), Spacing = 12, Children = { Row, Opener } } },
        };
    }

    private readonly bool _byCharacter;

    public ToggleSwitch Switch { get; }

    public Grid Row { get; }

    public Button Opener { get; }

    public int Toggles { get; private set; }

    public PasswordBox? Digits { get; private set; }

    public TextBlock? Said { get; private set; }

    public List<string> Taken { get; } = [];

    public List<string> Seen { get; } = [];

    public List<char> Characters { get; } = [];

    public ContentDialogResult? Result { get; private set; }

    /// <summary>Four digits, twice the same; it closes by itself.</summary>
    private async void Ask()
    {
        var digits = Digits = new PasswordBox
        {
            MaxLength = 4,
            FlowDirection = FlowDirection.LeftToRight,
            HorizontalAlignment = HorizontalAlignment.Center,
            Width = 160,
            PasswordRevealMode = PasswordRevealMode.Hidden,
            InputScope = new InputScope { Names = { new InputScopeName(InputScopeNameValue.NumericPin) } },
        };
        Said = new TextBlock { Text = "Choose four digits" };
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = "Digits",
            CloseButtonText = "Cancel",
            RequestedTheme = ElementTheme.Dark,
            Content = new StackPanel { Spacing = 12, Children = { Said, digits } },
        };
        // Refused before it arrives: setting the field's text again would send its cursor to the start.
        digits.CharacterReceived += (_, came) =>
        {
            Characters.Add(came.Character);
            if (_byCharacter && !char.IsControl(came.Character) && !char.IsAsciiDigit(came.Character)) came.Handled = true;
        };
        digits.PreviewKeyDown += (_, press) =>
        {
            if (!_byCharacter && press.Key is >= Windows.System.VirtualKey.A and <= Windows.System.VirtualKey.Z) press.Handled = true;
        };
        digits.PasswordChanged += (_, _) =>
        {
            Seen.Add(digits.Password);
            var typed = digits.Password;
            var kept = string.Concat(typed.Where(char.IsAsciiDigit));
            if (kept != typed)
            {
                digits.Password = kept;
                return;
            }
            if (kept.Length < 4) return;
            Taken.Add(kept);
            if (Taken is [var first, var second] && first == second)
            {
                dialog.Hide();
                return;
            }
            digits.Password = "";
            Said.Text = "Once more";
        };
        dialog.Opened += (_, _) => digits.Focus(FocusState.Programmatic);
        Result = await dialog.ShowAsync();
    }
}
