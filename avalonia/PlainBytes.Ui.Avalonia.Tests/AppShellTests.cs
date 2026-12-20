using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class AppShellTests
{
    [AvaloniaTheory]
    [InlineData(1200, 240, false)]
    [InlineData(900, 240, false)]
    [InlineData(899, 56, false)]
    [InlineData(600, 56, false)]
    [InlineData(599, 0, true)]
    [InlineData(320, 0, true)]
    public void The_sidebar_follows_the_width_of_the_window(double width, double sidebar, bool hasToggle)
    {
        using var shell = new Shell(width);
        Assert.Equal(sidebar, shell.Sidebar);
        Assert.Equal(width - sidebar, shell.Page.Bounds.Width);
        Assert.Equal(hasToggle, shell.Toggle.IsVisible);
    }

    [AvaloniaFact]
    public void The_sidebar_changes_with_the_window()
    {
        using var shell = new Shell(1000);
        foreach (var (width, sidebar) in new[] { (899, 56), (500, 0), (700, 56), (900, 240), (500, 0), (1000, 240) })
        {
            shell.Resize(width);
            Assert.Equal(sidebar, shell.Sidebar);
        }
    }

    [AvaloniaFact]
    public void A_sidebar_that_the_person_closed_stays_closed()
    {
        using var shell = new Shell(1000);
        shell.View.IsPaneOpen = false;
        Assert.Equal(56, shell.Sidebar);
        foreach (var width in new[] { 1100, 700, 500, 1000 }) shell.Resize(width);
        Assert.Equal(56, shell.Sidebar);
    }

    [AvaloniaFact]
    public void A_rail_that_the_person_opened_stays_open_up_to_a_limit()
    {
        using var shell = new Shell(700);
        shell.View.IsPaneOpen = true;
        shell.Resize(800);
        Assert.Equal(240, shell.Sidebar);
        shell.Resize(500);
        Assert.Equal(0, shell.Sidebar);
        shell.Resize(700);
        Assert.Equal(56, shell.Sidebar);
    }

    [AvaloniaTheory]
    [InlineData(700, true, 240)]
    [InlineData(500, true, 240)]
    [InlineData(700, false, 56)]
    [InlineData(1000, true, 240)]
    [InlineData(1000, false, 56)]
    public void A_shell_that_is_shown_again_remembers_the_sidebar(double width, bool isOpen, double sidebar)
    {
        using var shell = new Shell(1000);
        shell.View.IsPaneOpen = isOpen;
        shell.Resize(width);
        for (var i = 0; i < 2; i++)
        {
            shell.Window.Content = new TextBlock { Text = "Elsewhere" };
            shell.Resize(width);
            shell.Window.Content = shell.View;
            shell.Resize(width);
        }
        shell.Resize(1000);
        Assert.Equal(sidebar, shell.Sidebar);
    }

    [AvaloniaFact]
    public void A_shell_first_shown_in_a_narrow_window_opens_its_sidebar_after_it_is_shown_again()
    {
        using var shell = new Shell(700);
        shell.Window.Content = null;
        shell.Resize(700);
        shell.Window.Content = shell.View;
        shell.Resize(1000);
        Assert.Equal(240, shell.Sidebar);
    }

    [AvaloniaFact]
    public void The_focus_is_kept_when_the_shell_changes_its_form()
    {
        using var shell = new Shell(500);
        shell.Open();
        shell.Press(PhysicalKey.Tab);
        shell.Press(PhysicalKey.Tab);
        Assert.Same(shell.Settings, shell.Focused);
        foreach (var width in new[] { 700, 1000, 700 })
        {
            shell.Resize(width);
            Assert.Same(shell.Settings, shell.Focused);
            Assert.Contains(":focus-visible", shell.Settings.Classes);
        }

        // The pane is hidden, so the focus goes to the button that opens it, and back.
        shell.Resize(500);
        Assert.Same(shell.Toggle, shell.Focused);
        shell.Resize(1000);
        Assert.Same(shell.Context, shell.Focused);
        shell.OnPage.Focus();
        foreach (var width in new[] { 500, 700, 1000 })
        {
            shell.Resize(width);
            Assert.Same(shell.OnPage, shell.Focused);
        }
    }

    [AvaloniaFact]
    public void An_app_can_start_with_the_sidebar_closed()
    {
        using var shell = new Shell(1000, view => view.IsPaneOpen = false);
        Assert.Equal(56, shell.Sidebar);
    }

    [AvaloniaFact]
    public void The_rail_shows_the_icons_and_the_first_part_of_the_workspace()
    {
        using var shell = new Shell(700);
        Assert.Equal([false, false, false, false, false], shell.Texts.Select(text => text.IsEffectivelyVisible));
        foreach (var icon in new Visual[] { shell.Runs, shell.Settings }.SelectMany(item => item.GetVisualDescendants().OfType<PathIcon>()).Append<Visual>(shell.Square))
        {
            Assert.True(icon.IsEffectivelyVisible);
            var middle = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, 0), shell.View)!.Value.X;
            Assert.InRange(middle, 27, 28.5);
        }

        shell.Resize(1000);
        Assert.Equal([true, true, true, true, true], shell.Texts.Select(text => text.IsEffectivelyVisible));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_current_page_is_marked_also_at_hover(string variant)
    {
        using var shell = new Shell(1000, variant: variant);
        AssertItem(shell.Runs, "SurfaceSelected", "Indigo");
        AssertItem(shell.Settings, null, "InkMuted");
        shell.Window.MouseMove(shell.Middle(shell.Settings));
        AssertItem(shell.Settings, "SurfaceHover", "InkMuted");
        shell.Window.MouseMove(shell.Middle(shell.Runs));
        AssertItem(shell.Runs, "SurfaceSelected", "Indigo");

        void AssertItem(TemplatedControl item, string? fill, string icon)
        {
            Assert.Equal(fill is null ? Colors.Transparent : Resource<Color>(fill, variant), ColourOf(item.Background));
            Assert.Equal(Resource<Color>(icon, variant), ColourOf(item.GetVisualDescendants().OfType<PathIcon>().Single().Foreground));
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_context_switcher_is_filled_at_hover_and_while_its_menu_is_open(string variant)
    {
        using var shell = new Shell(1000, variant: variant);
        Assert.Equal(Colors.Transparent, ColourOf(shell.Context.Background));
        shell.Window.MouseMove(shell.Middle(shell.Context));
        Assert.Equal(Resource<Color>("SurfaceHover", variant), ColourOf(shell.Context.Background));
        shell.Window.MouseMove(shell.Middle(shell.OnPage));
        Assert.Equal(Colors.Transparent, ColourOf(shell.Context.Background));

        shell.Context.Focus(NavigationMethod.Tab);
        shell.Press(PhysicalKey.Enter);
        Assert.True(shell.Context.Flyout!.IsOpen);
        Assert.Equal(Resource<Color>("SurfaceHover", variant), ColourOf(shell.Context.Background));
        shell.Press(PhysicalKey.Escape);
        Assert.False(shell.Context.Flyout.IsOpen);
        Assert.Equal(Colors.Transparent, ColourOf(shell.Context.Background));
        Assert.Same(shell.Context, shell.Focused);
    }

    [AvaloniaTheory]
    [InlineData(1000)]
    [InlineData(700)]
    public void The_line_under_the_context_switcher_is_not_part_of_the_button(double width)
    {
        using var shell = new Shell(width);
        var line = shell.Context.GetVisualDescendants().OfType<Border>().Single(border => border.BorderThickness.Bottom > 0);
        var bottom = line.TranslatePoint(new Point(0, line.Bounds.Height), shell.Context)!.Value.Y;
        Assert.Equal(shell.Context.Bounds.Height + 7, bottom);
        shell.Window.MouseMove(shell.Context.TranslatePoint(new Point(shell.Context.Bounds.Width / 2, bottom - 1), shell.Window)!.Value);
        Assert.False(shell.Context.IsPointerOver);
    }

    [AvaloniaFact]
    public void The_drawer_stays_open_while_the_context_is_changed()
    {
        using var shell = new Shell(500);
        shell.Open();
        shell.Context.Focus(NavigationMethod.Tab);
        shell.Press(PhysicalKey.Enter);
        Assert.True(shell.Context.Flyout!.IsOpen);
        shell.Press(PhysicalKey.Escape);
        Assert.False(shell.Context.Flyout.IsOpen);
        Assert.True(shell.View.IsPaneOpen);
        shell.Press(PhysicalKey.Escape);
        Assert.False(shell.View.IsPaneOpen);
        Assert.Same(shell.Toggle, shell.Focused);
    }

    [AvaloniaFact]
    public void The_drawer_lies_over_the_page_with_a_scrim_between_them()
    {
        using var shell = new Shell(500);
        Assert.False(shell.Part<Border>("Scrim").IsVisible);
        shell.Open();
        Assert.Equal(240, shell.Sidebar);
        Assert.Equal(500, shell.Page.Bounds.Width);
        Assert.True(shell.Part<Border>("Scrim").IsVisible);
        Assert.Equal(new Size(500, 300), shell.Part<Border>("Scrim").Bounds.Size);
        Assert.Equal(Resource<BoxShadows>("ShadowOverlay"), shell.Part<Border>("Fill").BoxShadow);
        // The labels are back.
        Assert.All(shell.Texts, text => Assert.True(text.IsEffectivelyVisible));
    }

    [AvaloniaFact]
    public void Tab_stays_inside_the_drawer()
    {
        using var shell = new Shell(500);
        shell.Open();
        Assert.Same(shell.Context, shell.Focused);
        var visited = new List<object?>();
        for (var i = 0; i < 4; i++)
        {
            shell.Press(PhysicalKey.Tab);
            visited.Add(shell.Focused);
        }
        Assert.Equal([shell.Runs, shell.Settings, shell.Action, shell.Context], visited);
        shell.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.Same(shell.Action, shell.Focused);
    }

    [AvaloniaTheory]
    [InlineData("Escape")]
    [InlineData("scrim")]
    [InlineData("page")]
    [InlineData("current page")]
    [InlineData("action")]
    public void The_drawer_closes_and_gives_the_focus_back(string how)
    {
        using var shell = new Shell(500);
        shell.Open();
        switch (how)
        {
            case "Escape": shell.Press(PhysicalKey.Escape); break;
            case "scrim": shell.Click(new Point(450, 250)); break;
            case "page": shell.Click(shell.Middle(shell.Settings)); break;
            case "current page": shell.Click(shell.Middle(shell.Runs)); break;
            case "action": shell.Click(shell.Middle(shell.Action)); break;
        }
        Assert.Equal(0, shell.Sidebar);
        Assert.False(shell.Toggle.IsChecked);
        Assert.Same(shell.Toggle, shell.Focused);
        Assert.Contains(":focus-visible", shell.Toggle.Classes);
        Assert.Equal(how == "page", shell.Settings.IsChecked);
    }

    [AvaloniaFact]
    public void A_drawer_opened_with_a_click_shows_no_focus_ring()
    {
        using var shell = new Shell(500);
        shell.Click(shell.Middle(shell.Toggle));
        Assert.Equal(240, shell.Sidebar);
        Assert.Same(shell.Context, shell.Focused);
        Assert.DoesNotContain(":focus-visible", shell.Context.Classes);
        shell.Click(new Point(450, 250));
        Assert.Same(shell.Toggle, shell.Focused);
        Assert.DoesNotContain(":focus-visible", shell.Toggle.Classes);
    }

    [AvaloniaFact]
    public void The_app_can_move_the_focus_to_the_page()
    {
        using var shell = new Shell(500);
        shell.Settings.Click += (_, _) => shell.OnPage.Focus();
        shell.Open();
        shell.Click(shell.Middle(shell.Settings));
        Assert.Equal(0, shell.Sidebar);
        Assert.Same(shell.OnPage, shell.Focused);
    }

    [AvaloniaFact]
    public void The_drawer_becomes_a_sidebar_when_the_window_grows()
    {
        using var shell = new Shell(500);
        shell.Open();
        shell.Resize(1000);
        Assert.Equal(240, shell.Sidebar);
        Assert.Equal(760, shell.Page.Bounds.Width);
        Assert.False(shell.Part<Border>("Scrim").IsVisible);
        // A click on the page closes only a drawer.
        shell.Click(new Point(900, 250));
        Assert.Equal(240, shell.Sidebar);
    }

    [AvaloniaFact]
    public void A_shell_on_the_page_keeps_its_labels_when_the_sidebar_round_it_is_collapsed()
    {
        using var shell = new Shell(1000);
        var (label, count) = (new TextBlock { Text = "Inner" }, new TextBlock { Classes = { "count" }, Text = "3" });
        var name = new TextBlock { Classes = { "name" }, Text = "inner" };
        var inner = new SplitView
        {
            Classes = { "app-shell" },
            Pane = new StackPanel
            {
                Children =
                {
                    new Button { Classes = { "workspace" }, Content = new Grid { Children = { new Border(), name } } },
                    new Button { Classes = { "nav" }, Content = new DockPanel { Children = { new PathIcon(), count, label } } },
                },
            },
        };
        shell.Page.Children.Add(inner);
        Check(true, true);
        shell.View.IsPaneOpen = false;
        Check(false, true);
        inner.IsPaneOpen = false;
        Check(false, false);
        shell.View.IsPaneOpen = true;
        Check(true, false);

        void Check(bool outside, bool inside)
        {
            Assert.All(shell.Texts, text => Assert.Equal(outside, text.IsEffectivelyVisible));
            Assert.All([label, count, name], text => Assert.Equal(inside, text.IsEffectivelyVisible));
        }
    }

    [AvaloniaFact]
    public void A_shell_without_the_class_is_left_alone()
    {
        using var shell = new Shell(1000);
        shell.View.Classes.Remove("app-shell");
        shell.View.IsPaneOpen = true;
        shell.Resize(500);
        Assert.True(shell.View.IsPaneOpen);
    }

    [AvaloniaFact]
    public void A_plain_split_view_and_a_drawer_page_are_left_alone()
    {
        var view = new SplitView { Pane = new TextBlock { Text = "Pane" }, Content = new TextBlock { Text = "Page" } };
        var page = new DrawerPage { Drawer = new TextBlock { Text = "Drawer" }, Content = new TextBlock { Text = "Page" } };
        var window = Show(new StackPanel { Children = { view, page } }, "Light", 1000, 300);
        try
        {
            window.UpdateLayout();
            var views = window.GetVisualDescendants().OfType<SplitView>().ToList();
            Assert.Equal(2, views.Count);
            foreach (var plain in views)
            {
                Assert.Null(plain.Theme);
                Assert.DoesNotContain(plain.GetVisualDescendants().OfType<Border>(), border => border.Name == "Scrim");
            }
            Assert.Equal((320d, SplitViewDisplayMode.Overlay, false), (view.OpenPaneLength, view.DisplayMode, view.IsPaneOpen));
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class Shell : IDisposable
    {
        public Shell(double width, Action<SplitView>? set = null, string variant = "Light")
        {
            View = new SplitView
            {
                Classes = { "app-shell" },
                Pane = new StackPanel { Children = { Context, Runs, Settings, Note(), Action } },
                Content = Page,
            };
            Toggle.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(SplitView.IsPaneOpen)) { Source = View, Mode = BindingMode.TwoWay });
            Context.Content = Workspace();
            set?.Invoke(View);
            Page.Children.AddRange([Toggle, OnPage]);
            Window = Show(View, variant, width, 300);
            Settle();
        }

        public Window Window { get; }
        public SplitView View { get; }
        public StackPanel Page { get; } = new();
        public Button OnPage { get; } = new() { Content = "On the page" };
        public ToggleButton Toggle { get; } = new() { Classes = { "icon", "sidebar-toggle" }, Content = new PathIcon() };
        public RadioButton Runs { get; } = new() { Classes = { "nav" }, IsChecked = true, Content = Item("Runs", "12") };
        public RadioButton Settings { get; } = new() { Classes = { "nav" }, Content = Item("Settings") };
        public Button Context { get; } = new() { Classes = { "workspace" }, Flyout = new MenuFlyout { Items = { new MenuItem { Header = "shop" }, new MenuItem { Header = "docs" } } } };
        public Button Action { get; } = new() { Classes = { "nav" }, Content = new DockPanel { Children = { new PathIcon() } } };
        public Border Square { get; } = new() { Width = 8, Height = 8 };

        public object? Focused => Window.FocusManager!.GetFocusedElement();

        public double Sidebar => Part<Panel>("PART_PaneRoot") is { IsVisible: true } pane ? pane.Bounds.Width : 0;

        /// <summary>The label and count of Runs, the label of Settings, the name of the workspace and the note.</summary>
        public IReadOnlyList<TextBlock> Texts => [.. Part<Panel>("PART_PaneRoot").GetVisualDescendants().OfType<TextBlock>()];

        public T Part<T>(string name) where T : Control
        {
            Settle();
            return View.GetVisualDescendants().OfType<T>().Single(part => part.Name == name && part.TemplatedParent == View);
        }

        public void Resize(double width)
        {
            Window.Width = width;
            Settle();
        }

        /// <summary>Opens the drawer with the keyboard.</summary>
        public void Open()
        {
            Toggle.Focus(NavigationMethod.Tab);
            Press(PhysicalKey.Space);
        }

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Settle();
        }

        public void Click(Point at)
        {
            Window.MouseDown(at, MouseButton.Left);
            Window.MouseUp(at, MouseButton.Left);
            Settle();
        }

        public Point Middle(Control control) => control.TranslatePoint(new Rect(control.Bounds.Size).Center, Window)!.Value;

        public void Dispose() => Window.Close();

        private void Settle()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        private static DockPanel Item(string label, string? count = null)
        {
            var panel = new DockPanel { Children = { new PathIcon() } };
            if (count is not null) panel.Children.Add(new TextBlock { Classes = { "count" }, Text = count, [DockPanel.DockProperty] = Dock.Right });
            panel.Children.Add(new TextBlock { Text = label });
            return panel;
        }

        private static StackPanel Note() => new() { Classes = { "note" }, Children = { new TextBlock { Text = "Remote access on" } } };

        private Grid Workspace() => new()
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            Children = { Square, new TextBlock { Classes = { "name" }, Text = "shop", [Grid.ColumnProperty] = 1 } },
        };
    }
}
