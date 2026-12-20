using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;

namespace PlainBytes.Ui.ParityCheck;

/// <summary>Walks what a window paints, and lists every box, text and icon with its place and colours.</summary>
internal sealed class ThingReader(Visual root, Func<Visual, int?> itemOf, ISet<string> problems, bool withInk)
{
    // What paints in a way that is read below. Anything else with a Render method of its own can't be measured.
    private static readonly Type[] Readable =
        [typeof(Visual), typeof(Control), typeof(Border), typeof(ContentPresenter), typeof(Panel), typeof(TextBlock), typeof(TextPresenter), typeof(Shape)];

    // How finely the drawn part of an icon is looked up, as in web.ts.
    private const double Step = 0.25;

    private static readonly Edge[] NoEdges = [.. Enumerable.Repeat(new Edge(0, [0, 0, 0, 0]), 4)];

    private int block;

    public List<Thing> Things { get; } = [];

    public void Read(Visual visual)
    {
        var (opacity, clip) = (1d, (Rect?)null);
        foreach (var ancestor in visual.GetVisualAncestors())
        {
            opacity *= ancestor.Opacity;
            clip = ClippedBy(ancestor, clip);
        }
        Walk(visual, opacity, clip);
    }

    /// <summary>The order they are painted in.</summary>
    public static IEnumerable<Visual> InOrder(IEnumerable<Visual> visuals) => visuals.OrderBy(visual => visual.ZIndex);

    private void Walk(Visual visual, double opacity, Rect? clip)
    {
        // The web uses the browser's own scroll bars, which headless Chromium hides.
        if (!visual.IsVisible || visual is ScrollBar) return;
        opacity *= visual.Opacity;
        if (opacity == 0) return;

        if (visual.GetVisualParent() is AdornerLayer && AdornerLayer.GetAdornedElement(visual) is { } adorned && AdornerLayer.GetIsClipEnabled(visual))
        {
            clip = adorned.GetSelfAndVisualAncestors().Aggregate(clip, (rect, ancestor) => ClippedBy(ancestor, rect));
        }

        var matrix = visual.TransformToVisual(root) ?? Matrix.Identity;
        var place = new Place(itemOf(visual), SourceOf(visual), matrix, clip, ClippedBy(visual, clip));
        if (visual.Effect is not null) problems.Add($"{place.Source} has an effect, which can't be measured");
        if (visual.OpacityMask is not null) problems.Add($"{place.Source} has an opacity mask, which can't be measured");

        if (!Read(visual, place, opacity)) return;
        clip = ClippedBy(visual, clip);
        foreach (var child in InOrder(visual.GetVisualChildren())) Walk(child, opacity, clip);
    }

    /// <summary>Adds what the visual itself paints. False when its children are part of that.</summary>
    private bool Read(Visual visual, Place place, double opacity)
    {
        var bounds = new Rect(visual.Bounds.Size);
        if (visual is Control drawing && Parity.GetIsDrawing(drawing))
        {
            AddIcon(place, [bounds], [Colour(TextElement.GetForeground(drawing), opacity, place)], drawing: true);
            return false;
        }

        switch (visual)
        {
            case PathIcon icon:
                AddIcon(place, [bounds], [Colour(icon.Foreground, opacity, place)], ink: InkOf(bounds, place, icon.GetVisualDescendants().OfType<Shape>()));
                return false;
            case Rectangle shape:
                AddBox(place, bounds, shape.Fill, shape.Stroke, new Thickness(shape.StrokeThickness), new CornerRadius(shape.RadiusX), default, opacity);
                return false;
            case Ellipse shape:
                AddBox(place, bounds, shape.Fill, shape.Stroke, new Thickness(shape.StrokeThickness), new CornerRadius(Math.Min(bounds.Width, bounds.Height) / 2), default, opacity);
                return false;
            case Shape shape:
                AddShape(place, shape, opacity);
                return false;
        }

        var method = visual.GetType().GetMethod(nameof(Visual.Render), [typeof(DrawingContext)])!.DeclaringType!;
        if (!Readable.Contains(method))
        {
            problems.Add($"{place.Source} draws itself, so its parts can't be measured. Set Parity.IsDrawing on it in the sample to compare its size and foreground instead");
            return false;
        }

        switch (visual)
        {
            case Border border:
                AddBox(place, bounds, border.Background, border.BorderBrush, border.BorderThickness, border.CornerRadius, border.BoxShadow, opacity);
                break;
            case ContentPresenter presenter:
                AddBox(place, bounds, presenter.Background, presenter.BorderBrush, presenter.BorderThickness, presenter.CornerRadius, presenter.BoxShadow, opacity);
                break;
            case Panel panel:
                AddBox(place, bounds, panel.Background, null, default, default, default, opacity);
                // Nothing but shapes: one drawing made of several paths, like an svg element, and as large as its panel.
                if (panel.Children.Count == 0 || !panel.Children.All(child => child is Shape and not (Rectangle or Ellipse))) break;
                AddIcon(
                    place, [bounds], [.. panel.Children.Cast<Shape>().Where(shape => shape.IsVisible).SelectMany(shape => ColoursOf(shape, opacity * shape.Opacity, place))],
                    ink: InkOf(bounds, place, panel.Children.Cast<Shape>()));
                return false;
            case TextBlock text:
                AddText(place, text.Inlines is { Count: > 0 } ? text.Inlines.Text : text.Text, text.TextLayout, text.Padding, text.VerticalAlignment, text.Bounds, FamiliesOf(text), opacity);
                break;
            case TextPresenter text:
                AddText(place, text.Text, text.TextLayout, default, text.VerticalAlignment, text.Bounds, [text.FontFamily.Name], opacity);
                break;
        }
        return true;
    }

