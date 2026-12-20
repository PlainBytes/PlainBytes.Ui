using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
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

    [AvaloniaFact]
    public void A_long_sentence_wraps_beside_the_actions()
    {
        using var scene = new Scene("", width: 400);
        var line = scene.Text.Bounds.Height;
        scene.Text.Text = "The background agent exited. Runs are paused until it restarts, and their files stay where they are.";
        scene.Window.UpdateLayout();
        Assert.True(scene.Text.Bounds.Height > 1.5 * line);

        Rect InWindow(Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(scene.Window)!.Value);
        var (bar, text, action) = (InWindow(scene.Bar), InWindow(scene.Text), InWindow(scene.Action));
        Assert.Equal(400, bar.Width);
        Assert.True(text.Right <= action.Left - 12 + 0.5, $"{text} and {action}");
        Assert.Equal(12, bar.Right - action.Right, 0.5);
        Assert.True(text.Top >= bar.Top + 8 && text.Bottom <= bar.Bottom - 8 + 0.5, $"{text} in {bar}");

        // The same with the sentence as the whole content.
        scene.Bar.Content = scene.Text.Text;
        scene.Window.UpdateLayout();
        var plain = scene.Bar.Presenter!.GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.True(plain.Bounds.Height > 1.5 * line && InWindow(plain).Right <= bar.Right - 12 + 0.5);
    }

    [AvaloniaFact]
    public void Tab_reaches_the_actions_in_order_and_not_the_bar()
    {
        using var scene = new Scene("wait");
        var second = new Button { Content = "Approve" };
        ((StackPanel)scene.Action.Parent!).Children.Add(second);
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
            var actions = new StackPanel { Classes = { "actions" }, Children = { Action } };
            Bar = new HeaderedContentControl
            {
                Header = "Failed", IsVisible = isVisible, Classes = { "message" },
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { Text, actions } },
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

        public AutomationPeer Peer { get; }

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
