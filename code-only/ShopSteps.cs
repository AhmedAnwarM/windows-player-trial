using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PlayerTrial.Trial;
using Windows.ApplicationModel;
using Windows.Services.Store;
using Windows.UI;

namespace CodeOnly;

/// <summary>What Windows' store answers a program that the store didn't sell, and a tick box in colours of our own.</summary>
internal static partial class Steps
{
    private static readonly string[] Kinds = ["Durable"];

    private static async Task ShopAsync(Window window, Report report)
    {
        try
        {
            report.Note("signed by", $"{Package.Current.SignatureKind}");
        }
        catch (Exception error)
        {
            report.Note("no package", $"{error.GetType().FullName} 0x{error.HResult:X8}");
        }
        StoreContext store;
        try
        {
            store = StoreContext.GetDefault();
            WinRT.Interop.InitializeWithWindow.Initialize(store, WinRT.Interop.WindowNative.GetWindowHandle(window));
            store.OfflineLicensesChanged += (_, _) => { };
            report.Note("the store", "is there");
        }
        catch (Exception error)
        {
            report.Note("the store", $"{error.GetType().FullName} 0x{error.HResult:X8}");
            return;
        }
        await AskAsync("licences", async () => $"{(await store.GetAppLicenseAsync()).AddOnLicenses.Count}");
        await AskAsync("bought", async () => Told(await store.GetUserCollectionAsync(Kinds)));
        await AskAsync("for sale", async () => Told(await store.GetAssociatedStoreProductsAsync(Kinds)));
        await AskAsync("a purchase key", async () => $"'{await store.GetCustomerPurchaseIdAsync("a.b.c", "")}'");
        await AskAsync("a collections key", async () => $"'{await store.GetCustomerCollectionsIdAsync("a.b.c", "")}'");

        async Task AskAsync(string what, Func<Task<string>> ask)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string said;
            try
            {
                said = await ask().WaitAsync(TimeSpan.FromSeconds(8));
            }
            catch (Exception error)
            {
                said = $"{error.GetType().FullName} 0x{error.HResult:X8}";
            }
            report.Note(what, $"{said} after {clock.ElapsedMilliseconds} ms");
        }

        static string Told(StoreProductQueryResult answer) => $"{answer.Products.Count}, error {answer.ExtendedError?.GetType().Name ?? "none"} 0x{answer.ExtendedError?.HResult ?? 0:X8}";
    }

    private static async Task TickAsync(Report report)
    {
        var (ink, ground, accent) = (new SolidColorBrush(Color.FromArgb(255, 235, 235, 240)), new SolidColorBrush(Color.FromArgb(255, 20, 30, 40)), new SolidColorBrush(Color.FromArgb(255, 60, 160, 80)));
        var clicks = 0;
        var column = new StackPanel { Spacing = 24, Width = 480, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        List<CheckBox> boxes = [];
        foreach (var direction in (FlowDirection[])[FlowDirection.LeftToRight, FlowDirection.RightToLeft])
            foreach (var isOn in (bool[])[false, true])
            {
                var box = new CheckBox
                {
                    Content = new TextBlock
                    {
                        Text = direction == FlowDirection.LeftToRight ? "A long line about something that is optional, long enough to need a second line here." : "سطر طويل عن شيء اختياري، وطوله يكفي ليحتاج إلى سطر ثانٍ في هذا المكان الضيق.",
                        TextWrapping = TextWrapping.Wrap, Foreground = ink,
                    },
                    IsChecked = isOn, FlowDirection = direction, VerticalContentAlignment = VerticalAlignment.Center,
                };
                foreach (var theme in (string[])["Light", "Default"])
                    box.Resources.ThemeDictionaries[theme] = new ResourceDictionary
                    {
                        ["CheckBoxCheckBackgroundFillUnchecked"] = ground, ["CheckBoxCheckBackgroundStrokeUnchecked"] = ink,
                        ["CheckBoxCheckBackgroundFillChecked"] = accent, ["CheckBoxCheckBackgroundStrokeChecked"] = accent,
                        ["CheckBoxCheckGlyphForegroundChecked"] = ground,
                    };
                box.Click += (_, _) => clicks++;
                boxes.Add(box);
                column.Children.Add(box);
            }
        var window = new Window { Content = new Grid { Background = ground, Children = { column } } };
        window.AppWindow.MoveAndResize(Area);
        window.Activate();
        Screen.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        await Task.Delay(1200);
        report.Note("the boxes", string.Join("; ", boxes.Select(box => $"{box.ActualWidth:0}×{box.ActualHeight:0}")));
        await PictureAsync(report, "180-tick.png");
        boxes[0].Focus(FocusState.Keyboard);
        await Task.Delay(300);
        Send(0x20, 1);
        await Task.Delay(500);
        report.Check("the space bar ticks it, and that is a click", boxes[0].IsChecked == true && clicks == 1, $"{boxes[0].IsChecked}, {clicks}");
        boxes[1].IsChecked = false;
        report.Check("setting it is no click", clicks == 1, $"{clicks}");
        await PictureAsync(report, "181-ticked.png");
        window.Close();
    }
}
