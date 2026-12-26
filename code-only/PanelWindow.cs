using Microsoft.UI.Input;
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

    public PanelWindow(FlowDirection direction)
    {
        Switch = new ToggleSwitch { OnContent = "", OffContent = "", MinWidth = 0, Margin = new Thickness(0, -10, -12, -10), HorizontalAlignment = HorizontalAlignment.Right };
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

    public ToggleSwitch Switch { get; }

    public Grid Row { get; }

    public Button Opener { get; }

    public int Toggles { get; private set; }

    public PasswordBox? Digits { get; private set; }

    public TextBlock? Said { get; private set; }

    public List<string> Taken { get; } = [];

    public List<string> Seen { get; } = [];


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
        // A letter never arrives: taken out afterwards, it would send the field's cursor to the start.
        digits.PreviewKeyDown += (_, press) =>
        {
            var isForWriting = (int)press.Key is (>= 0x41 and <= 0x5A) or 0x20 or (>= 0xBA and <= 0xE2);
            var isWithControl = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            if (isForWriting && !isWithControl) press.Handled = true;
        };
        digits.PasswordChanged += (_, _) =>
        {
            Seen.Add(digits.Password);
            var typed = digits.Password;
            var kept = string.Concat(typed.Where(char.IsAsciiDigit));
            if (kept != typed)
            {
                digits.Password = "";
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
