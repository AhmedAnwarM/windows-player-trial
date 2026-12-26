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

        // The ribbon itself, and what each part of uncovering it shows on its own.
        Place(Shape(Ribbon, Gradient()), 20, 10);
        foreach (var (kind, place) in Enum.GetValues<Kind>().Zip(Places)) Uncover(place, kind);
        for (var place = 0; place < Places.Length; place++) Place(Places[place], place % 2 == 0 ? 460 : 20, 10 + 105 * ((place + 1) / 2));

        Ring(Runner, new Vector2(120, 90), 30, 10);
        Place(Runner, 460, 560);
        Mark.Fill = new SolidColorBrush(Left);
        Place(Mark, 640, 560);
        Glow.Fill = new RadialGradientBrush
        {
            GradientStops = { new GradientStop { Color = Left, Offset = 0 }, new GradientStop { Color = Color.FromArgb(0, Left.R, Left.G, Left.B), Offset = 1 } },
        };
        Place(Glow, 780, 560);
        Place(Falling, 20, 560);
        Fall();
        Place(Hopping, 240, 600);
        Hop();
    }

    public Canvas Root { get; } = new() { Background = new SolidColorBrush(Page), FlowDirection = FlowDirection.LeftToRight };

    /// <summary>How far the pen went, from 0 to 1.</summary>
    public CompositionPropertySet Pen { get; }

    /// <summary>One for each <see cref="Kind"/>.</summary>
    public Canvas[] Places { get; } = [.. Enum.GetValues<Kind>().Select(_ => new Canvas())];

    public Canvas Runner { get; } = new() { Width = 140, Height = 110 };

    public CompositionRoundedRectangleGeometry? Line { get; private set; }

    public Microsoft.UI.Xaml.Shapes.Rectangle Mark { get; } = new() { Width = 100, Height = 100 };

    public Microsoft.UI.Xaml.Shapes.Ellipse Glow { get; } = new() { Width = 100, Height = 100 };

    public int Pieces { get; private set; }

    /// <summary>Dots that fall through a rounded box and are cut off at its edge.</summary>
    public Canvas Falling { get; } = new() { Width = 120, Height = 90 };

    /// <summary>A part that moves up and down while what is in it leans.</summary>
    public Canvas Hopping { get; } = new() { Width = 60, Height = 60 };

    private void Fall()
    {
        var compositor = Compositor;
        var box = compositor.CreateRoundedRectangleGeometry();
        (box.Size, box.CornerRadius) = (new Vector2(120, 90), new Vector2(30));
        var shapes = compositor.CreateShapeVisual();
        (shapes.Size, shapes.Clip) = (new Vector2(120, 90), compositor.CreateGeometricClip(box));
        for (var column = 0; column < 12; column++)
        {
            var round = compositor.CreateEllipseGeometry();
            round.Radius = new Vector2(6);
            var dot = compositor.CreateSpriteShape(round);
            dot.FillBrush = compositor.CreateColorBrush(Left);
            var falls = compositor.CreateVector2KeyFrameAnimation();
            falls.InsertKeyFrame(0, new Vector2(column * 10 + 5, -10), compositor.CreateLinearEasingFunction());
            falls.InsertKeyFrame(1, new Vector2(column * 10 + 5, 100), compositor.CreateLinearEasingFunction());
            (falls.Duration, falls.IterationBehavior) = (TimeSpan.FromMilliseconds(300), AnimationIterationBehavior.Forever);
            (falls.DelayTime, falls.DelayBehavior) = (TimeSpan.FromMilliseconds(column * 25), AnimationDelayBehavior.SetInitialValueBeforeDelay);
            dot.StartAnimation("Offset", falls);
            shapes.Shapes.Add(dot);
        }
        ElementCompositionPreview.SetElementChildVisual(Falling, shapes);
    }

    private void Hop()
    {
        var part = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 60, Height = 60, Fill = new SolidColorBrush(Right) };
        Hopping.Children.Add(part);
        ElementCompositionPreview.SetIsTranslationEnabled(Hopping, true);
        var up = Compositor.CreateVector3KeyFrameAnimation();
        up.InsertKeyFrame(1, new Vector3(0, -40, 0));
        up.Duration = TimeSpan.FromMilliseconds(200);
        ElementCompositionPreview.GetElementVisual(Hopping).StartAnimation("Translation", up);
        var leaning = ElementCompositionPreview.GetElementVisual(part);
        leaning.CenterPoint = new Vector3(30, 60, 0);
        var lean = Compositor.CreateScalarKeyFrameAnimation();
        lean.InsertKeyFrame(1, MathF.PI / 4);
        lean.Duration = TimeSpan.FromMilliseconds(200);
        leaning.StartAnimation("RotationAngle", lean);
    }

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

    /// <summary>The ways to uncover it, and their parts.</summary>
    public enum Kind
    {
        Strokes, StrokesOnSurface, Paint, Masked, MaskedTwiceAsFine,
    }

    /// <summary>
    /// The ribbon through a mask of short round strokes, each drawn as the pen comes to it. The ribbon itself stands in a part of the page
    /// that isn't seen.
    /// </summary>
    private void Uncover(Canvas place, Kind kind)
    {
        var compositor = Compositor;
        var detail = kind == Kind.MaskedTwiceAsFine ? 2f : 1;
        var size = new Vector2((float)RibbonWidth, (float)RibbonHeight);
        var strokes = Strokes(detail);
        strokes.Size = size * detail;
        if (kind == Kind.Strokes)
        {
            ElementCompositionPreview.SetElementChildVisual(place, strokes);
            return;
        }
        var ribbon = Shape(Ribbon, Gradient());
        ribbon.RenderTransform = new ScaleTransform { ScaleX = detail, ScaleY = detail };
        var unseen = new Canvas { Width = RibbonWidth * detail, Height = RibbonHeight * detail, Children = { ribbon } };
        var around = new Canvas { Children = { unseen } };
        // Clipped away or see-through, its copy is empty too: it stands beside the window instead.
        Canvas.SetLeft(around, -5000);
        if (kind != Kind.StrokesOnSurface) place.Children.Add(around);

        var (paint, mask) = (compositor.CreateVisualSurface(), compositor.CreateVisualSurface());
        (paint.SourceVisual, paint.SourceSize) = (ElementCompositionPreview.GetElementVisual(unseen), size * detail);
        (mask.SourceVisual, mask.SourceSize) = (strokes, size * detail);
        var through = compositor.CreateMaskBrush();
        (through.Source, through.Mask) = (compositor.CreateSurfaceBrush(paint), compositor.CreateSurfaceBrush(mask));
        var shown = compositor.CreateSpriteVisual();
        shown.Size = size;
        shown.Brush = kind == Kind.StrokesOnSurface ? compositor.CreateSurfaceBrush(mask)
            : kind == Kind.Paint ? compositor.CreateSurfaceBrush(paint)
            : through;
        var seen = new Canvas { Width = RibbonWidth, Height = RibbonHeight };
        ElementCompositionPreview.SetElementChildVisual(seen, shown);
        place.Children.Add(seen);
    }

    private ShapeVisual Strokes(float scale)
    {
        var compositor = Compositor;
        var strokes = compositor.CreateShapeVisual();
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
            stroke.StrokeThickness = 40 * scale;
            var drawn = compositor.CreateExpressionAnimation("Clamp((pen.Way - before) / piece, 0, 1)");
            drawn.SetReferenceParameter("pen", Pen);
            drawn.SetScalarParameter("before", before / length);
            drawn.SetScalarParameter("piece", piece / length);
            line.StartAnimation("TrimEnd", drawn);
            strokes.Shapes.Add(stroke);
            before += piece;
            Pieces++;
        }
        return strokes;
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
