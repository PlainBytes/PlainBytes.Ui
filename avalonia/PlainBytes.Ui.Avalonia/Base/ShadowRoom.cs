using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;

namespace PlainBytes.Ui;

/// <summary>
/// The transparent room that a panel needs around it in a popup, whose window ends at its content and would cut the
/// shadow off. The theme gives the popup's child its shadow in <see cref="ForProperty"/>, and binds its margin to
/// <see cref="RoomProperty"/>, so a margin that the app sets wins. Avalonia leaves the margin out when it places the
/// popup. In a page there is no room, because the shadow isn't cut there.
/// </summary>
internal sealed class ShadowRoom : AvaloniaObject
{
    public static readonly AttachedProperty<BoxShadows> ForProperty =
        AvaloniaProperty.RegisterAttached<ShadowRoom, Control, BoxShadows>("For");

    /// <summary>
    /// The distance to what the popup was opened from. An offset would push a panel that has no place on its side, and
    /// opens on the other one, over the target. So the popup is placed beside a target that is larger by the gap.
    /// </summary>
    public static readonly AttachedProperty<double> GapProperty =
        AvaloniaProperty.RegisterAttached<ShadowRoom, Control, double>("Gap");

    public static readonly AttachedProperty<Thickness> RoomProperty =
        AvaloniaProperty.RegisterAttached<ShadowRoom, Control, Thickness>("Room");

    private static readonly AttachedProperty<ShadowRoom?> OwnProperty =
        AvaloniaProperty.RegisterAttached<ShadowRoom, Control, ShadowRoom?>("Own");

    private readonly Control panel;
    private Popup? popup;
    private PopupRoot? window;

    /// <summary>The placement that the popup was given, while this one takes its place to keep the gap.</summary>
    private PlacementMode? asked;

