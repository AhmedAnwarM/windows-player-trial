using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WinRT;

namespace CodeOnly;

/// <summary>
/// A ribbon uncovered along its middle by a round pen, a line that runs around a rounded box, and shapes that grow and fade: all by the
/// compositor, so nothing the program does meanwhile can hold them up.
/// </summary>
internal sealed partial class InkWindow : Window
{
    public const double RibbonWidth = 400, RibbonHeight = 100;
    public static readonly Color Page = Color.FromArgb(255, 16, 20, 40), Left = Color.FromArgb(255, 255, 120, 80), Right = Color.FromArgb(255, 80, 120, 255);

    /// <summary>The ribbon's outline, and the way of the pen through its middle.</summary>
    private const string Ribbon = "M 20 60 C 80 -20 140 -20 200 40 C 260 100 320 100 380 20 L 388 36 C 330 120 250 120 190 58 C 140 4 90 4 32 74 Z";
    private static readonly Vector2[] Way = [new(26, 67), new(85, -8), new(140, -8), new(195, 49), new(255, 110), new(325, 110), new(384, 28)];

    public InkWindow()
    {
        AppWindow.IsShownInSwitchers = true;
        Content = Root;
        var compositor = Compositor;
        Pen = compositor.CreatePropertySet();
        Pen.InsertScalar("Way", 0);

        // Side by side: the ribbon itself, and the one that is uncovered, plain and at twice the size.
        Place(Shape(Ribbon, Gradient()), 20, 20);
        Uncover(Covered, 1, 1, trimOnly: true);
        Place(Covered, 460, 20);
        Uncover(Sure, 1, 1, trimOnly: false);
        Place(Sure, 460, 140);
        var big = Shape(Ribbon, Gradient());
        big.RenderTransform = new ScaleTransform { ScaleX = 2, ScaleY = 2 };
        Place(big, 20, 140);
        Uncover(Large, 2, 1, trimOnly: false);
        Place(Large, 20, 340);
        Uncover(Finer, 2, 2, trimOnly: false);
        Place(Finer, 20 + 2 * RibbonWidth + 40, 340);

        Ring(Runner, new Vector2(120, 90), 30, 10);
        Place(Runner, 20, 560);
        Mark.Fill = new SolidColorBrush(Left);
        Place(Mark, 240, 560);
        Glow.Fill = new RadialGradientBrush
        {
            GradientStops = { new GradientStop { Color = Left, Offset = 0 }, new GradientStop { Color = Color.FromArgb(0, Left.R, Left.G, Left.B), Offset = 1 } },
        };
        Place(Glow, 380, 560);
    }

    public Canvas Root { get; } = new() { Background = new SolidColorBrush(Page), FlowDirection = FlowDirection.LeftToRight };

    /// <summary>How far the pen went, from 0 to 1.</summary>
    public CompositionPropertySet Pen { get; }

    public Canvas Covered { get; } = new();

    public Canvas Sure { get; } = new();

    public Canvas Large { get; } = new();

    public Canvas Finer { get; } = new();

    public Canvas Runner { get; } = new() { Width = 140, Height = 110 };

    public CompositionRoundedRectangleGeometry? Line { get; private set; }

    public Microsoft.UI.Xaml.Shapes.Rectangle Mark { get; } = new() { Width = 100, Height = 100 };

    public Microsoft.UI.Xaml.Shapes.Ellipse Glow { get; } = new() { Width = 100, Height = 100 };

    public int Pieces { get; private set; }

    private void Place(FrameworkElement part, double x, double y)
    {
        Canvas.SetLeft(part, x);
        Canvas.SetTop(part, y);
        Root.Children.Add(part);
    }

    private static LinearGradientBrush Gradient() => new()
    {
        MappingMode = BrushMappingMode.Absolute,
        StartPoint = new(20, 0),
        EndPoint = new(388, 0),
        GradientStops = { new GradientStop { Color = Left, Offset = 0 }, new GradientStop { Color = Right, Offset = 1 } },
    };

