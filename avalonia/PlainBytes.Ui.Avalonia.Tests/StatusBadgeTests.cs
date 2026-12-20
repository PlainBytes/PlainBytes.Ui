using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class StatusBadgeTests
{
    private static readonly (string State, string Colour, bool IsHollow)[] Marks =
    [
        ("ok", "SignalOk", false),
        ("fail", "SignalFail", false),
        ("wait", "SignalWait", false),
        ("interrupted", "SignalWait", true),
        ("cancelled", "InkMuted", true),
        ("pending", "InkMuted", true),
        ("unknown", "InkMuted", false),
    ];

    public static TheoryData<string, string, bool, string> MarksInBothThemes()
    {
        var data = new TheoryData<string, string, bool, string>();
        foreach (var (state, colour, isHollow) in Marks)
        foreach (var variant in new[] { "Light", "Dark" })
            data.Add(state, colour, isHollow, variant);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(MarksInBothThemes))]
    public void Every_state_has_its_mark(string state, string colour, bool isHollow, string variant)
    {
        var status = Status($"status {state}", "word");
        var bare = new Border { Classes = { "mark", state } };
        var window = Show(new StackPanel { Children = { status, bare } }, variant);
        try
        {
            var expected = Resource<Color>(colour, variant);
            Assert.Equal(expected, ColourOf(status.Foreground));
            Assert.Equal(expected, ColourOf(Word(status).GetValue(TextElement.ForegroundProperty)));
            Assert.False(Spinner(status).IsVisible);
            foreach (var mark in new[] { Mark(status), bare })
            {
                Assert.True(mark.IsVisible);
                Assert.Equal(new Size(8, 8), mark.Bounds.Size);
                Assert.Equal(new CornerRadius(2), mark.CornerRadius);
                Assert.Equal(isHollow ? Colors.Transparent : expected, ColourOf(mark.Background));
                Assert.Equal(new Thickness(isHollow ? 1.5 : 0), mark.BorderThickness);
                if (isHollow) Assert.Equal(expected, ColourOf(mark.BorderBrush));
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Running_shows_the_spinner_instead_of_a_mark(string variant)
    {
        var status = Status("status running", "running");
        var window = Show(status, variant);
        try
        {
            Assert.False(Mark(status).IsVisible);
            Assert.True(Spinner(status).IsVisible);
            Assert.Equal(new Size(16, 16), Spinner(status).Bounds.Size);
            Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(status.Foreground));
            Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(Spinner(status).Foreground));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("running", "IndigoTint")]
    [InlineData("ok", "SignalOkTint")]
    [InlineData("fail", "SignalFailTint")]
    [InlineData("wait", "SignalWaitTint")]
    [InlineData("cancelled", "SurfaceSunken")]
    public void A_chip_has_the_tint_of_its_state(string state, string fill)
    {
        foreach (var variant in new[] { "Light", "Dark" })
        {
            var (chip, plain) = (Status($"status chip {state}", "word"), Status($"status {state}", "word"));
            var window = Show(new StackPanel { Children = { chip, plain } }, variant);
            try
            {
                Assert.Equal(Resource<Color>(fill, variant), ColourOf(chip.Background));
                Assert.Null(plain.Background);
                Assert.Equal(16, chip.Bounds.Width - plain.Bounds.Width, 0.01);
                Assert.Equal(6, chip.Bounds.Height - plain.Bounds.Height, 0.01);
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void A_state_can_change()
    {
        var status = Status("status running", "running");
        var window = Show(status, "Light");
        try
        {
            status.Classes.Set("running", false);
            status.Classes.Set("ok", true);
            status.Content = "succeeded";
            window.UpdateLayout();
            Assert.True(Mark(status).IsVisible);
            Assert.False(Spinner(status).IsVisible);
            Assert.Equal(Resource<Color>("SignalOk"), ColourOf(Mark(status).Background));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("status running")]
    [InlineData("status chip running")]
    [InlineData("status ok")]
    [InlineData("status cancelled")]
    public void A_screen_reader_gets_the_word_once(string classes)
    {
        var status = Status(classes, "word");
        var window = Show(status, "Light");
        try
        {
            Assert.Equal(["Text: word"], Read(ControlAutomationPeer.CreatePeerForElement(status)));
        }
        finally
        {
            window.Close();
        }

        static IEnumerable<string> Read(AutomationPeer peer) =>
            (peer.IsContentElement() ? [$"{peer.GetAutomationControlType()}: {peer.GetName()}"] : Enumerable.Empty<string>())
            .Concat(peer.GetChildren().SelectMany(Read));
    }

    private static ContentControl Status(string classes, string word)
    {
        var status = new ContentControl { Content = word };
        status.Classes.AddRange(classes.Split(' '));
        return status;
    }

    private static Border Mark(ContentControl status) => status.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Mark");

    private static PathIcon Spinner(ContentControl status) => status.GetVisualDescendants().OfType<PathIcon>().Single();

    private static TextBlock Word(ContentControl status) => status.GetVisualDescendants().OfType<TextBlock>().Single();
}
