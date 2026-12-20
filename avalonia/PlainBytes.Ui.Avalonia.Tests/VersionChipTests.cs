using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class VersionChipTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Only_the_latest_version_says_so(string variant)
    {
        var (latest, older) = (Version("latest"), Version());
        var window = Show(new StackPanel { Children = { latest, older } }, variant);
        try
        {
            Assert.Equal(["1.2.0", "Latest"], Texts(latest).Select(text => text.Text));
            Assert.Equal(["1.2.0"], Texts(older).Select(text => text.Text));
            Assert.All([latest, older], version => Assert.Equal(23, version.Bounds.Height));
            Assert.Equal(Resource<Color>("Magenta", variant), ColourOf(Texts(latest)[1].Foreground));
            Assert.Equal(Resource<Color>("Ink", variant), ColourOf(Texts(latest)[0].Foreground));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void An_app_can_translate_the_word()
    {
        var latest = Version("latest");
        var window = Show(latest, "Light");
        try
        {
            window.Resources["VersionChipLatest"] = "Neueste";
            Assert.Equal("Neueste", Texts(latest)[1].Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_the_version_and_the_word()
    {
        var (latest, older) = (Version("latest"), Version());
        var window = Show(new StackPanel { Children = { latest, older } }, "Light");
        try
        {
            Assert.Equal(["1.2.0", "Latest"], Read(ControlAutomationPeer.CreatePeerForElement(latest)));
            Assert.Equal(["1.2.0"], Read(ControlAutomationPeer.CreatePeerForElement(older)));
        }
        finally
        {
            window.Close();
        }

        static IEnumerable<string> Read(AutomationPeer peer) =>
            (peer.IsContentElement() ? [peer.GetName()] : Enumerable.Empty<string>()).Concat(peer.GetChildren().SelectMany(Read));
    }

    private static ContentControl Version(params string[] classes)
    {
        var version = new ContentControl { Content = "1.2.0", Classes = { "version" } };
        version.Classes.AddRange(classes);
        return version;
    }

    private static List<TextBlock> Texts(Control version) => [.. version.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible)];
}
