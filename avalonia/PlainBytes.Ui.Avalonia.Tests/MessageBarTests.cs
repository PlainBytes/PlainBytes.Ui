using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class MessageBarTests
{
    [AvaloniaTheory]
    [InlineData("", "IndigoTint", "Indigo")]
    [InlineData("ok", "SignalOkTint", "SignalOk")]
    [InlineData("wait", "SignalWaitTint", "SignalWait")]
    [InlineData("fail", "SignalFailTint", "SignalFail")]
    public void The_classes_set_the_kind(string kind, string fill, string word)
    {
        foreach (var variant in new[] { "Light", "Dark" })
        {
            using var scene = new Scene(kind, variant: variant);
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(scene.Bar.Background));
            var mark = scene.Bar.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("mark"));
            Assert.Equal(new Size(8, 8), mark.Bounds.Size);
            Assert.Equal(Resource<Color>(word, variant), ColourOf(mark.Background));
            var header = scene.Bar.HeaderPresenter!.GetVisualDescendants().OfType<TextBlock>().Single();
            Assert.Equal(Resource<Color>(word, variant), ColourOf(header.GetValue(TextElement.ForegroundProperty)));
            Assert.Equal(FontWeight.SemiBold, header.FontWeight);
            Assert.Equal(Resource<Color>("Ink", variant), ColourOf(scene.Text.Foreground));
        }
    }

    [AvaloniaFact]
    public void Content_from_a_template_is_built_once_and_stays_at_every_width()
    {
        var (built, sentence, button) = (0, new TextBlock(), new Button());
        // Without recycling, as a view locator does.
        var template = new FuncDataTemplate<string>((text, _) =>
        {
            built++;
            (sentence, button) = (new TextBlock { Text = text }, new Button { Content = "Restart agent" });
            return new WrapPanel { Children = { sentence, new StackPanel { Classes = { "actions" }, Children = { button } } } };
        });
        var bar = new HeaderedContentControl
        {
            Classes = { "message", "fail" }, Header = "Agent stopped", Content = "Runs are paused until it restarts.", ContentTemplate = template, Width = 600,
        };
        var window = new Window { Content = bar, Width = 700, Height = 300 };
        window.Show();
        try
        {
            button.Focus();
            foreach (var width in new[] { 600, 400, 300, 600 })
            {
                bar.Width = width;
                window.UpdateLayout();
                Assert.Equal(1, built);
                Assert.True(sentence.Bounds is { Width: > 0, Height: > 0 }, $"The sentence is gone at {width}.");
                Assert.True(button.IsFocused);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void It_is_said_once_when_it_appears_and_again_when_it_comes_back()
    {
        using var scene = new Scene("fail", isVisible: false);
        Assert.Empty(scene.Said());

        scene.Bar.IsVisible = true;
        Assert.Equal(["Failed: It broke."], scene.Said());

        scene.Bar.IsVisible = false;
        Assert.Empty(scene.Said());
        scene.Bar.IsVisible = true;
        Assert.Equal(["Failed: It broke."], scene.Said());
    }

    [AvaloniaFact]
    public void Showing_a_parent_is_an_appearance_too()
    {
        using var scene = new Scene("");
        scene.Said();
        scene.Parent.IsVisible = false;
        Assert.Empty(scene.Said());
        scene.Parent.IsVisible = true;
        Assert.Equal(["Failed: It broke."], scene.Said());

        scene.Parent.Children.Remove(scene.Bar);
        Assert.Empty(scene.Said());
        scene.Parent.Children.Add(scene.Bar);
        Assert.Equal(["Failed: It broke."], scene.Said());
    }

    [AvaloniaFact]
    public void A_change_of_its_text_is_said_once()
    {
        using var scene = new Scene("");
        scene.Said();

        scene.Text.Text = "It broke again.";
        Assert.Equal(["Failed: It broke again."], scene.Said());

        scene.Bar.Header = "Saved";
        scene.Text.Text = "It works.";
        Assert.Equal(["Saved: It works."], scene.Said());

        scene.Text.Text = null;
        scene.Text.Inlines!.Add(new Run("It "));
        scene.Text.Inlines.Add(new Run("works."));
        Assert.Empty(scene.Said());
        ((Run)scene.Text.Inlines[1]).Text = "broke.";
        Assert.Equal(["Saved: It broke."], scene.Said());

        scene.Bar.Content = "Plain text.";
        Assert.Equal(["Saved: Plain text."], scene.Said());
    }

    [AvaloniaFact]
    public void Nothing_is_said_while_it_is_hidden()
    {
        using var scene = new Scene("", isVisible: false);
        scene.Text.Text = "It broke again.";
        scene.Bar.Header = "Saved";
        Assert.Empty(scene.Said());
        scene.Bar.IsVisible = true;
        Assert.Equal(["Saved: It broke again."], scene.Said());
    }

    [AvaloniaFact]
    public void A_new_layout_is_not_said()
    {
        using var scene = new Scene("");
        scene.Said();
        scene.Window.Width = 320;
        scene.Window.UpdateLayout();
        scene.Action.Content = "Try again";
        Assert.Empty(scene.Said());
    }

    [AvaloniaFact]
    public void An_app_can_set_its_own_name()
    {
        using var scene = new Scene("", isVisible: false);
        AutomationProperties.SetName(scene.Bar, "The run failed");
        scene.Bar.IsVisible = true;
        Assert.Equal(["The run failed"], scene.Said());

        scene.Text.Text = "It broke again.";
        Assert.Empty(scene.Said());

        AutomationProperties.SetName(scene.Bar, "The run failed again");
        Assert.Equal(["The run failed again"], scene.Said());

        scene.Bar.ClearValue(AutomationProperties.NameProperty);
        Assert.Equal(["Failed: It broke again."], scene.Said());
    }

    [AvaloniaFact]
    public void A_name_in_a_template_wins_too()
    {
        var host = new ContentControl
        {
            Tag = "Bound name",
            Template = new FuncControlTemplate<ContentControl>((owner, _) =>
            {
                // The priority of the values in a template written in XAML.
                var (named, bound) = (Bar(), Bar());
                named.SetValue(AutomationProperties.NameProperty, "The run failed", BindingPriority.Template);
                bound.Bind(AutomationProperties.NameProperty, new TemplateBinding(Control.TagProperty) { Converter = new FuncValueConverter<object?, string?>(tag => tag as string) });
                return new StackPanel { Children = { named, bound } };
            }),
        };
        var window = Show(host, "Light", 400, 200);
        try
        {
            var bars = host.GetVisualDescendants().OfType<HeaderedContentControl>().ToList();
            var said = new List<string>();
            foreach (var bar in bars)
            {
                ControlAutomationPeer.CreatePeerForElement(bar).PropertyChanged += (_, e) =>
                {
                    if (e.Property == AutomationElementIdentifiers.NameProperty) said.Add((string)e.NewValue!);
                };
            }
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["The run failed", "Bound name"], said);

            // Without a name of the app it gets its own, and a name that comes back wins again.
            host.Tag = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Failed: It broke.", AutomationProperties.GetName(bars[1]));
            host.Tag = "Later name";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Later name", AutomationProperties.GetName(bars[1]));
            Assert.Equal(["The run failed", "Bound name", "Failed: It broke.", "Later name"], said);
        }
        finally
        {
            window.Close();
        }

        static HeaderedContentControl Bar() => new() { Classes = { "message" }, Header = "Failed", Content = "It broke." };
    }

    [AvaloniaFact]
    public void The_same_words_are_said_again_after_it_was_empty()
    {
        using var scene = new Scene("");
        scene.Bar.Header = null;
        Assert.Equal(["It broke."], scene.Said());
        scene.Text.Text = "";
        Assert.Empty(scene.Said());
        Assert.Equal("", scene.Peer.GetName());
        scene.Text.Text = "It broke.";
        Assert.Equal(["It broke."], scene.Said());
    }

    [AvaloniaTheory]
    [InlineData("", AutomationLiveSetting.Polite)]
    [InlineData("ok", AutomationLiveSetting.Polite)]
    [InlineData("wait", AutomationLiveSetting.Polite)]
    [InlineData("fail", AutomationLiveSetting.Assertive)]
    public void Only_a_failure_interrupts(string kind, AutomationLiveSetting setting)
    {
        using var scene = new Scene(kind);
        scene.Said();
        Assert.Equal(setting, scene.Peer.GetLiveSetting());
        Assert.Equal(AutomationControlType.Group, scene.Peer.GetAutomationControlType());
        Assert.Equal("Failed: It broke.", scene.Peer.GetName());
        Assert.True(scene.Peer.IsControlElement());
    }

    // The lines that the web's bar has at each width, measured in Chromium.
    [AvaloniaTheory]
    [InlineData(600, 1, "word sentence actions")]
    [InlineData(600, 2, "word sentence actions")]
    [InlineData(400, 1, "word sentence/actions")]
    [InlineData(400, 2, "word sentence/actions")]
    [InlineData(360, 1, "word/sentence/actions")]
    [InlineData(360, 2, "word/sentence/actions")]
    [InlineData(320, 1, "word/sentence/actions")]
    [InlineData(320, 2, "word/sentence/actions")]
    [InlineData(280, 1, "word/sentence/actions")]
    [InlineData(280, 2, "word/sentence/actions")]
    public void A_narrow_bar_breaks_its_lines_as_on_the_web(double width, int buttons, string lines)
    {
        using var scene = new Scene("fail", width: width);
        scene.Bar.Header = "Agent stopped";
        scene.Text.Text = "Runs are paused until it restarts.";
        scene.Action.Content = "Restart agent";
        if (buttons == 2) scene.Actions.Children.Add(new Button { Content = "Dismiss" });
        scene.Window.UpdateLayout();
        Assert.Equal(lines, scene.Lines());
        scene.AssertEverythingIsInside();
        Assert.True(scene.Text.Bounds.Width >= 224, $"The sentence is {scene.Text.Bounds.Width} wide");
        Assert.Equal(width - 12, scene.InWindow(scene.Actions).Right, 0.5);
    }

    [AvaloniaTheory]
    [InlineData(600)]
    [InlineData(400)]
    [InlineData(280)]
    public void A_long_word_and_a_long_sentence_wrap(double width)
    {
        using var scene = new Scene("", width: width);
        scene.Window.Height = 900;
        scene.Bar.Header = string.Join(' ', Enumerable.Repeat("stopped", 20));
        scene.Text.Text = string.Join(' ', Enumerable.Repeat("The agent stopped.", 20));
        scene.Window.UpdateLayout();
        scene.AssertEverythingIsInside();
        Assert.True(scene.Text.Bounds.Width >= 224 && scene.Text.Bounds.Height > 60, $"{scene.Text.Bounds}");
        Assert.True(scene.HeaderBounds.Height > 30);

        // Without a place to break, and with the sentence as the whole content.
        scene.Bar.Header = new string('h', 80);
        scene.Bar.Content = scene.Text.Text;
        scene.Window.UpdateLayout();
        var plain = scene.InWindow(scene.Bar.Presenter!.GetVisualDescendants().OfType<TextBlock>().Single());
        Assert.True(plain.Width >= 224 && plain.Height > 60 && plain.Right <= width - 12 + 0.5, $"{plain}");
        Assert.True(scene.HeaderBounds.Right <= width - 12 + 0.5 && scene.HeaderBounds.Bottom <= plain.Top);
    }

    [AvaloniaFact]
    public void The_lines_follow_the_size_of_the_window_and_the_actions()
    {
        using var scene = new Scene("", width: 600);
        var second = new Button { Content = "Dismiss the message" };
        scene.Actions.Children.Add(second);
        Assert.Equal("word sentence actions", Lines(600));
        Assert.Equal("word sentence/actions", Lines(400));
        // Less to show makes room on the line again.
        second.IsVisible = false;
        Assert.Equal("word sentence actions", Lines(400));
        second.IsVisible = true;
        Assert.Equal("word sentence/actions", Lines(400));
        Assert.Equal("word/sentence/actions", Lines(280));
        Assert.Equal("word sentence actions", Lines(600));

        string Lines(double width)
        {
            scene.Window.Width = width;
            // The window takes its new size in a job.
            Dispatcher.UIThread.RunJobs();
            scene.Window.UpdateLayout();
            scene.AssertEverythingIsInside();
            return scene.Lines();
        }
    }

    // Sizes are rounded to the pixels of the screen, which must not push the actions off the line.
    [AvaloniaTheory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    public void The_lines_are_the_same_on_a_scaled_screen(double scaling)
    {
        using var scene = new Scene("", width: 600);
        scene.Window.SetRenderScaling(scaling);
        for (var width = 480; width <= 600; width += 3)
        {
            scene.Window.Width = width;
            Dispatcher.UIThread.RunJobs();
            scene.Window.UpdateLayout();
            Assert.True(scene.Lines() == "word sentence actions", $"{scene.Lines()} at {width}");
        }
    }

    [AvaloniaFact]
    public void A_name_in_a_style_that_comes_later_wins_too()
    {
        using var scene = new Scene("");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Failed: It broke.", scene.Peer.GetName());
        scene.Window.Styles.Add(new Style(x => x.OfType<HeaderedContentControl>().Class("named")) { Setters = { new Setter(AutomationProperties.NameProperty, "From a style") } });
        scene.Bar.Classes.Add("named");
        scene.Text.Text = "It broke again.";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("From a style", scene.Peer.GetName());
    }

    [AvaloniaFact]
    public void A_bar_in_a_container_that_fits_its_content_is_one_line()
    {
        using var scene = new Scene("", width: 600);
        scene.Parent.Orientation = Orientation.Horizontal;
        scene.Window.UpdateLayout();
        Assert.Equal("word sentence actions", scene.Lines());
        Assert.True(scene.Text.Bounds.Width > 0);
        scene.AssertEverythingIsInside();
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_the_sentence_before_the_actions()
    {
        foreach (var width in new[] { 600, 280 })
        {
            using var scene = new Scene("", width: width);
            Assert.Equal(["Failed", "It broke.", "Restart"], Read(scene.Peer).Distinct());
        }

        static IEnumerable<string> Read(AutomationPeer peer) =>
            peer.GetChildren().SelectMany(child => (child.IsContentElement() ? [child.GetName()] : Enumerable.Empty<string>()).Concat(Read(child)));
    }

    [AvaloniaFact]
    public void Tab_reaches_the_actions_in_order_and_not_the_bar()
    {
        using var scene = new Scene("wait");
        var second = new Button { Content = "Approve" };
        scene.Actions.Children.Add(second);
        scene.Window.UpdateLayout();
        scene.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        Assert.True(scene.Action.IsFocused);
        scene.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        Assert.True(second.IsFocused);
        Assert.Equal(8, second.Bounds.Left - scene.Action.Bounds.Right, 0.5);
    }

    /// <summary>A bar with a sentence and an action, and what a screen reader is told to say.</summary>
    private sealed class Scene : IDisposable
    {
        private readonly List<string> _said = [];

        public Scene(string kind, bool isVisible = true, string variant = "Light", double width = 600)
        {
            Actions.Children.Add(Action);
            Bar = new HeaderedContentControl
            {
                Header = "Failed", IsVisible = isVisible, Classes = { "message" },
                Content = new WrapPanel { Children = { Text, Actions } },
            };
            if (kind != "") Bar.Classes.Add(kind);
            Peer = ControlAutomationPeer.CreatePeerForElement(Bar);
            Peer.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty) _said.Add((string)e.NewValue!);
            };
            Parent = new StackPanel { Children = { Bar } };
            Window = Show(Parent, variant, width, 200);
            Window.UpdateLayout();
        }

        public Window Window { get; }

        public StackPanel Parent { get; }

        public HeaderedContentControl Bar { get; }

        public TextBlock Text { get; } = new() { Text = "It broke." };

        public Button Action { get; } = new() { Content = "Restart" };

        public StackPanel Actions { get; } = new() { Classes = { "actions" } };

        public AutomationPeer Peer { get; }

        public Rect HeaderBounds => InWindow(Bar.HeaderPresenter!);

        public Rect InWindow(Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(Window)!.Value);

        /// <summary>The parts of each line, as "word sentence/actions".</summary>
        public string Lines()
        {
            var lines = new List<(Rect Bounds, string Parts)>();
            foreach (var (name, part) in new (string, Visual)[] { ("word", Bar.HeaderPresenter!), ("sentence", Text), ("actions", Actions) })
            {
                var bounds = InWindow(part);
                if (lines.Count > 0 && bounds.Top < lines[^1].Bounds.Bottom && bounds.Left >= lines[^1].Bounds.Right) lines[^1] = (lines[^1].Bounds.Union(bounds), $"{lines[^1].Parts} {name}");
                else lines.Add((bounds, name));
            }
            return string.Join('/', lines.Select(line => line.Parts));
        }

        public void AssertEverythingIsInside()
        {
            var inside = InWindow(Bar).Deflate(new Thickness(12, 8)).Inflate(0.5);
            var parts = new[] { HeaderBounds, InWindow(Text), InWindow(Actions) };
            Assert.All(parts, part => Assert.True(part.Width > 0 && inside.Contains(part), $"{part} in {inside}"));
            if (Lines().StartsWith("word sentence")) Assert.Equal(parts[1].Center.Y, parts[0].Center.Y, 1.0);
            Assert.All(parts.Zip(parts.Skip(1)), pair => Assert.False(pair.First.Deflate(0.5).Intersects(pair.Second.Deflate(0.5)), $"{pair.First} over {pair.Second}"));
        }

        /// <summary>What was said since the last time.</summary>
        public List<string> Said()
        {
            Dispatcher.UIThread.RunJobs();
            List<string> said = [.. _said];
            _said.Clear();
            return said;
        }

        public void Dispose() => Window.Close();
    }
}
