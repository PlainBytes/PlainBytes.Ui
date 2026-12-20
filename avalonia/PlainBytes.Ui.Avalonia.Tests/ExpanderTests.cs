using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;
using Path = Avalonia.Controls.Shapes.Path;

namespace PlainBytes.Ui.Tests;

public class ExpanderTests
{
    // The side of the head the content opens to, and where the chevron points when closed and open.
    [AvaloniaTheory]
    [InlineData(ExpandDirection.Down, false, "down", "right")]
    [InlineData(ExpandDirection.Up, false, "up", "right")]
    [InlineData(ExpandDirection.Left, false, "left", "down")]
    [InlineData(ExpandDirection.Right, false, "right", "down")]
    [InlineData(ExpandDirection.Down, true, "down", "left")]
    [InlineData(ExpandDirection.Up, true, "up", "left")]
    [InlineData(ExpandDirection.Left, true, "right", "down")]
    [InlineData(ExpandDirection.Right, true, "left", "down")]
    public void Each_direction_opens_to_where_the_chevron_then_points(ExpandDirection direction, bool isRightToLeft, string open, string closed)
    {
        foreach (var variant in new[] { "Light", "Dark" })
        {
            var expander = new Expander { Header = "Title", Content = "Body", ExpandDirection = direction, VerticalAlignment = VerticalAlignment.Center };
            using var scene = new Scene(new Panel { Children = { expander } }, variant);
            scene.Window.FlowDirection = isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            scene.Settle();
            Assert.Equal(closed, scene.Points());
            Assert.False(scene.Body.IsVisible);
            expander.IsExpanded = true;
            scene.Settle();
            Assert.Equal(open, scene.Points());
            var (head, body) = (scene.Area(scene.Head), scene.Area(scene.Body));
            Assert.True(open switch
            {
                "down" => body.Y >= head.Bottom,
                "up" => body.Bottom <= head.Y,
                "left" => body.Right <= head.X,
                _ => body.X >= head.Right,
            }, $"{direction}: head {head}, body {body}");
            expander.IsExpanded = false;
            scene.Settle();
            Assert.Equal(closed, scene.Points());
        }
    }

