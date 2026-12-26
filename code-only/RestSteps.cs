using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using PlayerTrial.Trial;
using Windows.Graphics;

namespace CodeOnly;

/// <summary>A row that a finger scrolls comes to rest with a whole block at its start; a wheel stops anywhere.</summary>
internal static partial class Steps
{
    private static async Task RestAsync(Report report)
    {
        const int blocks = 20;
        const double block = 150, gap = 24, stride = block + gap, side = 40;
        foreach (var isMirrored in (bool[])[false, true])
        {
            var name = isMirrored ? "right to left" : "left to right";
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = gap, Margin = new Thickness(side, 0, side, 0) };
            for (var place = 0; place < blocks; place++) row.Children.Add(new Border { Width = block, Height = 200, Background = new SolidColorBrush(place % 2 == 0 ? TripWindow.Mark : TripWindow.Strip) });
            var view = new ScrollView
            {
                Content = row,
                ContentOrientation = ScrollingContentOrientation.Horizontal,
                HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden,
                VerticalScrollMode = ScrollingScrollMode.Disabled,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var window = new Window { Content = new Grid { FlowDirection = isMirrored ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, Background = new SolidColorBrush(TripWindow.Page), Children = { view } } };
            window.AppWindow.MoveAndResize(new RectInt32(20, 20, 960, 600));
            window.Activate();
            await Task.Delay(1000);
            var end = view.ScrollableWidth;
            var points = view.ScrollPresenter.HorizontalSnapPoints;
            points.Add(new RepeatedScrollSnapPoint(0, stride, 0, end - (stride / 2), ScrollSnapPointsAlignment.Near));
            points.Add(new ScrollSnapPoint(end, ScrollSnapPointsAlignment.Near));
            var way = isMirrored ? 1 : -1;
            foreach (var by in (int[])[230, 330, 90])
            {
                var before = view.HorizontalOffset;
                if (!await DragAsync(500 - (way * by / 2), 320, way * by, 0)) report.Fail($"{name}: a finger", "none here");
                await Task.Delay(1800);
                var at = view.HorizontalOffset;
                var off = Math.Abs(at - (Math.Round(at / stride) * stride));
                report.Check($"{name}: rests on a block after {by}", off < 1, $"from {before:0} to {at:0}, {at / stride:0.00} blocks");
            }
            var from = view.HorizontalOffset;
            view.ScrollBy(100, 0, new ScrollingScrollOptions(ScrollingAnimationMode.Auto, ScrollingSnapPointsMode.Ignore));
            await Task.Delay(1000);
            report.Check($"{name}: a wheel stops where it is", Math.Abs(view.HorizontalOffset - from - 100) < 2, $"{from:0} to {view.HorizontalOffset:0}");
            view.ScrollBy(700, 0);
            await Task.Delay(1200);
            var page = view.HorizontalOffset;
            report.Check($"{name}: an arrow lands on a block", Math.Abs(page - (Math.Round(page / stride) * stride)) < 1, $"{page / stride:0.00} blocks");
            view.ScrollTo(end, 0);
            await Task.Delay(1200);
            report.Check($"{name}: its end can be reached", Math.Abs(view.HorizontalOffset - end) < 1, $"{view.HorizontalOffset:0} of {end:0}");
            window.Close();
            await Task.Delay(300);
        }
    }
}
