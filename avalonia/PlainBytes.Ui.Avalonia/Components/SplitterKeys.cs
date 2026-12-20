using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace PlainBytes.Ui;

/// <summary>
/// What a <see cref="GridSplitter"/> lacks of the web's divider: Shift with an arrow key moves it four steps, Home and
/// End move it to its limits, and Enter and a double click put it back where it started. The theme turns it on.
/// </summary>
internal sealed class SplitterKeys : AvaloniaObject
{
    /// <summary>Farther than any grid is wide, so the splitter stops at its limit.</summary>
    private const double ToTheLimit = 1e6;

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<SplitterKeys, GridSplitter, bool>("IsEnabled");

    /// <summary>The sizes that the grid had when the splitter was first in it.</summary>
    private static readonly AttachedProperty<Sizes?> StartProperty =
        AvaloniaProperty.RegisterAttached<SplitterKeys, GridSplitter, Sizes?>("Start");

    static SplitterKeys() => IsEnabledProperty.Changed.AddClassHandler<GridSplitter>((splitter, change) =>
    {
        splitter.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        splitter.DoubleTapped -= OnDoubleTapped;
        splitter.AttachedToVisualTree -= OnAttached;
        if (change.NewValue is not true) return;
        // On the way down, because the splitter itself takes an arrow key with Shift for one without.
        splitter.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        splitter.DoubleTapped += OnDoubleTapped;
        splitter.AttachedToVisualTree += OnAttached;
        Remember(splitter);
    });

    public static bool GetIsEnabled(GridSplitter splitter) => splitter.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(GridSplitter splitter, bool value) => splitter.SetValue(IsEnabledProperty, value);

    private static void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Remember((GridSplitter)sender!);

    private static void OnDoubleTapped(object? sender, TappedEventArgs e) => Reset((GridSplitter)sender!);

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var splitter = (GridSplitter)sender!;
        // Enter on a gamepad or a remote control is the splitter's own.
        if (e.KeyDeviceType != KeyDeviceType.Keyboard) return;
        var far = 4 * splitter.KeyboardIncrement;
        switch (e.Key, e.KeyModifiers)
        {
            case (Key.Left, KeyModifiers.Shift): Move(splitter, new Vector(-far, 0)); break;
            case (Key.Right, KeyModifiers.Shift): Move(splitter, new Vector(far, 0)); break;
            case (Key.Up, KeyModifiers.Shift): Move(splitter, new Vector(0, -far)); break;
            case (Key.Down, KeyModifiers.Shift): Move(splitter, new Vector(0, far)); break;
            case (Key.Home, KeyModifiers.None): Move(splitter, new Vector(-ToTheLimit, -ToTheLimit)); break;
            case (Key.End, KeyModifiers.None): Move(splitter, new Vector(ToTheLimit, ToTheLimit)); break;
            case (Key.Enter, KeyModifiers.None): Reset(splitter); break;
            default: return;
        }
        e.Handled = true;
    }

    /// <summary>Moves the splitter as a drag does, which keeps to the limits and uses the part that is along its direction.</summary>
    private static void Move(GridSplitter splitter, Vector by)
    {
        splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });
        splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = by });
        splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Vector = by });
    }

    private static void Remember(GridSplitter splitter)
    {
        if (splitter.GetValue(StartProperty) is null && splitter.Parent is Grid grid) splitter.SetValue(StartProperty, new Sizes(grid));
    }

    /// <summary>Puts back what the splitter changes: the one side with a size of its own, or every share of the space when both sides are shares.</summary>
    private static void Reset(GridSplitter splitter)
    {
        if (splitter.GetValue(StartProperty) is not { } start || splitter.Parent is not Grid grid) return;
        var inRows = splitter.ResizeDirection switch
        {
            GridResizeDirection.Rows => true,
            GridResizeDirection.Columns => false,
            // As the splitter works it out.
            _ => splitter.HorizontalAlignment == HorizontalAlignment.Stretch
                && (splitter.VerticalAlignment != VerticalAlignment.Stretch || splitter.Bounds.Width > splitter.Bounds.Height),
        };
        IReadOnlyList<DefinitionBase> definitions = inRows ? grid.RowDefinitions : grid.ColumnDefinitions;
        var at = inRows ? Grid.GetRow(splitter) : Grid.GetColumn(splitter);
        var (isFirst, isLast) = inRows
            ? (splitter.VerticalAlignment == VerticalAlignment.Top, splitter.VerticalAlignment == VerticalAlignment.Bottom)
            : (splitter.HorizontalAlignment == HorizontalAlignment.Left, splitter.HorizontalAlignment == HorizontalAlignment.Right);
        var (before, after) = splitter.ResizeBehavior switch
        {
            GridResizeBehavior.PreviousAndCurrent => (at - 1, at),
            GridResizeBehavior.CurrentAndNext => (at, at + 1),
            GridResizeBehavior.BasedOnAlignment when isFirst => (at - 1, at),
            GridResizeBehavior.BasedOnAlignment when isLast => (at, at + 1),
            _ => (at - 1, at + 1),
        };
        if (before < 0 || after >= definitions.Count) return;
        var moved = new[] { definitions[before], definitions[after] }.FirstOrDefault(definition => !LengthOf(definition).IsStar);
        foreach (var definition in moved is null ? definitions.Where(definition => LengthOf(definition).IsStar) : [moved]) start.PutBack(definition);
    }

    private static GridLength LengthOf(DefinitionBase definition) => definition is ColumnDefinition column ? column.Width : ((RowDefinition)definition).Height;

    private sealed class Sizes(Grid grid)
    {
        private readonly Dictionary<DefinitionBase, GridLength> lengths =
            grid.ColumnDefinitions.Concat<DefinitionBase>(grid.RowDefinitions).ToDictionary(definition => definition, LengthOf);

        public void PutBack(DefinitionBase definition)
        {
            if (lengths.TryGetValue(definition, out var length)) definition.SetValue(definition is ColumnDefinition ? ColumnDefinition.WidthProperty : RowDefinition.HeightProperty, length);
        }
    }
}

/// <summary>
/// Cuts the content of a <see cref="Border"/> along the inside of its line. A Border cuts along the outside only, so
/// content with a fill of its own would cover the line at the rounded corners. The theme turns it on.
/// </summary>
internal sealed class InnerClip : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<InnerClip, Border, bool>("IsEnabled");

    static InnerClip()
    {
        IsEnabledProperty.Changed.AddClassHandler<Border>((border, change) =>
        {
            border.LayoutUpdated -= OnLayoutUpdated;
            if (change.NewValue is true) border.LayoutUpdated += OnLayoutUpdated;
            else if (border.Child is { } child) child.ClearValue(Visual.ClipProperty);
        });
    }

    public static bool GetIsEnabled(Border border) => border.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Border border, bool value) => border.SetValue(IsEnabledProperty, value);

    private static void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (sender is not Border { Child: { } child } border) return;
        var radius = Math.Max(0, border.CornerRadius.TopLeft - border.BorderThickness.Left);
        var inside = new Rect(border.Bounds.Size).Deflate(border.BorderThickness).Translate(-child.Bounds.Position);
        if (child.Clip is RectangleGeometry clip && clip.Rect == inside && clip.RadiusX == radius) return;
        child.Clip = new RectangleGeometry(inside, radius, radius);
    }
}
