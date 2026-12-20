using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.Floating;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class MenuTests
{
    public static TheoryData<string> Variants => ["Light", "Dark"];

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void Every_menu_and_flyout_has_the_same_panel_with_its_shadow(string variant)
    {
        foreach (var kind in new[] { "MenuFlyout", "ContextMenu", "Submenu", "MenuBar", "Flyout", "TextBox" })
        {
            var row = new MenuItem { Header = "Row" };
            var inner = new MenuItem { Header = "Inner" };
            Control owner = new Button { Content = "Open" };
            if (kind == "TextBox") owner = new TextBox { Text = "Text", Width = 100 };
            if (kind == "MenuBar") owner = new Menu { Items = { new MenuItem { Header = "File", Items = { row } } } };
            var window = Show(Place(owner), variant, 800, 500);
            switch (kind)
            {
                case "MenuFlyout": new MenuFlyout { Items = { row } }.ShowAt(owner); break;
                case "Flyout": new Flyout { Content = "Words" }.ShowAt(owner); break;
                case "TextBox": owner.ContextFlyout!.ShowAt(owner); break;
                case "MenuBar": ((MenuItem)((Menu)owner).Items[0]!).Open(); break;
                case "ContextMenu":
                    owner.ContextMenu = new ContextMenu { Items = { row } };
                    owner.ContextMenu.Open(owner);
                    break;
                case "Submenu":
                    row.Items.Add(inner);
                    new MenuFlyout { Items = { row } }.ShowAt(owner);
                    Settle(window);
                    row.Open();
                    break;
            }
            Settle(window);
            var panel = window.GetVisualDescendants().OfType<Border>().Last(border => border.BoxShadow.Count > 0 && border.IsEffectivelyVisible);
            Assert.Equal(Resource<Color>("SurfaceRaised", variant), ColourOf(panel.Background));
            Assert.Equal(Resource<Color>("Line", variant), ColourOf(panel.BorderBrush));
            Assert.Equal(Resource<CornerRadius>("RadiusL"), panel.CornerRadius);
            Assert.Equal(Resource<BoxShadows>("ShadowOverlay", variant), panel.BoxShadow);
            Assert.Equal(Resource<Thickness>(kind == "Flyout" ? "FlyoutInset" : "MenuInset"), new Thickness(Content(panel).Left - 1));

            // Below the panel, the shadow is there.
            using var frame = window.CaptureRenderedFrame()!;
            var place = PlaceOf(panel, window);
            Assert.NotEqual(Resource<Color>("Surface", variant), Pixel(frame, new Point(place.Center.X, place.Bottom + 10)));
            window.Close();
        }

        static Thickness Content(Border panel)
        {
            var content = panel.GetVisualDescendants().OfType<Control>().First(part => part is ItemsPresenter or ContentPresenter { Name: "PART_ContentPresenter", Content: "Words" });
            return new Thickness(content.TranslatePoint(default, panel)!.Value.X);
        }
    }

    [AvaloniaFact]
    public void The_arrow_keys_skip_a_disabled_row_and_Enter_chooses()
    {
        using var scene = new Scene();
        var chosen = new List<object?>();
        scene.Rename.Click += (sender, _) => chosen.Add(sender);
        scene.Open();
        Assert.Same(scene.Again, scene.Focused);
        Assert.Same(scene.Rename, scene.Down());
        Assert.Same(scene.More, scene.Down());
        Assert.Same(scene.Again, scene.Down());
        Assert.Same(scene.Rename, scene.Down());
        Assert.Equal(Resource<Color>("SurfaceHover"), ColourOf(scene.Rename.Background));
        Press(scene.Window, PhysicalKey.Enter);
        Assert.Same(scene.Rename, Assert.Single(chosen));
        Assert.False(scene.Flyout.IsOpen);
        Assert.Same(scene.Button, scene.Focused);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_submenu_opens_level_with_its_row_and_closes_first(bool isMirrored)
    {
        using var scene = new Scene();
        if (isMirrored) scene.Window.FlowDirection = FlowDirection.RightToLeft;
        // Avalonia's keys, which are the same from right to left.
        var (open, close) = (PhysicalKey.ArrowRight, PhysicalKey.ArrowLeft);
        scene.Open();
        while (scene.Down() != scene.More) { }
        Press(scene.Window, open);
        Assert.True(scene.More.IsSubMenuOpen);
        Assert.Same(scene.Newest, scene.Focused);
        Assert.Equal(Resource<Color>("SurfaceHover"), ColourOf(scene.More.Background));
        var (row, first) = (PlaceOf(scene.More, scene.Window), PlaceOf(scene.Newest, scene.Window));
        Assert.Equal(row.Top, first.Top);
        // The submenu's line and inset. It starts where the row ends.
        Assert.Equal(5, isMirrored ? row.Left - first.Right : first.Left - row.Right);
        Press(scene.Window, close);
        Assert.Equal((false, true), (scene.More.IsSubMenuOpen, scene.Flyout.IsOpen));
        Press(scene.Window, open);
        Press(scene.Window, PhysicalKey.Escape);
        Assert.Equal((false, true), (scene.More.IsSubMenuOpen, scene.Flyout.IsOpen));
        Assert.Same(scene.More, scene.Focused);
        Press(scene.Window, PhysicalKey.Escape);
        Assert.False(scene.Flyout.IsOpen);
        Assert.Same(scene.Button, scene.Focused);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_press_in_the_room_closes_the_whole_menu(bool inSubmenu)
    {
        using var popups = new PopupWindows(true);
        using var scene = new Scene();
        scene.Flyout.ShowAt(scene.Button);
        Settle(scene.Window);
        scene.More.Open();
        Settle(scene.Window);
        Assert.True(scene.More.IsSubMenuOpen);
        var root = Assert.IsType<PopupRoot>(TopLevel.GetTopLevel(inSubmenu ? scene.Newest : scene.Again));
        // Under the panel, where both have room.
        root.MouseDown(new Point(root.Bounds.Width / 2, root.Bounds.Height - 5), MouseButton.Left);
        Assert.Equal((false, false), (scene.More.IsSubMenuOpen, scene.Flyout.IsOpen));
    }

    [AvaloniaFact]
    public void A_choice_shows_its_mark_and_keeps_its_place()
    {
        var tick = new MenuItem { Header = "Show timestamps", ToggleType = MenuItemToggleType.CheckBox };
        var (one, two) = (new MenuItem { Header = "One", ToggleType = MenuItemToggleType.Radio, GroupName = "g", IsChecked = true }, new MenuItem { Header = "Two", ToggleType = MenuItemToggleType.Radio, GroupName = "g" });
        var button = new Button { Content = "Open" };
        var window = Show(Place(button), "Light", 800, 500);
        var flyout = new MenuFlyout { Items = { tick, one, two } };
        flyout.ShowAt(button);
        Settle(window);
        Assert.False(Part<PathIcon>(tick, "Tick").IsVisible);
        Assert.Equal((true, false), (Part<Border>(one, "Square").IsVisible, Part<Border>(two, "Square").IsVisible));
        var before = HeaderLeft(tick);
        Click(window, tick);
        flyout.ShowAt(button);
        Settle(window);
        Assert.True(tick.IsChecked);
        Assert.True(Part<PathIcon>(tick, "Tick").IsVisible);
        Assert.Equal(before, HeaderLeft(tick));
        Click(window, two);
        Assert.Equal((false, true), (one.IsChecked, two.IsChecked));
        window.Close();

        static double HeaderLeft(MenuItem item) => Part<ContentPresenter>(item, "PART_HeaderPresenter").TranslatePoint(default, item)!.Value.X;
    }

    [AvaloniaFact]
    public void A_context_menu_opens_with_the_right_button_and_gives_the_focus_back()
    {
        var button = new Button { Content = "Run", ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Rename" }, new Separator(), new MenuItem { Header = "Delete", Classes = { "danger" } } } } };
        var window = Show(Place(button), "Light", 800, 500);
        button.Focus(NavigationMethod.Tab);
        var at = PlaceOf(button, window).Center;
        window.MouseDown(at, MouseButton.Right);
        window.MouseUp(at, MouseButton.Right);
        Settle(window);
        Assert.True(button.ContextMenu.IsOpen);
        var danger = (MenuItem)button.ContextMenu.Items[2]!;
        Assert.Equal(Resource<Color>("SignalFail"), ColourOf(danger.Foreground));
        var separator = (Separator)button.ContextMenu.Items[1]!;
        Assert.Equal((1d, Resource<Color>("Line")), (separator.Bounds.Height, ColourOf(separator.Background)));
        Press(window, PhysicalKey.Escape);
        Assert.False(button.ContextMenu.IsOpen);
        Assert.Same(button, window.FocusManager!.GetFocusedElement());
        window.Close();
    }

    [AvaloniaFact]
    public void A_menu_bar_is_as_high_as_a_control_and_the_arrows_go_to_the_next_menu()
    {
        var (file, edit) = (new MenuItem { Header = "_File", Items = { new MenuItem { Header = "Open" } } }, new MenuItem { Header = "_Edit", Items = { new MenuItem { Header = "Copy" } } });
        var bar = new Menu { Items = { file, edit } };
        var window = Show(Place(bar), "Light", 800, 500);
        Assert.Equal(32, bar.Bounds.Height);
        Assert.Equal(32, file.Bounds.Height);
        Click(window, file);
        Assert.True(file.IsSubMenuOpen);
        Assert.Equal(Resource<Color>("SurfaceHover"), ColourOf(file.Background));
        var panel = window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "SubmenuPanel" && border.IsEffectivelyVisible);
        Assert.Equal((PlaceOf(file, window).Left, PlaceOf(file, window).Bottom), (PlaceOf(panel, window).Left, PlaceOf(panel, window).Top));
        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal((false, true), (file.IsSubMenuOpen, edit.IsSubMenuOpen));
        Press(window, PhysicalKey.Escape);
        Assert.False(edit.IsSubMenuOpen);
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_a_flyout_and_gives_the_focus_back()
    {
        var inside = new TextBox();
        var button = new Button { Content = "Filter", Flyout = new Flyout { Content = inside } };
        var window = Show(Place(button), "Light", 800, 500);
        button.Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Enter);
        Assert.True(button.Flyout.IsOpen);
        inside.Focus();
        Press(window, PhysicalKey.Escape);
        Assert.False(button.Flyout.IsOpen);
        Assert.Same(button, window.FocusManager!.GetFocusedElement());
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_long_menu_scrolls_inside_its_rounded_corners(bool ownWindow)
    {
        using var popups = new PopupWindows(ownWindow);
        var button = new Button { Content = "Open" };
        var flyout = new MenuFlyout();
        for (var i = 0; i < 80; i++) flyout.Items.Add(new MenuItem { Header = $"Row {i}" });
        var window = Show(Place(button), "Light", 800, 500);
        flyout.ShowAt(button);
        Settle(window);
        var last = (MenuItem)flyout.Items[^1]!;
        var viewer = last.FindAncestorOfType<ScrollViewer>()!;
        Assert.True(viewer.Extent.Height > viewer.Viewport.Height, $"{viewer.Extent} in {viewer.Viewport}");
        last.Focus(NavigationMethod.Directional);
        Settle(window);
        Assert.True(viewer.Offset.Y > 0);
        var panel = last.FindAncestorOfType<MenuFlyoutPresenter>()!;
        var (row, around) = (PlaceOf(last, window), PlaceOf(panel, window));
        Assert.True(row.Bottom <= around.Bottom, $"{row} in {around}");
        var clip = Assert.IsType<RectangleGeometry>(viewer.Clip);
        Assert.Equal(Resource<CornerRadius>("RadiusL").TopLeft - 1, clip.RadiusX);
        Assert.Equal(panel.Bounds.Height - 2, clip.Rect.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void Fluent_controls_with_menus_and_flyouts_still_open()
    {
        var row = new MenuItem { Header = "Row" };
        var split = new SplitButton { Content = "Run", Flyout = new MenuFlyout { Items = { row } } };
        var drop = new DropDownButton { Content = "More", Flyout = new Flyout { Content = "Words" } };
        var bar = new CommandBar { SecondaryCommands = { new CommandBarButton { Label = "Second" } } };
        var window = Show(new StackPanel { Children = { split, drop, bar } }, "Light", 800, 500);
        split.Flyout.ShowAt(split);
        Settle(window);
        Assert.True(row.IsEffectivelyVisible && row.Bounds.Height == 32);
        split.Flyout.Hide();
        drop.Flyout.ShowAt(drop);
        Settle(window);
        Assert.True(drop.Flyout.IsOpen);
        drop.Flyout.Hide();
        bar.IsOpen = true;
        Settle(window);
        Assert.Contains(window.GetVisualDescendants().OfType<CommandBarButton>(), button => button.Label == "Second" && button.IsEffectivelyVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void The_apps_own_values_win_and_a_dash_is_a_separator()
    {
        var own = new MenuItem { Header = "Own", Background = Brushes.Red, Foreground = Brushes.Blue, Icon = new PathIcon { Foreground = Brushes.Green } };
        var dash = new MenuItem { Header = "-" };
        var flyout = new MenuFlyout { Items = { own, dash } };
        flyout.FlyoutPresenterClasses.Add("wide");
        var button = new Button { Content = "Open" };
        var window = new Window { Width = 800, Height = 500, Content = Place(button) };
        window.Styles.Add(new Style(x => x.OfType<MenuFlyoutPresenter>().Class("wide")) { Setters = { new Setter(Layoutable.MinWidthProperty, 300d) } });
        window.Show();
        flyout.ShowAt(button);
        Settle(window);
        Assert.Equal((Brushes.Red, Brushes.Blue, Brushes.Green), (own.Background, own.Foreground, ((PathIcon)own.Icon).Foreground));
        Assert.Equal(300, own.FindAncestorOfType<MenuFlyoutPresenter>()!.Bounds.Width);
        // A line with its gap above and below.
        Assert.Equal(9, dash.Bounds.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void A_menu_works_in_a_data_template_again_after_removal_while_open()
    {
        Button? button = null;
        var items = new ItemsControl
        {
            ItemsSource = new[] { "a" },
            ItemTemplate = new FuncDataTemplate<string>((_, _) => button = new Button { Content = "Open", Flyout = new MenuFlyout { Items = { new MenuItem { Header = "Row" } } } }),
        };
        var place = Place(items);
        var window = Show(place, "Light", 800, 500);
        button!.Flyout!.ShowAt(button);
        Settle(window);
        Assert.True(button.Flyout.IsOpen);
        place.Child = null;
        Settle(window);
        Assert.False(button.Flyout.IsOpen);
        place.Child = items;
        Settle(window);
        button!.Flyout!.ShowAt(button);
        Settle(window);
        var row = (MenuItem)((MenuFlyout)button.Flyout).Items[0]!;
        Assert.Equal(PlaceOf(button, window).Bottom + 5, PlaceOf(row, window).Top);
        window.Close();
    }

    [AvaloniaFact]
    public void A_closed_window_with_an_open_menu_can_be_collected()
    {
        Assert.Empty(StillAlive(OpenAndClose()));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] OpenAndClose()
        {
            using var scene = new Scene();
            scene.Open();
            scene.More.Open();
            Settle(scene.Window);
            return [new(scene.Window), new(scene.Flyout), new(scene.More), new(scene.Again.FindAncestorOfType<MenuFlyoutPresenter>())];
        }
    }

    // The names of the keys come from the platform, which only a test of Avalonia starts.
    [AvaloniaTheory]
    [InlineData(Key.R, KeyModifiers.Control, "Ctrl R")]
    [InlineData(Key.OemPlus, KeyModifiers.Control, "Ctrl +")]
    [InlineData(Key.F5, KeyModifiers.None, "F5")]
    public void A_shortcut_has_spaces(Key key, KeyModifiers modifiers, string text)
    {
        if (OperatingSystem.IsMacOS()) return;
        Assert.Equal(text, new KeyText().Convert(new KeyGesture(key, modifiers), typeof(string), null, CultureInfo.InvariantCulture));
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        owner.GetVisualDescendants().OfType<T>().Single(part => part.Name == name && part.TemplatedParent == owner);

    private static void Click(Window window, Control control)
    {
        var at = PlaceOf(control, window).Center;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Settle(window);
    }

    private static Border Place(Control control)
    {
        control.HorizontalAlignment = HorizontalAlignment.Left;
        control.VerticalAlignment = VerticalAlignment.Top;
        return new Border { Padding = new Thickness(300, 100), Child = control };
    }

    /// <summary>A button with a menu: two rows, a disabled one, and one with a submenu.</summary>
    private sealed class Scene : IDisposable
    {
        public Scene()
        {
            More.Items.Add(Newest);
            Flyout = new MenuFlyout { Items = { Again, new MenuItem { Header = "Off", IsEnabled = false }, Rename, new Separator(), More } };
            Button = new Button { Content = "Menu", Flyout = Flyout };
            Window = Show(Place(Button), "Light", 800, 500);
        }

        public MenuItem Again { get; } = new() { Header = "Run again", InputGesture = new KeyGesture(Key.R, KeyModifiers.Control) };
        public MenuItem Rename { get; } = new() { Header = "Rename" };
        public MenuItem More { get; } = new() { Header = "Sort by" };
        public MenuItem Newest { get; } = new() { Header = "Newest" };
        public MenuFlyout Flyout { get; }
        public Button Button { get; }
        public Window Window { get; }

        public object? Focused => Window.FocusManager!.GetFocusedElement();

        /// <summary>Opens the menu with the keyboard.</summary>
        public void Open()
        {
            Button.Focus(NavigationMethod.Tab);
            Press(Window, PhysicalKey.Enter);
            Assert.True(Flyout.IsOpen);
        }

        public object? Down()
        {
            Press(Window, PhysicalKey.ArrowDown);
            return Focused;
        }

        public void Dispose() => Window.Close();
    }
}
