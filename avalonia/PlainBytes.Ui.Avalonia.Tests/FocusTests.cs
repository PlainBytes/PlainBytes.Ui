using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

/// <summary>The focus ring keeps its distance around the corners of whatever control it is on, as a browser's outline does.</summary>
public class FocusTests
{
    public static TheoryData<string, string> Corners => new()
    {
        { "4", "8" },
        { "6", "10" },
        { "8", "12" },
        // Square stays square.
        { "0", "0" },
        { "8,0,4,0", "12,0,8,0" },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Corners))]
    public void The_ring_follows_the_corners_of_the_control(string control, string ring) =>
        WithRing(
            new Button { Content = "Save", CornerRadius = CornerRadius.Parse(control) },
            (_, border) => Assert.Equal(CornerRadius.Parse(ring), border.CornerRadius));

    [AvaloniaFact]
    public void The_ring_takes_its_distance_from_the_tokens() =>
        WithRing(new Button { CornerRadius = new CornerRadius(5) }, (_, border) =>
            Assert.Equal(new CornerRadius(5 + Resource<double>("FocusOffset") + Resource<double>("FocusWidth")), border.CornerRadius));

    [AvaloniaFact]
    public void The_ring_follows_a_radius_that_changes() =>
        WithRing(new Button { CornerRadius = new CornerRadius(4) }, (control, border) =>
        {
            ((Button)control).CornerRadius = new CornerRadius(8);
            Assert.Equal(new CornerRadius(12), border.CornerRadius);
        });

    [AvaloniaFact]
    public void The_ring_is_square_around_a_control_without_corners() =>
        WithRing(new Panel { Focusable = true, Background = Brushes.Transparent }, (_, border) => Assert.Equal(default, border.CornerRadius));

    [AvaloniaFact]
    public void The_ring_follows_the_corners_of_a_control_without_a_template() =>
        WithRing(new Border { Focusable = true, CornerRadius = new CornerRadius(4) }, (_, border) => Assert.Equal(new CornerRadius(8), border.CornerRadius));

    // The pixel in the corner of the ring is drawn only when it is square.
    [AvaloniaTheory]
    [InlineData(0, true)]
    [InlineData(8, false)]
    public void The_corner_is_drawn_round_or_square(double radius, bool square) =>
        WithRing(new Button { CornerRadius = new CornerRadius(radius) }, (control, _) =>
        {
            var window = (Window)TopLevel.GetTopLevel(control)!;
            // The ring joins the scene one frame after the focus change.
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;
            var corner = control.TranslatePoint(default, window)!.Value - new Point(4, 4);
            Assert.Equal(square, Pixel(frame, corner) == Resource<Color>("Indigo"));
        });

    private static void WithRing(Control control, Action<Control, Border> check)
    {
        (control.Width, control.Height) = (80, 32);
        (control.HorizontalAlignment, control.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var window = Show(control, "Light");
        try
        {
            control.Focus(NavigationMethod.Tab);
            window.UpdateLayout();
            check(control, Assert.Single(AdornerLayer.GetAdornerLayer(control)!.GetVisualDescendants().OfType<Border>()));
        }
        finally
        {
            window.Close();
        }
    }
}
