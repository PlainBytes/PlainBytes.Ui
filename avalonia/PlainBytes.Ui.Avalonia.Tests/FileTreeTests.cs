using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class FileTreeTests
{
    private sealed class Node(string name, params Node[] inside)
    {
        public string Name { get; } = name;
        public ObservableCollection<Node> Inside { get; } = [.. inside];
        public override string ToString() => Name;
    }

    /// <summary>A tree between two buttons: a > b > (deep, last), then c.</summary>
    private sealed class Scene : IDisposable
    {
        public Button Before { get; } = new() { Content = "before" };
        public Button After { get; } = new() { Content = "after" };
        public TreeView Tree { get; }
        public Window Window { get; }

        public Scene(TreeView? tree = null, string variant = "Light", double width = 300)
        {
            Tree = tree ?? new TreeView { Items = { Row("a", Row("b", Row("deep"), Row("last"))), Row("c") } };
            Window = Show(new StackPanel { Children = { Before, Tree, After } }, variant, width, 500);
            Settle();
        }

        public void Settle()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
        }

        public TreeViewItem this[string name] => Tree.GetVisualDescendants().OfType<TreeViewItem>().First(row => NameOf(row) == name);

        public string? Focused => Window.FocusManager?.GetFocusedElement() switch
        {
            TreeViewItem row => NameOf(row),
            Button button => (string?)button.Content,
            var other => other?.GetType().Name,
        };

        public string? Selected => Tree.SelectedItem is TreeViewItem row ? NameOf(row) : Tree.SelectedItem?.ToString();

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Settle();
        }

        /// <summary>Selects a row and gives it the focus, as Tab does.</summary>
        public void Enter(string name)
        {
            Tree.SelectedItem = Tree.TreeItemFromContainer(this[name]);
            Settle();
            this[name].Focus(NavigationMethod.Tab);
            Settle();
        }

        public void TabThrough(string row)
        {
            Before.Focus();
            Press(PhysicalKey.Tab);
            Assert.Equal(row, Focused);
            Press(PhysicalKey.Tab);
            Assert.Equal("after", Focused);
            Press(PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.Equal(row, Focused);
            Press(PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.Equal("before", Focused);
        }

        public Rect Area(Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(Window)!.Value);

        public Border Root(string name) => Part<Border>(this[name], "PART_LayoutRoot");

        public void Dispose() => Window.Close();
    }

    private static string? NameOf(TreeViewItem row) => row.Header?.ToString();

    private static T Part<T>(TreeViewItem row, string name) where T : Control =>
        row.GetVisualDescendants().OfType<T>().First(part => part.Name == name && part.TemplatedParent == row);

    private static TreeViewItem Row(string name, params TreeViewItem[] inside)
    {
        var row = new TreeViewItem { Header = name, IsExpanded = inside.Length > 0 };
        foreach (var child in inside) row.Items.Add(child);
        return row;
    }

    private static TreeView Bound(params Node[] nodes) => new()
    {
        ItemsSource = new ObservableCollection<Node>(nodes),
        ItemTemplate = new FuncTreeDataTemplate<Node>((node, _) => new TextBlock { Text = node.Name }, node => node.Inside),
        Styles = { new Style(x => x.OfType<TreeViewItem>()) { Setters = { new Setter(TreeViewItem.IsExpandedProperty, true) } } },
    };

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_plain_tree_has_the_rows_of_a_file_tree(string variant)
    {
        using var scene = new Scene(variant: variant);
        Assert.All(new[] { "a", "b", "deep", "last", "c" }, name => Assert.Equal(28, scene.Root(name).Bounds.Height));
        double TextAt(string name) => scene.Area(scene[name].GetVisualDescendants().OfType<TextBlock>().First()).X;
        Assert.Equal(16, TextAt("b") - TextAt("a"));
        Assert.Equal(16, TextAt("deep") - TextAt("b"));
        Assert.Equal(28, scene.Tree.GetVisualDescendants().OfType<TextBlock>().First().TransformToVisual(scene.Root("a"))!.Value.M31);

        scene.Tree.SelectedItem = scene["b"];
        scene.Settle();
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush", variant).Color, ColourOf(scene.Root("b").Background));
        Assert.Equal(Resource<ISolidColorBrush>("IndigoBrush", variant).Color, ColourOf(Part<ToggleButton>(scene["b"], "PART_ExpandCollapseChevron").Foreground));
        Assert.Equal(Resource<ISolidColorBrush>("InkMutedBrush", variant).Color, ColourOf(Part<ToggleButton>(scene["a"], "PART_ExpandCollapseChevron").Foreground));
        Assert.False(Part<ToggleButton>(scene["deep"], "PART_ExpandCollapseChevron").IsVisible);
    }

    [AvaloniaFact]
    public void Hovering_a_row_leaves_the_rows_in_it_and_around_it()
    {
        using var scene = new Scene();
        scene.Window.MouseMove(scene.Area(scene.Root("b")).Center);
        scene.Settle();
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceHoverBrush").Color, ColourOf(scene.Root("b").Background));
        Assert.All(new[] { "a", "deep", "last", "c" }, name => Assert.Equal(Colors.Transparent, ColourOf(scene.Root(name).Background)));
    }

    [AvaloniaFact]
    public void Only_the_icon_of_the_selected_row_is_indigo()
    {
        static TreeViewItem WithIcon(string name, params TreeViewItem[] inside)
        {
            var row = Row(name, inside);
            row.Header = new Grid { Classes = { "row" }, ColumnDefinitions = new("Auto,*,Auto"), Children = { new PathIcon(), new TextBlock { Text = name } } };
            return row;
        }
        var child = WithIcon("child");
        var folder = WithIcon("folder", child);
        using var scene = new Scene(new TreeView { Items = { folder } });
        scene.Tree.SelectedItem = folder;
        scene.Settle();
        static Color Icon(TreeViewItem row) => ColourOf(((Grid)row.Header!).Children.OfType<PathIcon>().Single().Foreground);
        Assert.Equal(Resource<ISolidColorBrush>("IndigoBrush").Color, Icon(folder));
        Assert.Equal(Resource<ISolidColorBrush>("InkMutedBrush").Color, Icon(child));
    }

    [AvaloniaFact]
    public void A_template_gives_the_same_row_with_an_indigo_icon()
    {
        var tree = Bound(new Node("one"), new Node("two"));
        tree.ItemTemplate = new FuncTreeDataTemplate<Node>(
            (node, _) => new Grid { Classes = { "row" }, ColumnDefinitions = new("Auto,*,Auto"), Children = { new PathIcon(), new TextBlock { Text = node.Name }, new TextBlock { Classes = { "facts" }, Text = "M" } } },
            node => node.Inside);
        using var scene = new Scene(tree);
        tree.SelectedItem = ((IEnumerable<Node>)tree.ItemsSource!).First();
        scene.Settle();
        Color Icon(string name) => ColourOf(scene[name].GetVisualDescendants().OfType<PathIcon>().First(icon => icon.Parent is Grid { Classes: var classes } && classes.Contains("row")).Foreground);
        Assert.Equal(Resource<ISolidColorBrush>("IndigoBrush").Color, Icon("one"));
        Assert.Equal(Resource<ISolidColorBrush>("InkMutedBrush").Color, Icon("two"));
        var fact = scene["one"].GetVisualDescendants().OfType<TextBlock>().Single(text => text.Classes.Contains("facts"));
        Assert.Equal(scene.Area(scene.Root("one")).Right - 8, scene.Area(fact).Right, 1d);
    }

    [AvaloniaFact]
    public void A_grid_with_the_row_class_outside_a_tree_stays_as_it_is()
    {
        var grid = new Grid { Classes = { "row" }, Children = { new TextBlock { Text = "x" } } };
        var window = Show(grid, "Light");
        Assert.Null(grid.Background);
        Assert.Equal(0, grid.ColumnSpacing);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Shutting_a_folder_round_the_selected_row_selects_and_focuses_the_folder(bool bound)
    {
        using var scene = new Scene(bound ? Bound(new Node("a", new Node("b", new Node("deep"), new Node("last"))), new Node("c")) : null);
        scene.Enter("deep");
        scene["a"].IsExpanded = false;
        scene.Settle();
        Assert.Equal("a", scene.Selected);
        Assert.Equal("a", scene.Focused);
        Assert.Contains(":focus-visible", scene["a"].Classes);
        scene.TabThrough("a");
        scene["a"].IsExpanded = true;
        scene.Settle();
        Assert.Equal("a", scene.Selected);
        scene.TabThrough("a");
    }

    [AvaloniaFact]
    public void Shutting_a_folder_takes_no_focus_from_elsewhere_and_no_selection_outside_it()
    {
        using var scene = new Scene();
        scene.Enter("deep");
        scene.After.Focus();
        scene["a"].IsExpanded = false;
        scene.Settle();
        Assert.Equal("a", scene.Selected);
        Assert.Equal("after", scene.Focused);

        scene["a"].IsExpanded = true;
        scene.Tree.SelectedItem = scene["c"];
        scene["a"].IsExpanded = false;
        scene.Settle();
        Assert.Equal("c", scene.Selected);
    }

    [AvaloniaFact]
    public void Shutting_a_folder_keeps_the_rest_of_a_multiple_selection()
    {
        using var scene = new Scene();
        scene.Tree.SelectionMode = SelectionMode.Multiple;
        scene.Tree.SelectedItems.Add(scene["deep"]);
        scene.Tree.SelectedItems.Add(scene["c"]);
        scene["a"].IsExpanded = false;
        scene.Settle();
        Assert.Equal(["c"], scene.Tree.SelectedItems.Cast<TreeViewItem>().Select(NameOf));
        scene.TabThrough("c");
    }

    [AvaloniaFact]
    public void A_selection_the_app_bound_stays_bound()
    {
        var (inner, outer) = (new Node("inner"), new Node("other"));
        var folder = new Node("folder", inner);
        var tree = Bound(folder, outer);
        var owner = new ContentControl { Tag = inner };
        tree.Bind(TreeView.SelectedItemProperty, new Binding("Tag") { Source = owner, Mode = BindingMode.TwoWay });
        using var scene = new Scene(tree);
        scene["folder"].IsExpanded = false;
        scene.Settle();
        Assert.Same(folder, owner.Tag);
        owner.Tag = outer;
        scene.Settle();
        Assert.Equal("other", scene.Selected);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tab_still_passes_the_tree_after_the_selected_row_is_removed(bool bound)
    {
        using var scene = new Scene(bound ? Bound(new Node("a", new Node("b", new Node("deep"), new Node("last"))), new Node("c")) : null);
        scene.Enter("deep");
        if (bound) ((IEnumerable<Node>)scene.Tree.ItemsSource!).First().Inside[0].Inside.RemoveAt(0);
        else scene["b"].Items.RemoveAt(0);
        scene.Settle();
        scene.TabThrough("a");
    }

    // The tree handles the focus event of an arrow key.
    [AvaloniaFact]
    public void Shutting_a_folder_keeps_the_focus_that_an_arrow_key_moved()
    {
        using var scene = new Scene();
        scene.Enter("a");
        scene.Press(PhysicalKey.ArrowDown);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal("deep", scene.Focused);
        scene["a"].IsExpanded = false;
        scene.Settle();
        Assert.Equal("a", scene.Selected);
        Assert.Equal("a", scene.Focused);
    }

    // Avalonia gives Tab to the selected row, or else the first one, also when that row can't take the focus.
    [AvaloniaTheory]
    [InlineData("in a shut folder", "a")]
    [InlineData("disabled", "b")]
    [InlineData("hidden", "b")]
    [InlineData("in a hidden folder", "a")]
    [InlineData("first disabled", "c")]
    public void Tab_passes_a_tree_whose_row_cannot_take_the_focus(string kind, string row)
    {
        using var scene = new Scene();
        var deep = scene["deep"];
        if (kind == "in a shut folder")
        {
            scene["a"].IsExpanded = false;
            scene.Settle();
        }
        if (kind != "first disabled") scene.Tree.SelectedItem = deep;
        if (kind == "disabled") deep.IsEnabled = false;
        if (kind == "hidden") deep.IsVisible = false;
        if (kind == "in a hidden folder") scene["b"].IsVisible = false;
        if (kind == "first disabled") scene["a"].IsEnabled = false;
        scene.Settle();
        scene.TabThrough(row);
        // The app chose the selection.
        Assert.Equal(kind == "first disabled" ? null : "deep", scene.Selected);
    }

    [AvaloniaFact]
    public void Tab_passes_a_tree_without_a_row_that_can_take_the_focus()
    {
        using var scene = new Scene();
        scene["a"].IsEnabled = false;
        scene["c"].IsEnabled = false;
        scene.Settle();
        scene.Before.Focus();
        scene.Press(PhysicalKey.Tab);
        Assert.Equal("after", scene.Focused);
        scene.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.Equal("before", scene.Focused);
    }

    [AvaloniaFact]
    public void Tab_goes_into_the_next_tree_and_not_another_one()
    {
        var other = new TreeView { Items = { Row("x", Row("y")), Row("z") } };
        using var scene = new Scene();
        ((StackPanel)scene.Window.Content!).Children.Insert(0, other);
        scene.Settle();
        other.SelectedItem = ((TreeViewItem)other.Items[0]!).Items[0];
        scene.Tree.SelectedItem = scene["deep"];
        ((TreeViewItem)other.SelectedItem!).IsEnabled = false;
        scene["deep"].IsEnabled = false;
        scene.Settle();
        scene.TabThrough("b");
        scene.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.Equal("x", scene.Focused);

        // A tree that was taken out leaves the keys of the window alone.
        ((StackPanel)scene.Window.Content!).Children.Remove(scene.Tree);
        scene.Before.Focus();
        scene.Press(PhysicalKey.Tab);
        Assert.Equal("after", scene.Focused);
    }

    [AvaloniaFact]
    public void The_keys_go_through_the_rows_in_sight()
    {
        using var scene = new Scene();
        scene.Enter("c");
        foreach (var (key, row) in new[]
        {
            (PhysicalKey.ArrowUp, "last"), (PhysicalKey.ArrowUp, "deep"), (PhysicalKey.ArrowUp, "b"), (PhysicalKey.ArrowUp, "a"), (PhysicalKey.ArrowUp, "a"),
            (PhysicalKey.End, "c"), (PhysicalKey.ArrowDown, "c"), (PhysicalKey.Home, "a"),
            (PhysicalKey.ArrowDown, "b"), (PhysicalKey.ArrowLeft, "b"), (PhysicalKey.ArrowDown, "c"), (PhysicalKey.ArrowUp, "b"),
            (PhysicalKey.ArrowRight, "b"), (PhysicalKey.ArrowRight, "deep"), (PhysicalKey.ArrowLeft, "b"),
        })
        {
            scene.Press(key);
            Assert.Equal(row, scene.Focused);
            Assert.Equal(row, scene.Selected);
        }
    }

    [AvaloniaFact]
    public void The_keys_pass_rows_that_cannot_be_used()
    {
        using var scene = new Scene();
        scene["last"].IsEnabled = false;
        scene["deep"].IsVisible = false;
        scene.Enter("c");
        scene.Press(PhysicalKey.ArrowUp);
        Assert.Equal("b", scene.Focused);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal("c", scene.Focused);
    }

    [AvaloniaFact]
    public void Shift_selects_the_rows_between()
    {
        using var scene = new Scene();
        scene.Tree.SelectionMode = SelectionMode.Multiple;
        scene.Enter("c");
        scene.Press(PhysicalKey.ArrowUp, RawInputModifiers.Shift);
        scene.Press(PhysicalKey.ArrowUp, RawInputModifiers.Shift);
        Assert.Equal(["c", "deep", "last"], scene.Tree.SelectedItems.Cast<TreeViewItem>().Select(NameOf).Order());
    }

    [AvaloniaFact]
    public void A_box_in_a_row_and_an_app_keep_their_keys()
    {
        var box = new TextBox { Text = "name" };
        using var scene = new Scene(new TreeView { Items = { Row("a"), new TreeViewItem { Header = box }, Row("c") } });
        box.Focus();
        scene.Press(PhysicalKey.End);
        Assert.True(box.IsFocused);
        Assert.Equal(4, box.CaretIndex);

        scene.Tree.AddHandler(InputElement.KeyDownEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);
        scene.Enter("a");
        scene.Press(PhysicalKey.End);
        Assert.Equal("a", scene.Focused);
    }

    [AvaloniaTheory]
    [InlineData("a-very-long-mediator-name.axaml.cs", false)]
    [InlineData("a-very-long-mediator-name.axaml.cs", true)]
    [InlineData("קובץ-ארוך-מאוד-עם-שם.axaml.cs", false)]
    [InlineData("קובץ-ארוך-מאוד-עם-שם.axaml.cs", true)]
    public void A_long_file_name_keeps_its_start_and_its_end(string name, bool isRightToLeft)
    {
        var text = new TextBlock { Classes = { "file" }, Text = name };
        using var scene = new Scene(new TreeView { Items = { new TreeViewItem { Header = new Grid { Classes = { "row" }, ColumnDefinitions = new("Auto,*,Auto"), Children = { text } } } } });
        scene.Window.FlowDirection = isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        foreach (var width in new[] { 180, 160, 150 })
        {
            scene.Tree.Width = width;
            scene.Settle();
            var line = text.TextLayout.TextLines.Single();
            Assert.True(line.HasCollapsed);
            Assert.True(line.WidthIncludingTrailingWhitespace <= text.Bounds.Width + 0.5, $"{line.WidthIncludingTrailingWhitespace} in {text.Bounds.Width}");
            // The runs are in the order they are drawn, so right to left only the characters can be compared.
            static string Sorted(string text) => string.Concat(text.Order());
            var parts = line.TextRuns.Select(run => run.Text.ToString()).ToList();
            var cut = Enumerable.Range(1, name.Length - 11).Select(head => name[..head] + "…" + name[^10..]);
            Assert.True(cut.Select(Sorted).Contains(Sorted(string.Concat(parts))), $"{width}: {string.Join(" | ", parts)}");
            Assert.Contains(parts, part => part.EndsWith("axaml.cs", StringComparison.Ordinal));
        }
    }

    [AvaloniaFact]
    public void A_short_name_and_a_folder_are_cut_at_their_end()
    {
        var file = new TextBlock { Classes = { "file" }, Text = "sixteen-chars.md" };
        var folder = new TextBlock { Text = "a-folder-with-a-long-name-of-its-own" };
        var tree = new TreeView { Width = 110 };
        foreach (var text in new[] { file, folder }) tree.Items.Add(new TreeViewItem { Header = new Grid { Classes = { "row" }, ColumnDefinitions = new("Auto,*,Auto"), Children = { text } } });
        using var scene = new Scene(tree);
        Assert.All(new[] { file, folder }, text => Assert.EndsWith("…", string.Concat(text.TextLayout.TextLines[0].TextRuns.Select(run => run.Text.ToString()))));
        tree.Width = 290;
        scene.Settle();
        Assert.False(file.TextLayout.TextLines[0].HasCollapsed);
    }

    [AvaloniaFact]
    public void A_name_with_no_room_does_not_throw()
    {
        var text = new TextBlock { Classes = { "file" }, Text = "a-very-long-mediator-name.axaml.cs" };
        using var scene = new Scene(new TreeView { Items = { new TreeViewItem { Header = new Grid { Classes = { "row" }, ColumnDefinitions = new("Auto,*,Auto"), Children = { text } } } } });
        for (var width = 0; width < 120; width += 7)
        {
            scene.Tree.Width = width;
            scene.Settle();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_ring_shows_in_full_inside_a_pane_that_cuts_it_off(string variant)
    {
        var tree = new TreeView { Items = { Row("a", Row("b")) } };
        var window = Show(new Border { ClipToBounds = true, Child = tree }, variant, 200, 100);
        tree.Items.OfType<TreeViewItem>().Single().Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame()!;
        var indigo = Resource<ISolidColorBrush>("IndigoBrush", variant).Color;
        // The row is 200 by 28, below 4px of padding, and the ring is its own 2px.
        Assert.All(new[] { (100, 4), (100, 5), (100, 30), (100, 31), (0, 18), (1, 18), (198, 18), (199, 18) }, at => Assert.Equal(indigo, Pixel(frame, at.Item1, at.Item2)));
        Assert.All(new[] { (100, 3), (100, 6), (100, 29), (100, 32), (2, 18), (197, 18) }, at => Assert.NotEqual(indigo, Pixel(frame, at.Item1, at.Item2)));
        window.Close();
    }

    [AvaloniaFact]
    public void Right_to_left_mirrors_the_rows()
    {
        using var scene = new Scene();
        scene.Window.FlowDirection = FlowDirection.RightToLeft;
        scene["b"].IsExpanded = false;
        scene.Settle();
        var root = scene.Area(scene.Root("b"));
        var chevron = Part<ToggleButton>(scene["b"], "PART_ExpandCollapseChevron");
        Assert.Equal(root.Right - 8 - 16, scene.Area(chevron).Right);
        // The chevron points to the left: its tip, the rightmost point of the drawing, is drawn left of its other end.
        var drawing = chevron.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
        var area = drawing.RenderedGeometry!.Bounds;
        var toWindow = drawing.TransformToVisual(scene.Window)!.Value;
        Assert.True(area.TopRight.Transform(toWindow).X < area.TopLeft.Transform(toWindow).X);
    }

    [AvaloniaFact]
    public void A_tree_in_the_template_of_an_app_keeps_what_the_template_sets()
    {
        var host = new ContentControl
        {
            Template = new FuncControlTemplate<ContentControl>((_, _) => new TreeView
            {
                [!TemplatedControl.PaddingProperty] = new TemplateBinding(TemplatedControl.PaddingProperty),
                Items = { Row("a", Row("b")) },
            }),
            Padding = new Thickness(20),
        };
        var window = Show(host, "Light", 300, 200);
        var tree = window.GetVisualDescendants().OfType<TreeView>().Single();
        Assert.Equal(new Thickness(20), tree.Padding);
        var first = tree.GetVisualDescendants().OfType<TreeViewItem>().First();
        Assert.Equal(new Point(20, 20), first.TranslatePoint(default, tree));
        first.Focus(NavigationMethod.Tab);
        window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
        Assert.Equal("b", NameOf((TreeViewItem)tree.SelectedItem!));
        window.Close();
    }

    [AvaloniaFact]
    public void A_larger_text_in_a_row_is_not_cut()
    {
        var text = new TextBlock { Text = "Large", FontSize = 32 };
        using var scene = new Scene(new TreeView { Items = { new TreeViewItem { Header = text } } });
        Assert.True(text.Bounds.Height >= 32, $"{text.Bounds.Height}");
        Assert.True(scene.Tree.GetVisualDescendants().OfType<Border>().First(part => part.Name == "PART_LayoutRoot").Bounds.Height >= text.Bounds.Height);
    }

    [AvaloniaFact]
    public void A_tree_works_when_shown_a_second_time()
    {
        var tree = new TreeView { Items = { Row("a", Row("b", Row("deep"), Row("last"))), Row("c") } };
        var tabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "one", Content = tree }, new TabItem { Header = "two", Content = "other" } } };
        var window = Show(tabs, "Light", 300, 400);
        foreach (var index in new[] { 1, 0, 1, 0 })
        {
            tabs.SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
        var folder = tree.Items.OfType<TreeViewItem>().First();
        var deep = folder.Items.OfType<TreeViewItem>().Single().Items.OfType<TreeViewItem>().First();
        tree.SelectedItem = deep;
        deep.Focus(NavigationMethod.Tab);
        folder.IsExpanded = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(folder, tree.SelectedItem);
        Assert.True(folder.IsFocused);
        window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
        Assert.Equal("c", NameOf((TreeViewItem)tree.SelectedItem!));
        window.Close();
    }

    [AvaloniaFact]
    public void A_shut_folder_builds_no_rows_and_a_placeholder_can_load_them()
    {
        var folder = new TreeViewItem { Header = "folder", ItemsSource = Enumerable.Range(0, 5000).ToList() };
        var lazy = new TreeViewItem { Header = "lazy", Items = { "Loading" } };
        TreeViewItem.IsExpandedProperty.Changed.AddClassHandler<TreeViewItem>((row, change) =>
        {
            if (row != lazy || change.NewValue is not true) return;
            row.Items.Clear();
            row.Items.Add(Row("loaded"));
        });
        using var scene = new Scene(new TreeView { Items = { folder, lazy } });
        Assert.Equal(2, scene.Tree.GetVisualDescendants().OfType<TreeViewItem>().Count());
        scene.Enter("lazy");
        scene.Press(PhysicalKey.ArrowRight);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal("loaded", scene.Focused);
    }

    [AvaloniaFact]
    public async Task A_tree_that_was_used_is_collected()
    {
        var window = Show(new Panel(), "Light", 300, 300);
        var tree = Use(window);
        for (var i = 0; i < 10 && tree.IsAlive; i++)
        {
            window.UpdateLayout();
            await Task.Delay(50);
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Assert.False(tree.IsAlive);
        window.Close();

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static WeakReference Use(Window window)
        {
            var (inner, other) = (Row("b"), new Button());
            var tree = new TreeView { Items = { Row("a", inner) } };
            window.Content = new StackPanel { Children = { tree, other } };
            window.UpdateLayout();
            tree.SelectedItem = inner;
            inner.Focus(NavigationMethod.Tab);
            ((TreeViewItem)tree.Items[0]!).IsExpanded = false;
            other.Focus();
            window.Content = new Panel();
            return new WeakReference(tree);
        }
    }
}
