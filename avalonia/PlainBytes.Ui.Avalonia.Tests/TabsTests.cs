using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class TabsTests
{
    [AvaloniaFact]
    public void Tab_stops_once_at_the_selected_tab()
    {
        var tabs = new TabStrip { ItemsSource = new[] { "Runs", "Logs", "Diff" }, SelectedIndex = 1 };
        var (before, after) = (new Button { Content = "Before" }, new Button { Content = "After" });
        InWindow(new StackPanel { Children = { before, tabs, after } }, window =>
        {
            before.Focus();
            Press(window, PhysicalKey.Tab);
            Assert.True(tabs.ContainerFromIndex(1)!.IsFocused);
            Press(window, PhysicalKey.Tab);
            Assert.True(after.IsFocused);
            Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(tabs.ContainerFromIndex(1)!.IsFocused);
        });
    }

    public static TheoryData<string, string> ChangedTabs => new MatrixTheoryData<string, string>(
        ["strip", "switch", "control"],
        ["remove the first", "remove the selected", "remove the last", "insert first", "add last", "replace all"]);

    [AvaloniaTheory]
    [MemberData(nameof(ChangedTabs))]
    public void Tab_stops_at_the_selected_tab_also_after_the_tabs_change(string kind, string change)
    {
        var items = new ObservableCollection<string> { "Runs", "Logs", "Diff", "Notes" };
        SelectingItemsControl tabs = kind == "control" ? new TabControl() : new TabStrip();
        if (kind == "switch") tabs.Classes.Add("segmented");
        tabs.ItemsSource = items;
        tabs.SelectedIndex = 1;
        var (before, after) = (new Button { Content = "Before" }, new Button { Content = "After" });
        InWindow(new StackPanel { Children = { before, tabs, after } }, window =>
        {
            switch (change)
            {
                case "remove the first": items.RemoveAt(0); break;
                case "remove the selected": items.RemoveAt(1); break;
                case "remove the last": items.RemoveAt(3); break;
                case "insert first": items.Insert(0, "New"); break;
                case "add last": items.Add("New"); break;
                case "replace all": tabs.ItemsSource = new[] { "One", "Two" }; break;
            }
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var selected = tabs.ContainerFromIndex(tabs.SelectedIndex);
            Assert.NotNull(selected);
            before.Focus();
            Press(window, PhysicalKey.Tab);
            Assert.Same(selected, window.FocusManager!.GetFocusedElement());
            Press(window, PhysicalKey.Tab);
            Assert.True(after.IsFocused);
            Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.Same(selected, window.FocusManager!.GetFocusedElement());
            Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(before.IsFocused);
        });
    }

    [AvaloniaFact]
    public void The_arrow_keys_select_the_tab_beside_it()
    {
        var tabs = new TabStrip { ItemsSource = new[] { "Runs", "Logs", "Diff" } };
        InWindow(tabs, window =>
        {
            tabs.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.ArrowRight);
            Assert.Equal(1, tabs.SelectedIndex);
            Assert.True(tabs.ContainerFromIndex(1)!.IsFocused);
            Press(window, PhysicalKey.ArrowLeft);
            Assert.Equal(0, tabs.SelectedIndex);
        });
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tabs_that_overflow_scroll_on_one_line(bool withContent)
    {
        var names = Enumerable.Range(0, 20).Select(i => $"Document {i}").ToList();
        SelectingItemsControl tabs = withContent ? new TabControl { ItemsSource = names } : new TabStrip { ItemsSource = names };
        tabs.VerticalAlignment = VerticalAlignment.Top;
        InWindow(tabs, window =>
        {
            var scroller = tabs.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "PART_ScrollViewer");
            Assert.True(scroller.Extent.Width > scroller.Viewport.Width);
            Assert.Equal(32, scroller.Viewport.Height);
            Assert.Equal(8, scroller.GetVisualDescendants().OfType<ScrollBar>().Single(bar => bar.IsEffectivelyVisible).Bounds.Height);

            tabs.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
            for (var i = 0; i < 6; i++) Press(window, PhysicalKey.ArrowRight);
            window.UpdateLayout();
            Assert.Equal(6, tabs.SelectedIndex);
            var tab = tabs.ContainerFromIndex(6)!;
            var left = tab.TranslatePoint(default, scroller)!.Value.X;
            Assert.InRange(left, 0, scroller.Viewport.Width - tab.Bounds.Width);
        });
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_focus_ring_is_inside_the_tab_and_whole(string variant)
    {
        var tabs = new TabStrip { ItemsSource = new[] { "Runs", "Logs" } };
        InWindow(tabs, window =>
        {
            var tab = tabs.ContainerFromIndex(0)!;
            tab.Focus(NavigationMethod.Tab);
            // The ring joins the scene one frame after the focus change.
            window.CaptureRenderedFrame()?.Dispose();
            using var frame = window.CaptureRenderedFrame()!;
            var area = new Rect(tab.TranslatePoint(default, window)!.Value, tab.Bounds.Size);
            Point[] sides = [new(area.Left, area.Center.Y), new(area.Center.X, area.Top), new(area.Right - 1, area.Center.Y), new(area.Center.X, area.Bottom - 1)];
            Assert.All(sides, side => Assert.Equal(Resource<Color>("Indigo", variant), Pixel(frame, side)));
        }, variant);
    }

    [AvaloniaFact]
    public void The_close_button_closes_its_tab_without_selecting_it()
    {
        var closed = new List<string>();
        var tabs = new TabStrip
        {
            ItemsSource = new[] { "Runs", "Logs" },
            ItemTemplate = new FuncDataTemplate<string>((name, _) =>
            {
                var close = new Button { Classes = { "close" }, Content = new PathIcon() };
                AutomationProperties.SetName(close, $"Close {name}");
                close.Click += (_, _) => closed.Add(name);
                return new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = name }, close } };
            }),
        };
        InWindow(tabs, window =>
        {
            var close = tabs.ContainerFromIndex(1)!.GetVisualDescendants().OfType<Button>().Single();
            Assert.Equal(new Size(16, 16), close.Bounds.Size);
            Assert.False(close.Focusable);
            Click(window, close);
            Assert.Equal(["Logs"], closed);
            Assert.Equal(0, tabs.SelectedIndex);
        });
    }

    [AvaloniaFact]
    public void A_label_is_on_one_line_with_or_without_an_icon()
    {
        static StackPanel WithIcon(string label) => new() { Orientation = Orientation.Horizontal, Children = { new PathIcon { Width = 16, Height = 16 }, new TextBlock { Text = label } } };
        InWindow(
            new StackPanel
            {
                Children =
                {
                    new TabStrip { Items = { new TabStripItem { Content = "Runs" }, new TabStripItem { Content = WithIcon("Logs") } } },
                    new TabControl { Items = { new TabItem { Header = "Runs" }, new TabItem { Header = WithIcon("Logs") } } },
                },
            },
            window =>
            {
                foreach (var tabs in window.GetVisualDescendants().OfType<SelectingItemsControl>())
                {
                    var tops = tabs.GetVisualDescendants().OfType<TextBlock>().Select(text => text.TranslatePoint(default, tabs)!.Value.Y).ToList();
                    Assert.Equal(2, tops.Count);
                    Assert.Equal(tops[0], tops[1]);
                }
            });
    }

    [AvaloniaFact]
    public void A_count_is_found_in_the_tabs_of_both_controls()
    {
        InWindow(
            new StackPanel
            {
                Children =
                {
                    new TabStrip { Items = { new TabStripItem { Content = Count() } } },
                    new TabControl { Items = { new TabItem { Header = Count() } } },
                },
            },
            window =>
            {
                var counts = window.GetVisualDescendants().OfType<ContentControl>().Where(control => control.Classes.Contains("count")).ToList();
                Assert.Equal(2, counts.Count);
                Assert.All(counts, count =>
                {
                    Assert.Equal(Resource<double>("TabsCountSize"), count.FontSize);
                    Assert.Equal(Resource<Color>("SurfaceSunken"), ColourOf(count.Background));
                });
            });

        static ContentControl Count() => new() { Classes = { "count" }, Content = "4" };
    }

    [AvaloniaFact]
    public void A_tab_control_has_the_look_of_a_tab_strip()
    {
        var strip = new TabStrip { Items = { new TabStripItem { Content = "Runs" }, new TabStripItem { Content = "Logs" } } };
        var control = new TabControl { Items = { new TabItem { Header = "Runs", Content = "The runs" }, new TabItem { Header = "Logs", Content = "The logs" } } };
        InWindow(new StackPanel { Children = { strip, control } }, window =>
        {
            for (var i = 0; i < 2; i++)
            {
                var (one, other) = ((TemplatedControl)strip.ContainerFromIndex(i)!, (TemplatedControl)control.ContainerFromIndex(i)!);
                Assert.Equal(one.Bounds, other.Bounds);
                Assert.Equal(ColourOf(one.Foreground), ColourOf(other.Foreground));
                Assert.Equal(one.FontSize, other.FontSize);
            }

            Assert.Contains(control.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "The runs");
            control.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.ArrowRight);
            window.UpdateLayout();
            Assert.Equal(1, control.SelectedIndex);
            Assert.Contains(control.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "The logs");
        });
    }

    [AvaloniaTheory]
    [InlineData(Dock.Left)]
    [InlineData(Dock.Right)]
    [InlineData(Dock.Bottom)]
    public void Tabs_on_another_side_can_still_be_used(Dock side)
    {
        var content = new Border();
        var control = new TabControl { TabStripPlacement = side, Height = 100, Items = { new TabItem { Header = "Runs", Content = content }, new TabItem { Header = "Logs" } } };
        InWindow(control, window =>
        {
            var place = new Rect(content.TranslatePoint(default, window)!.Value, content.Bounds.Size);
            var tabs = Enumerable.Range(0, 2).Select(i => control.ContainerFromIndex(i)!).Select(tab => new Rect(tab.TranslatePoint(default, window)!.Value, tab.Bounds.Size)).ToList();
            Assert.Equal(side != Dock.Bottom, tabs[1].Top >= tabs[0].Bottom);
            Assert.All(tabs, tab => Assert.True(side switch { Dock.Left => tab.Right <= place.Left, Dock.Right => tab.Left >= place.Right, _ => tab.Top >= place.Bottom }));
            Click(window, control.ContainerFromIndex(1)!);
            Assert.Equal(1, control.SelectedIndex);
        });
    }

    [AvaloniaFact]
    public void Fluents_tabbed_page_keeps_its_own_tabs()
    {
        var page = new TabbedPage { Pages = new[] { new ContentPage { Header = "Home", Content = "The home page" }, new ContentPage { Header = "Profile", Content = "The profile" } } };
        InWindow(page, window =>
        {
            var tabs = page.GetVisualDescendants().OfType<TabItem>().ToList();
            Assert.Equal(2, tabs.Count);
            Assert.All(tabs, tab => Assert.Equal(48, tab.Bounds.Height));
            // They share the width.
            Assert.Equal(tabs[0].Bounds.Width, tabs[1].Bounds.Width);
            Assert.Contains(page.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "The home page" && text.IsEffectivelyVisible);
            Click(window, tabs[1]);
            window.UpdateLayout();
            Assert.Contains(page.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "The profile");
        });
    }

    private static void InWindow(Control content, Action<Window> check, string variant = "Light")
    {
        var window = Show(content, variant, 340, 200);
        try
        {
            window.UpdateLayout();
            check(window);
        }
        finally
        {
            window.Close();
        }
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
    }

    private static void Click(Window window, Control control)
    {
        var at = control.TranslatePoint(new Rect(control.Bounds.Size).Center, window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }
}
