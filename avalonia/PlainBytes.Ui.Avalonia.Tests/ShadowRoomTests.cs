using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.Floating;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class ShadowRoomTests
{
    private static readonly Thickness s_reach = new(20, 12, 20, 28);

    public static TheoryData<PlacementMode, bool> Placements
    {
        get
        {
            var data = new TheoryData<PlacementMode, bool>();
            foreach (var mode in Enum.GetValues<PlacementMode>())
            {
                if (mode is PlacementMode.Pointer or PlacementMode.Center or PlacementMode.AnchorAndGravity or PlacementMode.Custom) continue;
                data.Add(mode, false);
                data.Add(mode, true);
            }
            return data;
        }
    }

    [Fact]
    public void The_reach_is_the_blur_and_spread_moved_by_the_offset()
    {
        Assert.Equal(s_reach, ShadowRoom.Reach(BoxShadows.Parse("0 8 24 -4 #40000000")));
        Assert.Equal(new Thickness(0, 0, 8, 8), ShadowRoom.Reach(BoxShadows.Parse("6 6 2 0 #40000000, inset 0 0 50 0 #40000000, 0 0 90 0 #00000000")));
        Assert.Equal(default, ShadowRoom.Reach(default));
    }

    [Theory]
    [InlineData(10, 58, "Below", 8)]
    [InlineData(10, 0, "Above", 8)]
    [InlineData(108, 30, "Right", 8)]
    [InlineData(-58, 30, "Left", 8)]
    // Rounded one pixel into the target.
    [InlineData(10, 49, "Below", 0)]
    public void The_side_and_the_gap_come_from_both_places(double x, double y, string side, double gap)
    {
        var found = ShadowRoom.Between(new Rect(x, y, 50, 22), new Rect(0, 30, 100, 20));
        Assert.Equal((side, gap), (found.Side.ToString(), found.Gap));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Placements))]
    public void The_room_never_moves_the_panel_or_covers_the_target(PlacementMode placement, bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        foreach (var gap in new[] { 0d, 8d })
        {
            using var scene = new Scene(placement, gap);
            scene.Open();
            var (panel, target, name) = (scene.PanelPlace, scene.TargetPlace, placement.ToString());

            if (name.StartsWith("Bottom", StringComparison.Ordinal)) Assert.Equal(target.Bottom + gap, panel.Top);
            if (name.StartsWith("Top", StringComparison.Ordinal)) Assert.Equal(target.Top - gap, panel.Bottom);
            if (name.StartsWith("Left", StringComparison.Ordinal)) Assert.Equal(target.Left - gap, panel.Right);
            if (name.StartsWith("Right", StringComparison.Ordinal)) Assert.Equal(target.Right + gap, panel.Left);
            if (name.EndsWith("AlignedLeft", StringComparison.Ordinal)) Assert.Equal(target.Left, panel.Left);
            if (name.EndsWith("AlignedRight", StringComparison.Ordinal)) Assert.Equal(target.Right, panel.Right);
            if (name.EndsWith("AlignedTop", StringComparison.Ordinal)) Assert.Equal(target.Top, panel.Top);
            if (name.EndsWith("AlignedBottom", StringComparison.Ordinal)) Assert.Equal(target.Bottom, panel.Bottom);

            var side = ShadowRoom.Between(panel, target).Side;
            var expected = !ownWindow ? s_reach : side switch
            {
                ShadowRoom.Side.Below => new Thickness(20, gap, 20, 28),
                ShadowRoom.Side.Above => new Thickness(20, 12, 20, gap),
                ShadowRoom.Side.Left => new Thickness(20, 12, gap, 28),
                _ => new Thickness(gap, 12, 20, 28),
            };
            Assert.Equal(expected, scene.Panel.Margin);
        }
    }

    [AvaloniaFact]
    public void A_panel_that_opens_on_the_other_side_keeps_the_gap()
    {
        using var scene = new Scene(PlacementMode.Bottom, 8, top: 560);
        scene.Open();
        Assert.Equal(scene.TargetPlace.Top - 8, scene.PanelPlace.Bottom);
    }

    [AvaloniaTheory]
    [InlineData(PlacementMode.Bottom, "bottom", 0, 1)]
    [InlineData(PlacementMode.Bottom, "bottom", 0, 1.5)]
    [InlineData(PlacementMode.Bottom, "corner", 0, 1)]
    [InlineData(PlacementMode.Top, "top", 0, 1)]
    [InlineData(PlacementMode.Bottom, "middle", -6, 1)]
    public void A_tip_in_its_own_window_settles_at_the_edge_of_the_screen(PlacementMode placement, string edge, double offset, double scale)
    {
        using var popups = new PopupWindows(true);
        var button = new Button { Content = "Run" };
        var tip = new ToolTip { Content = "Run this again" };
        ToolTip.SetTip(button, tip);
        ToolTip.SetPlacement(button, placement);
        ToolTip.SetVerticalOffset(button, offset);
        var window = ShowOnWholeScreen(button, edge, scale);
        try
        {
            var places = new List<Rect>();
            for (var i = 0; i < 2; i++)
            {
                ToolTip.SetIsOpen(button, true);
                Settle(window);
                places.Add(PlaceOf(tip, window));
                ToolTip.SetIsOpen(button, false);
                Settle(window);
            }
            Assert.Equal(places[1], places[0]);
            var (side, gap) = ShadowRoom.Between(places[0], PlaceOf(button, window));
            Assert.Equal(edge is "bottom" or "corner" ? ShadowRoom.Side.Above : ShadowRoom.Side.Below, side);
            // The place of a window is a whole pixel.
            Assert.InRange(gap, 8 + offset - 1, 8 + offset + 1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("right")]
    [InlineData("bottom")]
    public void A_menu_that_opens_on_the_other_side_is_in_its_place_the_first_time(string edge)
    {
        using var popups = new PopupWindows(true);
        var row = new MenuItem { Header = "Start time" };
        var sort = new MenuItem { Header = "Sort by", Items = { row } };
        var button = new Button { Content = "Run", Flyout = new MenuFlyout { Items = { sort } } };
        var window = ShowOnWholeScreen(button, edge, 1);
        var places = new List<(Rect, Rect)>();
        for (var i = 0; i < 2; i++)
        {
            button.Flyout.ShowAt(button);
            Settle(window);
            sort.Open();
            Settle(window);
            places.Add((PlaceOf(sort, window), PlaceOf(row, window)));
            button.Flyout.Hide();
            Settle(window);
        }
        Assert.Equal(places[1], places[0]);
        var (first, nested) = places[0];
        if (edge == "bottom") Assert.True(first.Bottom <= PlaceOf(button, window).Top);
        else Assert.True(nested.Center.X < first.Left);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Right_to_left_keeps_the_panel_in_its_place(bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        using var scene = new Scene(PlacementMode.Bottom, 8);
        scene.Window.FlowDirection = FlowDirection.RightToLeft;
        scene.Open();
        Assert.Equal(scene.TargetPlace.Bottom + 8, scene.PanelPlace.Top);
        Assert.Equal(scene.TargetPlace.Center.X, scene.PanelPlace.Center.X);
    }

    [AvaloniaFact]
    public void A_window_without_transparency_has_no_room()
    {
        using var popups = new PopupWindows(true);
        using var scene = new Scene(PlacementMode.Bottom, 8);
        scene.Open();
        Assert.NotEqual(default, scene.Panel.Margin);
        var root = Assert.IsType<PopupRoot>(TopLevel.GetTopLevel(scene.Panel));
        // What a platform without it reports. The headless one always has it.
        typeof(TopLevel).GetProperty(nameof(TopLevel.ActualTransparencyLevel))!.SetValue(root, WindowTransparencyLevel.None);
        scene.Panel.Width++;
        root.UpdateLayout();
        Settle(scene.Window);
        Assert.Equal(default, scene.Panel.Margin);
    }

    [AvaloniaFact]
    public void A_press_in_the_room_closes_the_popup_and_one_on_the_panel_does_not()
    {
        using var popups = new PopupWindows(true);
        using var scene = new Scene(PlacementMode.Bottom, 8);
        scene.Open();
        var root = Assert.IsType<PopupRoot>(TopLevel.GetTopLevel(scene.Panel));
        root.MouseDown(new Point(scene.Panel.Margin.Left + 5, scene.Panel.Margin.Top + 5), MouseButton.Left);
        Assert.True(scene.Popup.IsOpen);
        root.MouseDown(new Point(3, 3), MouseButton.Left);
        Assert.False(scene.Popup.IsOpen);
    }

    [AvaloniaFact]
    public void The_apps_own_margin_wins_and_a_panel_in_the_page_has_none()
    {
        using var scene = new Scene(PlacementMode.Bottom, 8);
        scene.Panel.Margin = new Thickness(3);
        scene.Open();
        Assert.Equal(new Thickness(3), scene.Panel.Margin);

        var inPage = Scene.NewPanel(8);
        var window = Show(inPage, "Light");
        Assert.Equal(default, inPage.Margin);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_popup_can_open_again_after_it_was_taken_out(bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        using var scene = new Scene(PlacementMode.Top, 8);
        scene.Open();
        var first = (scene.PanelPlace, scene.Panel.Margin);
        scene.Canvas.Children.Remove(scene.Popup);
        Settle(scene.Window);
        scene.Popup.IsOpen = false;
        scene.Canvas.Children.Add(scene.Popup);
        scene.Open();
        Assert.Equal(first, (scene.PanelPlace, scene.Panel.Margin));

        // Without the panel, the popup has its own placement back.
        scene.Popup.IsOpen = false;
        scene.Popup.Child = null;
        Assert.Equal(PlacementMode.Top, scene.Popup.Placement);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_closed_popup_and_its_window_can_be_collected(bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        Assert.Empty(StillAlive(OpenAndClose()));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] OpenAndClose()
        {
            using var scene = new Scene(PlacementMode.Bottom, 8);
            scene.Open();
            return [new(scene.Window), new(scene.Popup), new(scene.Panel)];
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_list_of_a_select_has_the_shadow_and_stays_in_line(bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        var select = new ComboBox { Width = 200, ItemsSource = new[] { "One", "Two" }, Margin = new Thickness(40), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        var window = Show(select, "Light", 400, 400);
        select.IsDropDownOpen = true;
        Settle(window);
        var popup = select.GetVisualDescendants().OfType<Popup>().Single();
        var room = Assert.IsType<Panel>(popup.Child);
        var list = Assert.IsType<Border>(room.Children.Single());
        Assert.Equal(Resource<BoxShadows>("ShadowOverlay"), list.BoxShadow);
        Assert.False(list.ClipToBounds);
        Assert.Equal(new Thickness(20, ownWindow ? 0 : 12, 20, 28), room.Margin);
        var (place, at) = (PlaceOf(list, window), PlaceOf(select, window));
        Assert.Equal((at.Left, at.Bottom + 4, at.Width), (place.Left, place.Top, place.Width));
        window.Close();
    }

    /// <summary>A control at an edge of a window that is as large as the screen, so a popup has no place beyond it.</summary>
    private static Window ShowOnWholeScreen(Control control, string edge, double scale)
    {
        var window = Show(new Canvas { Children = { control } }, "Light", 800, 600);
        window.SetRenderScaling(scale);
        var screen = window.Screens.Primary!.WorkingArea;
        (window.Width, window.Height) = (screen.Width / window.DesktopScaling, screen.Height / window.DesktopScaling);
        window.Position = screen.Position;
        Settle(window);
        Canvas.SetLeft(control, edge is "right" or "corner" ? window.Width - control.Bounds.Width - 4 : 300);
        Canvas.SetTop(control, edge switch { "top" => 2, "bottom" or "corner" => window.Height - 36, _ => 300 });
        Settle(window);
        return window;
    }

    private sealed class Scene : IDisposable
    {
        public Scene(PlacementMode placement, double gap, double top = 200)
        {
            Panel = NewPanel(gap);
            Target = new Border { Width = 100, Height = 40, [Canvas.LeftProperty] = 300, [Canvas.TopProperty] = top };
            Popup = new Popup { Child = Panel, PlacementTarget = Target, Placement = placement };
            Canvas = new Canvas { Children = { Target, Popup } };
            Window = Show(Canvas, "Light", 800, 600);
        }

        public Border Panel { get; }
        public Border Target { get; }
        public Popup Popup { get; }
        public Canvas Canvas { get; }
        public Window Window { get; }

        public Rect PanelPlace => PlaceOf(Panel, Window);
        public Rect TargetPlace => PlaceOf(Target, Window);

        public static Border NewPanel(double gap)
        {
            var panel = new Border { Width = 60, Height = 30, Background = Brushes.Gray };
            ShadowRoom.SetFor(panel, BoxShadows.Parse("0 8 24 -4 #40000000"));
            ShadowRoom.SetGap(panel, gap);
            panel.Bind(Layoutable.MarginProperty, panel.GetObservable(ShadowRoom.RoomProperty), BindingPriority.Style);
            return panel;
        }

        public void Open()
        {
            Popup.IsOpen = true;
            Settle(Window);
        }

        public void Dispose()
        {
            Popup.IsOpen = false;
            Window.Close();
        }
    }
}

/// <summary>What the tests of tooltips, menus and dialogs share.</summary>
internal static class Floating
{
    public static void Settle(Window window)
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Where a control is in the window, also one in a popup with a window of its own.</summary>
    public static Rect PlaceOf(Control control, Window window)
    {
        var a = window.PointToClient(control.PointToScreen(default));
        var b = window.PointToClient(control.PointToScreen(new Point(control.Bounds.Width, control.Bounds.Height)));
        return new Rect(new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Point(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)));
    }

    public static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        // The key may have closed it.
        if (window.IsVisible) window.KeyReleaseQwerty(key, modifiers);
        Settle(window);
    }

    /// <summary>The types of what a garbage collection leaves.</summary>
    public static IReadOnlyList<string> StillAlive(WeakReference[] all)
    {
        for (var i = 0; i < 10 && all.Any(one => one.IsAlive); i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        return [.. all.Where(one => one.IsAlive).Select(one => one.Target?.GetType().Name ?? "")];
    }

    /// <summary>
    /// Gives popups a window of their own, as on a desktop. The headless platform opens them inside their window, and
    /// keeps that choice where only reflection gets at it.
    /// </summary>
    public sealed class PopupWindows : IDisposable
    {
        private readonly AvaloniaHeadlessPlatformOptions options;
        private readonly bool before;

        public PopupWindows(bool own)
        {
            var window = new Window();
            var platform = window.PlatformImpl!;
            options = (AvaloniaHeadlessPlatformOptions)platform.GetType().GetField("_options", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(platform)!;
            window.Close();
            before = options.OverlayPopups;
            options.OverlayPopups = !own;
        }

        public void Dispose() => options.OverlayPopups = before;
    }
}