    [DynamicWindowsRuntimeCast(typeof(Geometry))]
    private static Microsoft.UI.Xaml.Shapes.Path Shape(string drawing, Brush colour) =>
        new() { Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), drawing), Fill = colour };

    /// <summary>
    /// The ribbon through a mask of short round strokes, each drawn as the pen comes to it. The ribbon itself stands in a part of the page
    /// that isn't seen.
    /// </summary>
    /// <param name="size">How many times larger it is shown.</param>
    /// <param name="detail">How many times finer it is painted before it is shown.</param>
    private void Uncover(Canvas place, double size, double detail, bool trimOnly)
    {
        var compositor = Compositor;
        var scale = (float)(size * detail);
        var (width, height) = ((float)RibbonWidth * scale, (float)RibbonHeight * scale);
        var ribbon = Shape(Ribbon, Gradient());
        ribbon.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
        var unseen = new Canvas { Width = width, Height = height, Children = { ribbon } };
        place.Children.Add(new Canvas { Opacity = 0, Children = { unseen } });
        var strokes = compositor.CreateShapeVisual();
        strokes.Size = new Vector2(width, height);
        List<Vector2> points = [Way[0]];
        for (var curve = 0; curve + 3 < Way.Length; curve += 3)
        {
            for (var step = 1; step <= 24; step++)
            {
                var (t, s) = (step / 24f, 1 - step / 24f);
                points.Add(s * s * s * Way[curve] + 3 * s * s * t * Way[curve + 1] + 3 * s * t * t * Way[curve + 2] + t * t * t * Way[curve + 3]);
            }
        }
        var length = 0f;
        for (var point = 1; point < points.Count; point++) length += Vector2.Distance(points[point - 1], points[point]);
        var white = compositor.CreateColorBrush(Color.FromArgb(255, 255, 255, 255));
        var before = 0f;
        for (var point = 1; point < points.Count; point++)
        {
            var piece = Vector2.Distance(points[point - 1], points[point]);
            var line = compositor.CreateLineGeometry();
            (line.Start, line.End, line.TrimEnd) = (points[point - 1] * scale, points[point] * scale, 0);
            var stroke = compositor.CreateSpriteShape(line);
            (stroke.StrokeBrush, stroke.StrokeStartCap, stroke.StrokeEndCap) = (white, CompositionStrokeCap.Round, CompositionStrokeCap.Round);
            stroke.StrokeThickness = trimOnly ? 40 * scale : 0;
            var drawn = compositor.CreateExpressionAnimation("Clamp((pen.Way - before) / piece, 0, 1)");
            drawn.SetReferenceParameter("pen", Pen);
            drawn.SetScalarParameter("before", before / length);
            drawn.SetScalarParameter("piece", piece / length);
            line.StartAnimation("TrimEnd", drawn);
            if (!trimOnly)
            {
                var wide = compositor.CreateExpressionAnimation("pen.Way > before ? width : 0");
                wide.SetReferenceParameter("pen", Pen);
                wide.SetScalarParameter("before", before / length);
                wide.SetScalarParameter("width", 40 * scale);
                stroke.StartAnimation("StrokeThickness", wide);
            }
            strokes.Shapes.Add(stroke);
            before += piece;
            Pieces++;
        }
        var (paint, mask) = (compositor.CreateVisualSurface(), compositor.CreateVisualSurface());
        (paint.SourceVisual, paint.SourceSize) = (ElementCompositionPreview.GetElementVisual(unseen), new Vector2(width, height));
        (mask.SourceVisual, mask.SourceSize) = (strokes, new Vector2(width, height));
        var through = compositor.CreateMaskBrush();
        (through.Source, through.Mask) = (compositor.CreateSurfaceBrush(paint), compositor.CreateSurfaceBrush(mask));
        var shown = compositor.CreateSpriteVisual();
        (shown.Size, shown.Brush) = (new Vector2(width, height) / (float)detail, through);
        var seen = new Canvas { Width = width / detail, Height = height / detail };
        ElementCompositionPreview.SetElementChildVisual(seen, shown);
        place.Children.Add(seen);
    }

    /// <summary>A line that can run around a rounded box, its colours from left to right.</summary>
    private void Ring(Canvas place, Vector2 size, float corner, float thickness)
    {
        var compositor = Compositor;
        var box = Line = compositor.CreateRoundedRectangleGeometry();
        (box.Offset, box.Size, box.CornerRadius) = (new Vector2(10), size, new Vector2(corner));
        var colours = compositor.CreateLinearGradientBrush();
        colours.MappingMode = CompositionMappingMode.Absolute;
        (colours.StartPoint, colours.EndPoint) = (new Vector2(10, 0), new Vector2(10 + size.X, 0));
        colours.ColorStops.Add(compositor.CreateColorGradientStop(0, Left));
        colours.ColorStops.Add(compositor.CreateColorGradientStop(1, Right));
        var stroke = compositor.CreateSpriteShape(box);
        (stroke.StrokeBrush, stroke.StrokeThickness) = (colours, thickness);
        (stroke.StrokeStartCap, stroke.StrokeEndCap) = (CompositionStrokeCap.Round, CompositionStrokeCap.Round);
        var visual = compositor.CreateShapeVisual();
        visual.Size = size + new Vector2(20);
        visual.Shapes.Add(stroke);
        ElementCompositionPreview.SetElementChildVisual(place, visual);
    }
}
