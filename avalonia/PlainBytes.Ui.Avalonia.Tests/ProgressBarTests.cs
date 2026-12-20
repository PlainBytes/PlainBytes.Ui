using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class ProgressBarTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void It_fills_its_container_and_shows_the_part_that_is_done(string variant)
    {
        using var scene = new Scene(new ProgressBar { Value = 62 }, variant);
        Assert.Equal(new Size(200, 8), scene.Bar.Bounds.Size);
        Assert.Equal(new Size(200, 8), scene.Track.Bounds.Size);
        Assert.Equal(new Rect(0, 0, 124, 8), scene.Indicator.Bounds);
        Assert.Equal(new CornerRadius(2), scene.Track.CornerRadius);
        Assert.Equal(Resource<Color>("Line", variant), ColourOf(scene.Track.Background));
        Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(scene.Indicator.Background));
        Assert.False(scene.Text.IsVisible);
    }

    [AvaloniaTheory]
    [InlineData("stack")]
    [InlineData("column")]
    [InlineData("centred")]
    public void It_shows_in_a_container_that_fits_its_content(string place)
    {
        var bar = new ProgressBar { Value = 50 };
        Control content = place switch
        {
            "stack" => new StackPanel { Orientation = Orientation.Horizontal, Children = { bar } },
            "column" => new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { bar } },
            _ => new Panel { Children = { bar } },
        };
        if (place == "centred") bar.HorizontalAlignment = HorizontalAlignment.Center;
        var window = Show(content, "Light", 600);
        try
        {
            Assert.Equal(new Size(200, 8), bar.Bounds.Size);
            bar.MinWidth = 80;
            window.UpdateLayout();
            Assert.Equal(new Size(80, 8), bar.Bounds.Size);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(20, 60, 20, 0, "0%")]
    [InlineData(20, 60, 30, 0.25, "25%")]
    [InlineData(20, 60, 60, 1, "100%")]
    public void The_minimum_and_maximum_set_the_range(double minimum, double maximum, double value, double part, string text)
    {
        using var scene = new Scene(new ProgressBar { Minimum = minimum, Maximum = maximum, Value = value, ShowProgressText = true });
        Assert.Equal(scene.Track.Bounds.Width * part, scene.Indicator.Bounds.Width, 1.0);
        Assert.Equal(text, scene.Text.Text);
    }

    [AvaloniaFact]
    public void The_text_stands_beside_the_bar()
    {
        using var scene = new Scene(new ProgressBar { Value = 50, ShowProgressText = true });
        Assert.True(scene.Text.IsVisible);
        Assert.Equal("50%", scene.Text.Text);
        Assert.Equal(12, scene.Text.Bounds.Left - scene.Track.Bounds.Right, 0.5);
        Assert.Equal(8, scene.Track.Bounds.Height);
        Assert.Equal(Resource<FontFamily>("FontMono"), scene.Text.FontFamily);

        scene.Bar.ProgressTextFormat = "{0} of {3}";
        Assert.Equal("50 of 100", scene.Text.Text);
    }

    [AvaloniaFact]
    public void An_unknown_amount_is_an_empty_track()
    {
        using var scene = new Scene(new ProgressBar { Value = 50, ShowProgressText = true, IsIndeterminate = true });
        Assert.False(scene.Indicator.IsVisible);
        Assert.False(scene.Text.IsVisible);
        Assert.Equal(new Size(200, 8), scene.Track.Bounds.Size);

        scene.Bar.IsIndeterminate = false;
        scene.Window.UpdateLayout();
        Assert.True(scene.Indicator.IsVisible && scene.Text.IsVisible);
        Assert.Equal(scene.Track.Bounds.Width / 2, scene.Indicator.Bounds.Width, 1.0);
    }

    [AvaloniaFact]
    public void A_vertical_bar_fills_from_the_bottom_with_the_text_below()
    {
        using var scene = new Scene(new ProgressBar { Value = 25, ShowProgressText = true, Orientation = Orientation.Vertical });
        Assert.Equal(8, scene.Track.Bounds.Width);
        Assert.Equal(scene.Track.Bounds.Height / 4, scene.Indicator.Bounds.Height, 1.0);
        Assert.Equal(scene.Track.Bounds.Height, scene.Indicator.Bounds.Bottom, 1.0);
        Assert.True(scene.Text.Bounds.Top >= scene.Track.Bounds.Bottom);
        Assert.Equal(100, scene.Bar.Bounds.Height);
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_the_value_once()
    {
        using var scene = new Scene(new ProgressBar { Value = 62, ShowProgressText = true });
        var peer = ControlAutomationPeer.CreatePeerForElement(scene.Bar);
        Assert.Equal(AutomationControlType.ProgressBar, peer.GetAutomationControlType());
        Assert.Equal(62, peer.GetProvider<IRangeValueProvider>()!.Value);
        Assert.DoesNotContain(peer.GetChildren(), child => child.IsContentElement());
    }

    private sealed class Scene : IDisposable
    {
        public Scene(ProgressBar bar, string variant = "Light")
        {
            Bar = bar;
            Window = Show(bar, variant);
            Window.UpdateLayout();
        }

        public Window Window { get; }

        public ProgressBar Bar { get; }

        public Border Track => Part<Border>("Track");

        public Border Indicator => Part<Border>("PART_Indicator");

        public TextBlock Text => Part<TextBlock>("ValueText");

        public void Dispose() => Window.Close();

        private T Part<T>(string name) where T : Control => Bar.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);
    }
}
