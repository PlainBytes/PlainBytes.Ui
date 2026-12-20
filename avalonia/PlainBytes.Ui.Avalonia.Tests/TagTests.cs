using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class TagTests
{
    [AvaloniaTheory]
    [InlineData("", "SurfaceSunken", "Ink", "Line")]
    [InlineData("indigo", "IndigoTint", "Indigo", null)]
    [InlineData("ok", "SignalOkTint", "SignalOk", null)]
    [InlineData("fail", "SignalFailTint", "SignalFail", null)]
    [InlineData("wait", "SignalWaitTint", "SignalWait", null)]
    public void The_classes_set_the_fill(string kind, string fill, string text, string? edge)
    {
        foreach (var variant in new[] { "Light", "Dark" })
        {
            var tag = Tag(kind);
            var window = Show(tag, variant);
            try
            {
                Assert.Equal(20, tag.Bounds.Height);
                Assert.Equal(new CornerRadius(4), tag.CornerRadius);
                Assert.Equal(Resource<Color>(fill, variant), ColourOf(tag.Background));
                Assert.Equal(Resource<Color>(text, variant), ColourOf(tag.Foreground));
                Assert.Equal(edge is null ? Colors.Transparent : Resource<Color>(edge, variant), ColourOf(tag.BorderBrush));
                Assert.Equal(12, tag.Bounds.Width - tag.GetVisualDescendants().OfType<TextBlock>().Single().Bounds.Width, 0.5);
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void Mono_is_for_names_from_code()
    {
        var tag = Tag("mono");
        var window = Show(tag, "Light");
        try
        {
            Assert.Equal(Resource<FontFamily>("FontMono"), tag.FontFamily);
            Assert.Equal(FontWeight.Medium, tag.FontWeight);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_the_text()
    {
        var tag = Tag("indigo");
        var window = Show(tag, "Light");
        try
        {
            Assert.Equal(["loop"], Read(ControlAutomationPeer.CreatePeerForElement(tag)));
        }
        finally
        {
            window.Close();
        }

        static IEnumerable<string> Read(AutomationPeer peer) =>
            (peer.IsContentElement() ? [peer.GetName()] : Enumerable.Empty<string>()).Concat(peer.GetChildren().SelectMany(Read));
    }

    [AvaloniaFact]
    public void A_swatch_is_a_square_in_the_colour_it_is_given()
    {
        var (plain, given) = (new Border { Classes = { "swatch" } }, new Border { Classes = { "swatch" }, Background = Brushes.Red });
        var window = Show(new StackPanel { Children = { plain, given } }, "Light");
        try
        {
            Assert.All([plain, given], swatch => Assert.Equal((new Size(8, 8), new CornerRadius(2)), (swatch.Bounds.Size, swatch.CornerRadius)));
            Assert.Equal(Resource<Color>("Cat1"), ColourOf(plain.Background));
            Assert.Equal(Colors.Red, ColourOf(given.Background));
        }
        finally
        {
            window.Close();
        }
    }

    private static ContentControl Tag(string kind)
    {
        var tag = new ContentControl { Content = "loop", Classes = { "tag" } };
        if (kind != "") tag.Classes.Add(kind);
        return tag;
    }
}