    [AvaloniaFact]
    public void The_head_is_the_one_tab_stop_with_the_name_and_the_state()
    {
        var expander = new Expander { Header = "Title", Content = "Body" };
        using var scene = new Scene(new StackPanel { Children = { expander, new Button() } });
        scene.Press(PhysicalKey.Tab);
        Assert.True(scene.Head.IsFocused);
        var (head, whole) = (ControlAutomationPeer.CreatePeerForElement(scene.Head), ControlAutomationPeer.CreatePeerForElement(expander));
        Assert.Equal("Title", head.GetName());
        AutomationProperties.SetName(expander, "Title, 2 changed");
        Assert.Equal(("Title, 2 changed", "Title, 2 changed"), (head.GetName(), whole.GetName()));
        var state = Assert.IsAssignableFrom<IExpandCollapseProvider>(whole);
        Assert.Equal(ExpandCollapseState.Collapsed, state.ExpandCollapseState);
        scene.Press(PhysicalKey.Space);
        Assert.Equal((ExpandCollapseState.Expanded, ToggleState.On), (state.ExpandCollapseState, Assert.IsAssignableFrom<IToggleProvider>(head).ToggleState));
        Assert.True(scene.Body.IsVisible);
        scene.Press(PhysicalKey.Enter);
        Assert.False(expander.IsExpanded);
        state.Expand();
        scene.Settle();
        Assert.True(scene.Body.IsVisible);
        Assert.True(scene.Head.IsFocused);
        scene.Press(PhysicalKey.Tab);
        Assert.False(expander.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Closing_takes_the_controls_in_the_content_out_of_the_tab_order()
    {
        var box = new TextBox();
        var expander = new Expander { Header = "Title", Content = box, IsExpanded = true };
        var after = new Button();
        using var scene = new Scene(new StackPanel { Children = { expander, after } });
        scene.Press(PhysicalKey.Tab);
        scene.Press(PhysicalKey.Tab);
        Assert.True(box.IsFocused);
        expander.IsExpanded = false;
        scene.Settle();
        Assert.False(box.IsFocused);
        scene.Head.Focus();
        scene.Press(PhysicalKey.Tab);
        Assert.True(after.IsFocused);
    }

    [AvaloniaFact]
    public void The_head_stays_in_place_when_it_opens()
    {
        var expander = new Expander { Header = "Title", Content = "Body" };
        using var scene = new Scene(new StackPanel { Children = { expander } });
        var (head, chevron) = (scene.Area(scene.Head), scene.Area(scene.Chevron));
        Assert.Equal(32, head.Height);
        Assert.Equal(scene.Window.Width, head.Width);
        expander.IsExpanded = true;
        scene.Settle();
        Assert.Equal((head, chevron), (scene.Area(scene.Head), scene.Area(scene.Chevron)));
        // The content is in line with the title.
        Assert.Equal(scene.TextOf("Title").X, scene.TextOf("Body").X);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_colours_follow_the_state(string variant)
    {
        var expander = new Expander { Header = "Title", Content = "Body", IsExpanded = true };
        using var scene = new Scene(new StackPanel { Children = { expander } }, variant);
        var title = scene.Head.GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.Equal(Resource<Color>("Ink", variant), ColourOf(title.Foreground));
        scene.Window.MouseMove(scene.Area(scene.Head).Center);
        Assert.Equal(Resource<Color>("SurfaceHover", variant), ColourOf(scene.Head.Background));
        scene.Window.MouseMove(new Point(5, 190));
        Assert.Equal(Colors.Transparent, ColourOf(scene.Head.Background));
        expander.IsEnabled = false;
        Assert.Equal(Resource<Color>("InkMuted", variant), ColourOf(title.Foreground));
        var opened = expander.IsExpanded;
        scene.Click();
        Assert.Equal(opened, expander.IsExpanded);
    }

    [AvaloniaFact]
    public void A_long_title_and_content_wrap()
    {
        var expander = new Expander { Header = string.Join(' ', Enumerable.Repeat("title", 30)), Content = string.Join(' ', Enumerable.Repeat("body", 60)), IsExpanded = true, Width = 200 };
        using var scene = new Scene(new StackPanel { Children = { expander } });
        Assert.True(scene.Head.Bounds.Height > 60);
        Assert.All(expander.GetVisualDescendants().OfType<TextBlock>(), text => Assert.True(text.TextLayout.WidthIncludingTrailingWhitespace <= text.Bounds.Width + 0.5 && text.TextLayout.Height <= text.Bounds.Height + 0.5));
        Assert.Equal(scene.Area(scene.Head).Center.Y, scene.Area(scene.Chevron).Center.Y, 0.5);
    }

    [AvaloniaFact]
    public void What_the_app_sets_wins()
    {
        var expander = new Expander
        {
            Header = "Title", Content = "Body", IsExpanded = true, Padding = new Thickness(3), Foreground = Brushes.Red, Background = Brushes.Blue,
            BorderBrush = Brushes.Green, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left, ExpandDirection = ExpandDirection.Right,
        };
        using var scene = new Scene(new StackPanel { Children = { expander } });
        Assert.Equal(new Thickness(3), scene.Body.Padding);
        Assert.All(expander.GetVisualDescendants().OfType<TextBlock>(), text => Assert.Equal(Colors.Red, ColourOf(text.Foreground)));
        var frame = (Border)expander.GetVisualChildren().Single();
        Assert.Equal((Colors.Blue, Colors.Green, new Thickness(1)), (ColourOf(frame.Background), ColourOf(frame.BorderBrush), frame.BorderThickness));
        Assert.True(expander.Bounds.Width < 200);
    }

    [AvaloniaFact]
    public void A_bound_state_goes_both_ways_and_the_app_can_refuse()
    {
        var model = new CheckBox();
        var expander = new Expander { Header = "Title", Content = "Body" };
        expander.Bind(Expander.IsExpandedProperty, new Binding("IsChecked") { Source = model, Mode = BindingMode.TwoWay });
        using var scene = new Scene(new StackPanel { Children = { expander } });
        model.IsChecked = true;
        scene.Settle();
        Assert.True(scene.Body.IsVisible);
        scene.Click();
        Assert.False(model.IsChecked);

        expander.Expanding += (_, e) => e.Cancel = true;
        scene.Click();
        Assert.False(expander.IsExpanded);
        Assert.False(scene.Body.IsVisible);
        Assert.Equal("right", scene.Points());
    }

    [AvaloniaFact]
    public async Task A_transition_of_the_app_runs_both_ways()
    {
        var transition = new Recorder();
        var expander = new Expander { Header = "Title", Content = "Body", ContentTransition = transition };
        using var scene = new Scene(new StackPanel { Children = { expander } });
        expander.IsExpanded = true;
        await Task.Yield();
        expander.IsExpanded = false;
        await Task.Yield();
        Assert.Equal(new (Visual?, Visual?)[] { (null, scene.Body), (scene.Body, null) }, transition.Runs);

        // Without one, it opens at once.
        expander.ContentTransition = null;
        expander.IsExpanded = true;
        scene.Window.UpdateLayout();
        Assert.True(scene.Body.Bounds.Height > 0);
    }

    [AvaloniaFact]
    public void Expanders_in_a_template_and_shown_again_keep_their_state()
    {
        var list = new ItemsControl
        {
            ItemsSource = new[] { "a", "b" },
            ItemTemplate = new FuncDataTemplate<string>((text, _) => new Expander { Header = text, Content = new TextBlock { Text = text }, IsExpanded = text == "b" }),
        };
        using var scene = new Scene(list);
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal([false, true], list.GetVisualDescendants().OfType<ToggleButton>().Select(head => head.IsChecked == true));
            Assert.Equal([false, true], list.GetVisualDescendants().OfType<ContentPresenter>().Where(body => body.TemplatedParent is Expander).Select(body => body.IsVisible));
            scene.Window.Content = null;
            scene.Window.Content = list;
            scene.Settle();
        }
    }

    [AvaloniaFact]
    public void A_count_in_the_title_is_muted_and_at_the_right()
    {
        var facts = new TextBlock { Classes = { "facts" }, Text = "2 changed", [Grid.ColumnProperty] = 1 };
        var expander = new Expander { Header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { new TextBlock { Text = "Title" }, facts } }, Content = "Body" };
        using var scene = new Scene(new StackPanel { Children = { expander } });
        Assert.Equal(Resource<Color>("InkMuted"), ColourOf(facts.Foreground));
        Assert.Equal((12, FontWeight.Normal), (facts.FontSize, facts.FontWeight));
        Assert.Equal(scene.Area(scene.Head).Right - 8, scene.Area(facts).Right, 0.5);
        Assert.Equal("Title", ControlAutomationPeer.CreatePeerForElement(scene.Head).GetName());
    }

    private sealed class Recorder : IPageTransition
    {
        public List<(Visual?, Visual?)> Runs { get; } = [];

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            Runs.Add((from, to));
            return Task.CompletedTask;
        }
    }

