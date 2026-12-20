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

public class SliderTests
{
    [AvaloniaFact]
    public void The_keys_move_the_slider()
    {
        var slider = new Slider { Maximum = 100, Value = 40, SmallChange = 1, LargeChange = 10 };
        WithWindow(slider, window =>
        {
            slider.Focus(NavigationMethod.Tab);
            foreach (var (key, expected) in new[]
                     {
                         (PhysicalKey.ArrowRight, 41), (PhysicalKey.ArrowLeft, 40), (PhysicalKey.ArrowUp, 41), (PhysicalKey.ArrowDown, 40),
                         (PhysicalKey.PageUp, 50), (PhysicalKey.PageDown, 40), (PhysicalKey.End, 100), (PhysicalKey.Home, 0),
                     })
            {
                window.KeyPressQwerty(key, RawInputModifiers.None);
                Assert.Equal(expected, slider.Value);
            }
        });
    }

    public static TheoryData<string, Orientation, bool> Kinds()
    {
        var data = new TheoryData<string, Orientation, bool>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
        foreach (var reversed in new[] { false, true })
            data.Add(variant, orientation, reversed);
        return data;
    }

    // By pixels: along the middle the colour changes from the filled part to the track at the middle of the thumb.
    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void The_track_is_filled_up_to_the_thumb(string variant, Orientation orientation, bool reversed)
    {
        var slider = new Slider { Maximum = 100, Value = 25, Orientation = orientation, IsDirectionReversed = reversed };
        var flat = orientation == Orientation.Horizontal;
        if (flat) slider.Width = 112;
        else slider.Height = 112;
        WithWindow(slider, window =>
        {
            Assert.Equal(flat ? new Size(112, 24) : new Size(24, 112), slider.Bounds.Size);
            var (indigo, track) = (Resource<Color>("Indigo", variant), Resource<Color>("LineStrong", variant));
            // From the end where the values start: at the left, or at the bottom of a vertical slider.
            Assert.Equal([indigo, indigo, track, track], Colours(1, 20, 45, 110));
            Assert.Equal(flat ? new Size(12, 20) : new Size(20, 12), Thumb(slider).Bounds.Size);
            Assert.Equal(31, FromStart(Thumb(slider).TranslatePoint(new Rect(Thumb(slider).Bounds.Size).Center, slider)!.Value));

            slider.IsEnabled = false;
            Assert.Equal([track, track, Resource<Color>("Line", variant)], Colours(1, 31, 110));

            double FromStart(Point at) => (flat, reversed) switch
            {
                (true, false) => at.X,
                (true, true) => 112 - at.X,
                (false, false) => 112 - at.Y,
                (false, true) => at.Y,
            };

            List<Color> Colours(params double[] places)
            {
                window.CaptureRenderedFrame()?.Dispose();
                using var frame = window.CaptureRenderedFrame()!;
                return [.. places.Select(place => flat != reversed ? place : 111 - place).Select(along =>
                    Pixel(frame, slider.TranslatePoint(flat ? new Point(along, 12) : new Point(12, along), window)!.Value))];
            }
        }, variant);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_thumb_darkens_at_hover_and_can_be_dragged(string variant)
    {
        var slider = new Slider { Maximum = 100, Value = 50, Width = 112 };
        WithWindow(slider, window =>
        {
            var at = slider.TranslatePoint(new Point(56, 12), window)!.Value;
            window.MouseMove(at);
            Assert.Equal(Resource<Color>("SliderThumbHover", variant), ColourOf(Thumb(slider).Background));
            window.MouseDown(at, MouseButton.Left);
            window.MouseMove(at + new Point(20, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(at + new Point(20, 0), MouseButton.Left);
            Assert.Equal(70, slider.Value, 1d);
            window.MouseMove(default);
            Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(Thumb(slider).Background));
        }, variant);
    }

    [AvaloniaTheory]
    [InlineData(TickPlacement.None, false, false)]
    [InlineData(TickPlacement.TopLeft, true, false)]
    [InlineData(TickPlacement.BottomRight, false, true)]
    [InlineData(TickPlacement.Outside, true, true)]
    public void Ticks_stand_where_they_are_asked_for(TickPlacement placement, bool before, bool after)
    {
        foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
        {
            var slider = new Slider { Maximum = 100, TickFrequency = 25, TickPlacement = placement, Orientation = orientation, Width = 112, Height = 112 };
            WithWindow(slider, _ =>
            {
                var bars = slider.GetVisualDescendants().OfType<TickBar>().ToDictionary(bar => bar.Name!);
                Assert.Equal((before, after), (bars["Before"].IsVisible, bars["After"].IsVisible));
                Assert.All(bars.Values, bar => Assert.Equal(Resource<Color>("LineStrong"), ColourOf(bar.Fill)));
            });
        }
    }

    private static Thumb Thumb(Slider slider) => slider.GetVisualDescendants().OfType<Thumb>().Single();

    private static void WithWindow(Control content, Action<Window> check, string variant = "Light")
    {
        content.HorizontalAlignment = HorizontalAlignment.Left;
        content.VerticalAlignment = VerticalAlignment.Top;
        var window = Show(new Border { Padding = new Thickness(24), Child = content }, variant, 200, 200);
        try
        {
            check(window);
        }
        finally
        {
            window.Close();
        }
    }
}