    static ShadowRoom()
    {
        ForProperty.Changed.AddClassHandler<Control>((panel, _) =>
        {
            if (panel.GetValue(OwnProperty) is { } own) own.Fit();
            else panel.SetValue(OwnProperty, new ShadowRoom(panel));
        });
        GapProperty.Changed.AddClassHandler<Control>((panel, _) => panel.GetValue(OwnProperty)?.Fit());
        InputElement.PointerPressedEvent.AddClassHandler<PopupRoot>(OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private ShadowRoom(Control panel)
    {
        this.panel = panel;
        panel.AttachedToLogicalTree += (_, _) => Follow();
        panel.DetachedFromLogicalTree += (_, _) => Leave();
        panel.AttachedToVisualTree += (_, _) => Follow();
        panel.DetachedFromVisualTree += (_, _) => FollowWindow(null);
        Follow();
    }

    /// <summary>The side of the target that a panel is on.</summary>
    internal enum Side { None, Above, Below, Left, Right }

    public static BoxShadows GetFor(Control panel) => panel.GetValue(ForProperty);

    public static void SetFor(Control panel, BoxShadows value) => panel.SetValue(ForProperty, value);

    public static double GetGap(Control panel) => panel.GetValue(GapProperty);

    public static void SetGap(Control panel, double value) => panel.SetValue(GapProperty, value);

    public static Thickness GetRoom(Control panel) => panel.GetValue(RoomProperty);

    /// <summary>How far the shadows reach past each side.</summary>
    internal static Thickness Reach(BoxShadows shadows)
    {
        var all = default(Thickness);
        for (var i = 0; i < shadows.Count; i++)
        {
            var shadow = shadows[i];
            if (shadow.IsInset || shadow.Color.A == 0) continue;
            var reach = shadow.Blur + shadow.Spread;
            all = new Thickness(
                Math.Max(all.Left, reach - shadow.OffsetX), Math.Max(all.Top, reach - shadow.OffsetY),
                Math.Max(all.Right, reach + shadow.OffsetX), Math.Max(all.Bottom, reach + shadow.OffsetY));
        }
        return all;
    }

    /// <summary>Where a panel is, and how far from its target. Both may be off by what their places were rounded by.</summary>
    internal static (Side Side, double Gap) Between(Rect panel, Rect target)
    {
        var (x, y) = (Math.Max(panel.Left - target.Right, target.Left - panel.Right), Math.Max(panel.Top - target.Bottom, target.Top - panel.Bottom));
        return y >= x
            ? (panel.Center.Y < target.Center.Y ? Side.Above : Side.Below, Math.Max(0, y))
            : (panel.Center.X < target.Center.X ? Side.Left : Side.Right, Math.Max(0, x));
    }

    /// <summary>In a window of its own, the room takes the pointer. So it ends where the target starts.</summary>
    internal static Thickness Limit(Thickness room, Side side, double gap) => side switch
    {
        Side.Above => new Thickness(room.Left, room.Top, room.Right, Math.Min(room.Bottom, gap)),
        Side.Below => new Thickness(room.Left, Math.Min(room.Top, gap), room.Right, room.Bottom),
        Side.Left => new Thickness(room.Left, room.Top, Math.Min(room.Right, gap), room.Bottom),
        Side.Right => new Thickness(Math.Min(room.Left, gap), room.Top, room.Right, room.Bottom),
        _ => room,
    };

    private static Side SideOf(PlacementMode placement) => placement switch
    {
        PlacementMode.Top or PlacementMode.TopEdgeAlignedLeft or PlacementMode.TopEdgeAlignedRight => Side.Above,
        PlacementMode.Bottom or PlacementMode.BottomEdgeAlignedLeft or PlacementMode.BottomEdgeAlignedRight => Side.Below,
        PlacementMode.Left or PlacementMode.LeftEdgeAlignedTop or PlacementMode.LeftEdgeAlignedBottom => Side.Left,
        PlacementMode.Right or PlacementMode.RightEdgeAlignedTop or PlacementMode.RightEdgeAlignedBottom => Side.Right,
        _ => Side.None,
    };

    private void Follow()
    {
        Leave();
        popup = panel.Parent as Popup;
        if (popup is not null)
        {
            popup.PropertyChanged += OnPopupChanged;
            FollowWindow(TopLevel.GetTopLevel(panel) as PopupRoot);
        }
        Fit();
    }

    private void Leave()
    {
        FollowWindow(null);
        if (popup is null) return;
        popup.PropertyChanged -= OnPopupChanged;
        if (asked is { } before && popup.Placement == PlacementMode.Custom) popup.SetCurrentValue(Popup.PlacementProperty, before);
        (popup, asked) = (null, null);
    }

    private void FollowWindow(PopupRoot? next)
    {
        if (window == next) return;
        if (window is not null)
        {
            window.PositionChanged -= OnWindowMoved;
            window.LayoutUpdated -= OnWindowMoved;
        }
        window = next;
        if (window is null) return;
        // Without a background, a press in the room would reach nothing.
        if (window.Background is null) window.SetCurrentValue(TemplatedControl.BackgroundProperty, Brushes.Transparent);
        window.PositionChanged += OnWindowMoved;
        window.LayoutUpdated += OnWindowMoved;
    }

    private void OnPopupChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Popup.PlacementProperty || e.Property == Popup.PlacementTargetProperty) Fit();
    }

    private void OnWindowMoved(object? sender, EventArgs e) => Fit();

    private void Fit()
    {
        KeepGap();
        var room = Find();
        var now = GetRoom(panel);
        // Less than half a pixel is how the window was rounded, and following that would never end.
        if (Math.Abs(room.Left - now.Left) < 0.5 && Math.Abs(room.Top - now.Top) < 0.5 && Math.Abs(room.Right - now.Right) < 0.5 && Math.Abs(room.Bottom - now.Bottom) < 0.5) return;
        panel.SetValue(RoomProperty, room);
        // The window reads the margin only when it is arranged, which a room of the same size would not cause.
        window?.InvalidateArrange();
    }

    private Thickness Find()
    {
        if (popup is null) return default;
        var reach = Reach(GetFor(panel));
        // In the layer of its own window, the room takes no pointer.
        if (popup.ShouldUseOverlayLayer || (window is null && TopLevel.GetTopLevel(panel) is not null)) return reach;
        // Without transparency, the room would be a frame of one colour.
        if (window is { IsVisible: true } && window.ActualTransparencyLevel == WindowTransparencyLevel.None) return default;
        var expected = SideOf(asked ?? popup.Placement);
        if (expected == Side.None) return reach;

        // Only the side is measured. The gap is known, and a measured one lags behind the window, which never settles.
        var side = MeasureSide() ?? expected;
        var room = Limit(reach, side, Math.Max(0, GetGap(panel) + OffsetOn(side)));
        if (panel.FlowDirection == FlowDirection.LeftToRight) return room;
        // Avalonia takes the margin out as if the window weren't mirrored, so different sides would move the panel.
        var both = Math.Min(room.Left, room.Right);
        return new Thickness(both, room.Top, both, room.Bottom);
    }

