using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using PlainBytes.Ui.Gallery;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class EmptyStateTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_parts_are_centred_below_each_other(string variant)
    {
        var scene = new Scene(variant);
        try
        {
            Assert.Equal(new Size(40, 40), scene.Glyph.Bounds.Size);
            Assert.Equal(Resource<Color>("LineStrong", variant), ColourOf(scene.Glyph.Foreground));
            Assert.Equal((16, FontWeight.SemiBold), (scene.Title.FontSize, scene.Title.FontWeight));
            Assert.Equal(Resource<Color>("InkMuted", variant), ColourOf(scene.Text.Foreground));
            Assert.All(scene.Empty.Children, part => Assert.Equal(scene.Empty.Bounds.Width / 2, part.Bounds.Center.X, 1.0));
            Assert.All(scene.Empty.Children.Zip(scene.Empty.Children.Skip(1)), pair => Assert.Equal(12, pair.Second.Bounds.Top - pair.First.Bounds.Bottom, 1.0));
        }
        finally
        {
            scene.Window.Close();
        }
    }

    [AvaloniaFact]
    public void A_long_sentence_wraps_and_a_long_title_has_no_limit()
    {
        var scene = new Scene("Light");
        try
        {
            Assert.InRange(scene.Text.Bounds.Width, 300, 360);
            Assert.True(scene.Text.Bounds.Height >= 40);
            scene.Title.Text = string.Join(' ', Enumerable.Repeat("workspace", 8));
            scene.Window.UpdateLayout();
            Assert.True(scene.Title.Bounds.Width > 360);
        }
        finally
        {
            scene.Window.Close();
        }
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_a_heading_and_no_glyph()
    {
        var scene = new Scene("Light");
        try
        {
            Assert.False(ControlAutomationPeer.CreatePeerForElement(scene.Glyph).IsContentElement());
            Assert.True(ControlAutomationPeer.CreatePeerForElement(scene.Title).IsContentElement());
        }
        finally
        {
            scene.Window.Close();
        }

        // The app sets the level, which depends on the page.
        var texts = Samples.Load("EmptyState").GetLogicalDescendants().OfType<TextBlock>().ToList();
        Assert.Equal([2, 0], texts.Select(text => ControlAutomationPeer.CreatePeerForElement(text).GetHeadingLevel()));
    }

    [AvaloniaFact]
    public void A_spinner_stays_a_spinner()
    {
        var spinner = new PathIcon { Classes = { "spinner", "l" } };
        var window = Show(new StackPanel { Classes = { "empty" }, Children = { spinner, new TextBlock { Text = "Loading" } } }, "Light", 400, 300);
        try
        {
            Assert.Equal(new Size(32, 32), spinner.Bounds.Size);
            Assert.Equal(Resource<Color>("Indigo"), ColourOf(spinner.Foreground));
            Assert.True(ControlAutomationPeer.CreatePeerForElement(spinner).IsContentElement());
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class Scene
    {
        public Scene(string variant)
        {
            Empty = new StackPanel { Classes = { "empty" }, Children = { Glyph, Title, Text, new Button { Content = "New run", Classes = { "primary" } } } };
            Window = Show(Empty, variant, 900, 400);
        }

        public Window Window { get; }

        public StackPanel Empty { get; }

        public PathIcon Glyph { get; } = new() { Data = Geometry.Parse("M0 0M24 24M4 4H20V20H4Z") };

        public TextBlock Title { get; } = new() { Text = "No runs in this workspace", Classes = { "title" } };

        public TextBlock Text { get; } = new() { Text = "Pick a workflow and give it a goal. Each run keeps its log and the files its steps wrote." };
    }
}