    private sealed class Scene : IDisposable
    {
        public Scene(Control content, string variant = "Light")
        {
            Window = Show(content, variant, 400, 200);
            Settle();
        }

        public Window Window { get; }

        public Expander Expander => Window.GetVisualDescendants().OfType<Expander>().First();

        public ToggleButton Head => Expander.GetVisualDescendants().OfType<ToggleButton>().First();

        public ContentPresenter Body => Expander.GetVisualDescendants().OfType<ContentPresenter>().Single(body => body.TemplatedParent == Expander);

        public Path Chevron => Head.GetVisualDescendants().OfType<Path>().Single();

        public void Settle()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
        }

        public Rect Area(Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(Window)!.Value);

        public Rect TextOf(string text) => Area(Expander.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text));

        /// <summary>Where the chevron points on the screen: the side of its drawing with the most paint in the middle.</summary>
        public string Points()
        {
            var to = Chevron.TransformToVisual(Window)!.Value;
            var shape = Chevron.Data!;
            var area = shape.Bounds;
            var isWide = area.Width > area.Height;
            // The tip is the one edge of the drawing that has paint in its middle.
            var tips = isWide
                ? new[] { area.Center.WithY(area.Y + 0.5), area.Center.WithY(area.Bottom - 0.5) }
                : [area.Center.WithX(area.X + 0.5), area.Center.WithX(area.Right - 0.5)];
            var tip = Assert.Single(tips, shape.FillContains);
            var way = tip.Transform(to) - area.Center.Transform(to);
            return isWide ? way.Y > 0 ? "down" : "up" : way.X > 0 ? "right" : "left";
        }

        public void Click()
        {
            var at = Area(Head).Center;
            Window.MouseDown(at, MouseButton.Left);
            Window.MouseUp(at, MouseButton.Left);
            Settle();
        }

        public void Press(PhysicalKey key)
        {
            Window.KeyPressQwerty(key, RawInputModifiers.None);
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Settle();
        }

        public void Dispose() => Window.Close();
    }
}