    private void AddBox(Place place, Rect bounds, IBrush? fill, IBrush? edge, Thickness thickness, CornerRadius radius, BoxShadows shadows, double opacity)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || !place.Shows(bounds)) return;
        var paint = Colour(fill, opacity, place);
        var line = thickness == default ? null : Colour(edge, opacity, place);
        if (place.IsRotated)
        {
            // Not a box any more, so it counts as an icon, as large as what it paints.
            Rect[] sides =
            [
                new(0, 0, bounds.Width, thickness.Top), new(bounds.Width - thickness.Right, 0, thickness.Right, bounds.Height),
                new(0, bounds.Height - thickness.Bottom, bounds.Width, thickness.Bottom), new(0, 0, thickness.Left, bounds.Height),
            ];
            Rect[] painted = paint is not null ? [bounds] : line is not null ? [.. sides.Where(side => side is { Width: > 0, Height: > 0 })] : [];
            if (painted.Length > 0) AddIcon(place, painted, [paint, line]);
            return;
        }

        Edge Side(double width) => new(line is null ? 0 : width, line ?? [0, 0, 0, 0]);
        var rect = place.At(bounds);
        var box = new Box(
            place.Item, place.Source, place.Cuts(bounds), place.Seen, rect.X, rect.Y, rect.Width, rect.Height, paint,
            line is null ? NoEdges : [Side(thickness.Top), Side(thickness.Right), Side(thickness.Bottom), Side(thickness.Left)],
            [radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft],
            [.. Enumerable.Range(0, shadows.Count).Select(i => shadows[i]).Select(shadow => new Shadow(
                shadow.IsInset, shadow.OffsetX, shadow.OffsetY, shadow.Blur, shadow.Spread, Channels(shadow.Color, opacity)))]);
        if (paint is not null || line is not null || box.Shadows.Length > 0) Things.Add(box);
        foreach (var shadow in box.Shadows) CheckShadow(place, rect, shadow);
    }

    /// <summary>A shadow that a clip cuts off has the right values, but can't be seen. The edge of the window may cut it.</summary>
    private void CheckShadow(Place place, Rect box, Shadow shadow)
    {
        if (shadow.Inset || shadow.Colour[3] == 0 || place.OwnClip is not { } clip) return;
        var all = box.Translate(new Vector(shadow.X, shadow.Y)).Inflate(shadow.Blur + shadow.Spread).Intersect(new Rect(root.Bounds.Size));
        if (clip.X > all.X + 1 || clip.Y > all.Y + 1 || clip.Right < all.Right - 1 || clip.Bottom < all.Bottom - 1) problems.Add($"the shadow of {place.Source} is cut off");
    }

    private void AddIcon(Place place, IReadOnlyList<Rect> parts, double[]?[] colours, bool drawing = false, Frame? ink = null)
    {
        if (!parts.Any(place.Shows)) return;
        if (ink is { W: 0, H: 0 }) problems.Add($"{place.Source} draws nothing. A PathIcon only fills its data, so a stroke has to be an outline or a Path control");
        var rect = parts.Select(place.At).Aggregate((all, part) => all.Union(part));
        double[][] painted = [.. colours.OfType<double[]>().DistinctBy(colour => string.Join(' ', colour))];
        Things.Add(new Icon(place.Item, place.Source, parts.Any(place.Cuts), place.Seen, rect.X, rect.Y, rect.Width, rect.Height, painted, drawing, ink));
    }

    /// <summary>A path on its own is as large as what it paints, its stroke included.</summary>
    private void AddShape(Place place, Shape shape, double opacity)
    {
        if (shape.RenderedGeometry?.GetRenderBounds(PenOf(shape)) is { Width: > 0, Height: > 0 } bounds) AddIcon(place, [bounds], ColoursOf(shape, opacity, place), ink: InkOf(bounds, place, [shape]));
    }

    /// <summary>The part of an icon that its shapes draw, in quarter pixels, without a size when they draw nothing. Data with an empty frame, such as M0 0M24 24, is larger than that.</summary>
    private Frame? InkOf(Rect bounds, Place place, IEnumerable<Shape> shapes)
    {
        if (!withInk) return null;
        var box = place.At(bounds);
        var drawn = shapes.Where(shape => shape.IsVisible && shape.RenderedGeometry is not null).Select(shape => (
            Geometry: shape.RenderedGeometry!, shape.Fill, Pen: PenOf(shape),
            ToShape: (shape.TransformToVisual(root) ?? Matrix.Identity).TryInvert(out var inverse) ? inverse : Matrix.Identity)).ToList();
        bool IsDrawn(int x, int y) => drawn.Any(shape =>
        {
            var point = new Point(box.X + x * Step, box.Y + y * Step).Transform(shape.ToShape);
            return (IsPaint(shape.Fill) && shape.Geometry.FillContains(point)) || (shape.Pen.Thickness > 0 && shape.Geometry.StrokeContains(shape.Pen, point));
        });

        var columns = Enumerable.Range(0, (int)Math.Round(box.Width / Step) + 1).ToList();
        var rows = Enumerable.Range(0, (int)Math.Round(box.Height / Step) + 1).ToList();
        bool HasRow(int y) => columns.Any(x => IsDrawn(x, y));
        bool HasColumn(int x) => rows.Any(y => IsDrawn(x, y));
        if (!rows.Any(HasRow)) return new Frame(box.X, box.Y, 0, 0);
        var (top, bottom) = (rows.First(HasRow), rows.Last(HasRow));
        var (left, right) = (columns.First(HasColumn), columns.Last(HasColumn));
        return new Frame(box.X + left * Step, box.Y + top * Step, (right - left) * Step, (bottom - top) * Step);
    }

    private static bool IsPaint(IBrush? brush) => brush is { Opacity: > 0 } and not ISolidColorBrush { Color.A: 0 };

    private static Pen PenOf(Shape shape) =>
        new(shape.Stroke, !IsPaint(shape.Stroke) ? 0 : shape.StrokeThickness, null, shape.StrokeLineCap, shape.StrokeJoin, shape.StrokeMiterLimit);

    private double[]?[] ColoursOf(Shape shape, double opacity, Place place) =>
        [Colour(shape.Fill, opacity, place), shape.StrokeThickness > 0 ? Colour(shape.Stroke, opacity, place) : null];

    /// <summary>One piece for each style on each line, without the spaces at its ends.</summary>
    private void AddText(Place place, string? source, TextLayout layout, Thickness padding, VerticalAlignment alignment, Rect bounds, IReadOnlyList<string> families, double opacity)
    {
        block++;
        // Where TextBlock and TextPresenter draw a text that is higher than they are.
        var top = padding.Top;
        var free = bounds.Height - padding.Top - padding.Bottom - layout.Height;
        if (free < 0) top += alignment switch { VerticalAlignment.Center => free / 2, VerticalAlignment.Bottom => free, _ => 0 };

        foreach (var line in layout.TextLines)
        {
            if (line.HasCollapsed && source is not null)
            {
                AddCut(line);
                top += line.Height;
                continue;
            }
            foreach (var piece in line.GetTextBounds(line.FirstTextSourceIndex, line.Length).SelectMany(part => part.TextRunBounds))
            {
                if (piece.TextRun.Properties is not { } style) continue;
                var raw = piece.TextRun.Text.ToString();
                var words = raw.Trim();
                if (words.Length == 0) continue;

                var start = piece.TextSourceCharacterIndex + raw.Length - raw.TrimStart().Length;
                var rects = line.GetTextBounds(start, words.Length).Select(part => part.Rectangle).ToList();
                var area = new Rect(rects.Min(rect => rect.Left), 0, rects.Max(rect => rect.Right) - rects.Min(rect => rect.Left), line.Height).Translate(new Vector(padding.Left, top));
                if (!place.Shows(area)) continue;

                var (whole, shown) = (place.At(area), place.Clipped(area));
                Things.Add(new Text(
                    place.Item, place.Source, whole.Width - shown.Width > 0.5, place.Seen, shown.X, whole.Y, shown.Width, whole.Height, words,
                    place.At(new Rect(0, top + line.Baseline, 0, 0)).Y, Colour(style.ForegroundBrush, opacity, place) ?? [0, 0, 0, 0], style.FontRenderingEmSize,
                    (int)style.Typeface.Weight, FamilyOf(style.Typeface.FontFamily.Name, families), style.Typeface.Style != FontStyle.Normal,
                    style.TextDecorations is { Count: > 0 }, block));
            }
            top += line.Height;
        }

        // A line that ends in an ellipsis is the whole text, cut off at the side, as the browser measures it.
        void AddCut(TextLine line)
        {
            var words = source.Substring(line.FirstTextSourceIndex, Math.Min(line.Length, source.Length - line.FirstTextSourceIndex)).Trim();
            var style = line.TextRuns.Select(run => run.Properties).OfType<TextRunProperties>().First();
            var area = new Rect(padding.Left, top, bounds.Width - padding.Left - padding.Right, line.Height);
            if (words.Length == 0 || !place.Shows(area)) return;
            var (whole, shown) = (place.At(area), place.Clipped(area));
            Things.Add(new Text(
                place.Item, place.Source, true, place.Seen, shown.X, whole.Y, shown.Width, whole.Height, words,
                place.At(new Rect(0, top + line.Baseline, 0, 0)).Y, Colour(style.ForegroundBrush, opacity, place) ?? [0, 0, 0, 0], style.FontRenderingEmSize,
                (int)style.Typeface.Weight, FamilyOf(style.Typeface.FontFamily.Name, families), style.Typeface.Style != FontStyle.Normal,
                style.TextDecorations is { Count: > 0 }, block));
        }
    }

    /// <summary>The families a text asks for. A character that the font lacks is drawn in another one.</summary>
    private static List<string> FamiliesOf(TextBlock text)
    {
        List<string> names = [text.FontFamily.Name];
        void Add(InlineCollection? inlines)
        {
            foreach (var inline in inlines ?? [])
            {
                names.Add(inline.FontFamily.Name);
                if (inline is Span span) Add(span.Inlines);
            }
        }
        Add(text.Inlines);
        return names;
    }

    private static string FamilyOf(string used, IReadOnlyList<string> asked) => asked.Contains(used) ? used : asked[0];

    /// <summary>The brush's colour as channels, or null when it paints nothing.</summary>
    private double[]? Colour(IBrush? brush, double opacity, Place place)
    {
        switch (brush)
        {
            case null: return null;
            case ISolidColorBrush solid:
                var channels = Channels(solid.Color, solid.Opacity * opacity);
                return channels[3] > 0 ? channels : null;
            default:
                problems.Add($"{place.Source} is painted with a {brush.GetType().Name}, which can't be measured. Set Parity.IsDrawing on it in the sample to compare its size and foreground instead");
                return null;
        }
    }

    private static double[] Channels(Color colour, double opacity) => [colour.R, colour.G, colour.B, colour.A / 255d * opacity];

    private static string SourceOf(Visual visual)
    {
        var name = visual is StyledElement { Name: { } own } ? $"#{own}" : "";
        var owner = visual is StyledElement { TemplatedParent: { } parent } ? $" in {parent.GetType().Name}" : "";
        return $"{visual.GetType().Name}{name}{owner}";
    }

    private Rect? ClippedBy(Visual visual, Rect? clip)
    {
        if (!visual.ClipToBounds) return clip;
        var own = new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(root) ?? Matrix.Identity);
        return clip?.Intersect(own) ?? own;
    }

    /// <param name="Clip">What the visual's parents leave of it.</param>
    /// <param name="OwnClip">What is left when it also clips itself, which cuts its shadow.</param>
    private sealed record Place(int? Item, string Source, Matrix Matrix, Rect? Clip, Rect? OwnClip)
    {
        public Frame? Seen => Clip is { } clip ? new Frame(clip.X, clip.Y, clip.Width, clip.Height) : null;

        public bool IsRotated => Math.Abs(Matrix.M12) > 1e-6 || Math.Abs(Matrix.M21) > 1e-6;

        public Rect At(Rect bounds) => bounds.TransformToAABB(Matrix);

        public Rect Clipped(Rect bounds) => Clip is { } clip ? At(bounds).Intersect(clip) : At(bounds);

        public bool Shows(Rect bounds) => Clipped(bounds) is { Width: > 0, Height: > 0 };

        public bool Cuts(Rect bounds)
        {
            var (whole, shown) = (At(bounds), Clipped(bounds));
            return whole.Width - shown.Width > 0.5 || whole.Height - shown.Height > 0.5;
        }
    }
}