    private double OffsetOn(Side side) => side switch
    {
        Side.Above => -popup!.VerticalOffset,
        Side.Below => popup!.VerticalOffset,
        Side.Left => -popup!.HorizontalOffset,
        _ => popup!.HorizontalOffset,
    };

    private Side? MeasureSide()
    {
        var target = popup?.PlacementTarget ?? popup?.FindLogicalAncestorOfType<Control>();
        if (window is not { IsVisible: true } || target is null || panel.Bounds.Width <= 0 || TopLevel.GetTopLevel(target) is null) return null;
        return Between(OnScreen(panel), OnScreen(target)).Side;

        Rect OnScreen(Control control)
        {
            var (from, to) = (control.PointToScreen(default), control.PointToScreen(new Point(control.Bounds.Width, control.Bounds.Height)));
            var scale = window.DesktopScaling;
            return new Rect(Math.Min(from.X, to.X) / scale, Math.Min(from.Y, to.Y) / scale, Math.Abs(to.X - from.X) / scale, Math.Abs(to.Y - from.Y) / scale);
        }
    }

    private void KeepGap()
    {
        if (popup is null || GetGap(panel) <= 0 || SideOf(popup.Placement) == Side.None) return;
        asked = popup.Placement;
        popup.SetCurrentValue(Popup.CustomPopupPlacementCallbackProperty, OnPlacing);
        popup.SetCurrentValue(Popup.PlacementProperty, PlacementMode.Custom);
    }

    private void OnPlacing(CustomPopupPlacement place)
    {
        var gap = GetGap(panel);
        place.AnchorRectangle = place.AnchorRectangle.Inflate(SideOf(asked!.Value) is Side.Above or Side.Below ? new Thickness(0, gap) : new Thickness(gap, 0));
        // As Avalonia reads its own placements.
        (place.Anchor, place.Gravity) = asked switch
        {
            PlacementMode.Top => (PopupAnchor.Top, PopupGravity.Top),
            PlacementMode.TopEdgeAlignedLeft => (PopupAnchor.TopLeft, PopupGravity.TopRight),
            PlacementMode.TopEdgeAlignedRight => (PopupAnchor.TopRight, PopupGravity.TopLeft),
            PlacementMode.BottomEdgeAlignedLeft => (PopupAnchor.BottomLeft, PopupGravity.BottomRight),
            PlacementMode.BottomEdgeAlignedRight => (PopupAnchor.BottomRight, PopupGravity.BottomLeft),
            PlacementMode.Left => (PopupAnchor.Left, PopupGravity.Left),
            PlacementMode.LeftEdgeAlignedTop => (PopupAnchor.TopLeft, PopupGravity.BottomLeft),
            PlacementMode.LeftEdgeAlignedBottom => (PopupAnchor.BottomLeft, PopupGravity.TopLeft),
            PlacementMode.Right => (PopupAnchor.Right, PopupGravity.Right),
            PlacementMode.RightEdgeAlignedTop => (PopupAnchor.TopRight, PopupGravity.BottomRight),
            PlacementMode.RightEdgeAlignedBottom => (PopupAnchor.BottomRight, PopupGravity.TopRight),
            _ => (PopupAnchor.Bottom, PopupGravity.Bottom),
        };
    }

    /// <summary>A press in the room closes the popup, like one outside it. A menu closes as a whole.</summary>
    private static void OnPressed(PopupRoot window, PointerPressedEventArgs e)
    {
        if (window.Content is not Control panel || panel.GetValue(OwnProperty) is null || window.Parent is not Popup popup) return;
        if (new Rect(panel.Bounds.Size).Contains(e.GetPosition(panel))) return;
        e.Handled = true;
        var menu = panel as MenuBase ?? (popup.TemplatedParent as MenuItem)?.FindLogicalAncestorOfType<MenuBase>();
        if (menu is not null) menu.Close();
        else popup.Close();
    }
}
