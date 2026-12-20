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

public class CheckTests
{
    public static TheoryData<string, bool?, bool> Looks()
    {
        var data = new TheoryData<string, bool?, bool>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var value in new bool?[] { false, true, null })
        foreach (var enabled in new[] { true, false })
            data.Add(variant, value, enabled);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void A_checkbox_shows_its_three_states(string variant, bool? value, bool enabled)
    {
        var check = new CheckBox { Content = "Keep the branch", IsThreeState = true, IsChecked = value, IsEnabled = enabled };
        WithWindow(check, _ =>
        {
            var box = Part<Border>(check, "Box");
            var (tick, bar) = (Part<Avalonia.Controls.Shapes.Path>(check, "Tick"), Part<Border>(check, "Bar"));
            Assert.Equal((value == true, value is null), (tick.IsVisible, bar.IsVisible));
            var (fill, edge, mark, text) = (enabled, value) switch
            {
                (false, _) => ("SurfaceSunken", "Line", "InkMuted", "InkMuted"),
                (_, false) => ("Surface", "LineStrong", "OnIndigo", "Ink"),
                _ => ("Indigo", "Indigo", "OnIndigo", "Ink"),
            };
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(box.Background));
            Assert.Equal(Resource<Color>(edge, variant), ColourOf(box.BorderBrush));
            Assert.Equal(Resource<Color>(mark, variant), ColourOf(tick.Fill));
            Assert.Equal(Resource<Color>(mark, variant), ColourOf(bar.Background));
            Assert.Equal(Resource<Color>(text, variant), ColourOf(check.Foreground));
            Assert.Equal(new Size(Resource<double>("IconS"), Resource<double>("IconS")), box.Bounds.Size);
        }, variant);
    }

    // By pixels. In right-to-left the mark's box moves to the other side, but the mark itself isn't turned round.
    public static TheoryData<string, Func<Control>> Marks() => new()
    {
        { "Tick", () => new CheckBox { IsChecked = true } },
        { "Bar", () => new CheckBox { IsThreeState = true, IsChecked = null } },
        { "Mark", () => new RadioButton { IsChecked = true } },
        { "Chevron", () => new ComboBox { Width = 100 } },
        { "Up", () => new NumericUpDown { Width = 100 } },
        { "Down", () => new NumericUpDown { Width = 100 } },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Marks), DisableDiscoveryEnumeration = true)]
    public void A_mark_looks_the_same_in_right_to_left(string name, Func<Control> make)
    {
        var (left, right) = (Shot(FlowDirection.LeftToRight), Shot(FlowDirection.RightToLeft));
        Assert.True(left.Distinct().Count() > 1);
        Assert.All(left.Zip(right), pair => Assert.True(
            Math.Abs(pair.First.R - pair.Second.R) + Math.Abs(pair.First.G - pair.Second.G) + Math.Abs(pair.First.B - pair.Second.B) < 12, $"{pair}"));

        List<Color> Shot(FlowDirection direction)
        {
            var control = make();
            control.FlowDirection = direction;
            var colours = new List<Color>();
            WithWindow(control, window =>
            {
                window.CaptureRenderedFrame()?.Dispose();
                using var frame = window.CaptureRenderedFrame()!;
                var mark = control.GetVisualDescendants().OfType<Control>().Single(part => part.Name == name);
                var middle = mark.TranslatePoint(new Rect(mark.Bounds.Size).Center, window)!.Value;
                for (var y = -6; y < 6; y++)
                for (var x = -6; x < 6; x++) colours.Add(Pixel(frame, new Point(middle.X + x, middle.Y + y)));
            });
            return colours;
        }
    }

    [AvaloniaTheory]
    [InlineData(FlowDirection.LeftToRight, false, 3)]
    [InlineData(FlowDirection.LeftToRight, true, 19)]
    [InlineData(FlowDirection.RightToLeft, false, 19)]
    [InlineData(FlowDirection.RightToLeft, true, 3)]
    public void The_thumb_goes_to_the_end_of_the_reading_direction(FlowDirection direction, bool on, double left)
    {
        var toggle = new ToggleSwitch { IsChecked = on, FlowDirection = direction };
        WithWindow(toggle, window =>
        {
            var (box, thumb) = (Part<Border>(toggle, "Box"), Part<Border>(toggle, "Thumb"));
            Assert.Equal(left, Left(thumb) - Left(box));

            double Left(Visual part) => Math.Min(part.TranslatePoint(default, window)!.Value.X, part.TranslatePoint(new Point(part.Bounds.Width, 0), window)!.Value.X);
        });
    }

    [AvaloniaFact]
    public void Space_goes_through_the_states()
    {
        var check = new CheckBox { Content = "All checks", IsThreeState = true, IsChecked = false };
        WithWindow(check, window =>
        {
            check.Focus(NavigationMethod.Tab);
            foreach (var expected in new bool?[] { true, null, false })
            {
                window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
                window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
                Assert.Equal(expected, check.IsChecked);
            }
        });
    }

    [AvaloniaFact]
    public void A_click_on_the_label_changes_the_value()
    {
        foreach (var control in new ToggleButton[] { new CheckBox { Content = "Keep the branch" }, new ToggleSwitch { Content = "Keep the branch" } })
        {
            WithWindow(control, window =>
            {
                Click(window, control.TranslatePoint(new Point(control.Bounds.Width - 5, 10), window)!.Value);
                Assert.True(control.IsChecked);
            });
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_ring_is_round_the_box_only_and_only_for_the_keyboard(string variant)
    {
        foreach (var control in new ToggleButton[] { new CheckBox { Content = "Keep the branch" }, new ToggleSwitch { Content = "Keep the branch" } })
        {
            WithWindow(control, window =>
            {
                control.Focus(NavigationMethod.Pointer);
                Assert.False(Part<Border>(control, "Ring").IsVisible);
                control.Focus(NavigationMethod.Unspecified);
                window.FocusManager!.Focus(null);
                control.Focus(NavigationMethod.Tab);
                // The ring joins the scene one frame after the focus change.
                window.CaptureRenderedFrame()?.Dispose();
                using var frame = window.CaptureRenderedFrame()!;
                var box = Part<Border>(control, "Box");
                var area = new Rect(box.TranslatePoint(default, window)!.Value, box.Bounds.Size);
                Point[] sides = [new(area.Center.X, area.Top - 3), new(area.Right + 2, area.Center.Y), new(area.Center.X, area.Bottom + 2), new(area.Left - 3, area.Center.Y)];
                Assert.All(sides, side => Assert.Equal(Resource<Color>("Indigo", variant), Pixel(frame, side)));
                var ring = Part<Border>(control, "Ring").Child as Border;
                Assert.Equal(new CornerRadius(box.CornerRadius.TopLeft + 4), ring!.CornerRadius);
            }, variant);
        }
    }

    [AvaloniaTheory]
    [InlineData("Light", true, true, "Indigo", "Indigo", "OnIndigo")]
    [InlineData("Dark", true, true, "Indigo", "Indigo", "OnIndigo")]
    [InlineData("Light", false, true, "Surface", "LineStrong", "InkMuted")]
    [InlineData("Dark", false, true, "Surface", "LineStrong", "InkMuted")]
    [InlineData("Light", true, false, "SurfaceSunken", "Line", "InkMuted")]
    [InlineData("Dark", false, false, "SurfaceSunken", "Line", "InkMuted")]
    public void A_switch_shows_its_states(string variant, bool on, bool enabled, string fill, string edge, string thumb)
    {
        var toggle = new ToggleSwitch { Content = "Remote access", IsChecked = on, IsEnabled = enabled };
        WithWindow(toggle, _ =>
        {
            var box = Part<Border>(toggle, "Box");
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(box.Background));
            Assert.Equal(Resource<Color>(edge, variant), ColourOf(box.BorderBrush));
            Assert.Equal(Resource<Color>(thumb, variant), ColourOf(Part<Border>(toggle, "Thumb").Background));
            Assert.Equal(Resource<Color>(enabled ? "Ink" : "InkMuted", variant), ColourOf(toggle.Foreground));
            Assert.Equal(on ? Resource<double>("FieldSwitchOn") : Resource<Thickness>("FieldSwitchInset").Left, ThumbLeft(toggle));
        }, variant);
    }

    [AvaloniaFact]
    public void The_words_on_and_off_show_only_when_an_app_sets_them()
    {
        var plain = new ToggleSwitch { Content = "Remote access" };
        WithWindow(plain, _ => Assert.Equal(["Remote access"], Words(plain)));

        var worded = new ToggleSwitch { Content = "Remote access", OnContent = "On", OffContent = "Off" };
        WithWindow(worded, window =>
        {
            Assert.Equal(["Off", "Remote access"], Words(worded));
            worded.IsChecked = true;
            window.UpdateLayout();
            Assert.Equal(["On", "Remote access"], Words(worded));
            var (word, label) = (Text("On"), Text("Remote access"));
            Assert.Equal(Resource<double>("Space2"), word.TranslatePoint(default, label)!.Value.X - label.Bounds.Width, 1d);

            TextBlock Text(string text) => worded.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text);
        });

        static IEnumerable<string?> Words(Control control) =>
            control.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text).Order();
    }

    [AvaloniaFact]
    public void The_thumb_can_be_dragged_and_does_not_slide()
    {
        var toggle = new ToggleSwitch { Content = "Remote access" };
        WithWindow(toggle, window =>
        {
            Assert.Null(Part<Panel>(toggle, "PART_MovingKnobs").Transitions);
            Drag(12);
            Assert.True(toggle.IsChecked);
            Assert.Equal(Resource<double>("FieldSwitchOn"), ThumbLeft(toggle));
            // Not far enough, so it goes back.
            Drag(-5);
            Assert.True(toggle.IsChecked);
            Assert.Equal(Resource<double>("FieldSwitchOn"), ThumbLeft(toggle));
            Drag(-14);
            Assert.False(toggle.IsChecked);

            void Drag(double by)
            {
                var thumb = Part<Border>(toggle, "Thumb");
                var from = thumb.TranslatePoint(new Point(5, 5), window)!.Value;
                window.MouseMove(from);
                window.MouseDown(from, MouseButton.Left);
                window.MouseMove(from + new Point(by / 2, 0), RawInputModifiers.LeftMouseButton);
                window.MouseMove(from + new Point(by, 0), RawInputModifiers.LeftMouseButton);
                window.MouseUp(from + new Point(by, 0), MouseButton.Left);
                window.UpdateLayout();
            }
        });
    }

    [AvaloniaFact]
    public void A_long_label_wraps_beside_the_box()
    {
        foreach (var control in new ToggleButton[] { new CheckBox(), new ToggleSwitch() })
        {
            control.Content = "Run every check again in a new worktree";
            control.Width = 140;
            WithWindow(control, _ =>
            {
                var text = control.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible);
                Assert.True(text.Bounds.Height >= 2 * Resource<double>("TypeAppBodyLineHeight") - 1);
                Assert.Equal(control is CheckBox ? 16 : 32, Part<Border>(control, "Box").Bounds.Width);
            });
        }
    }

    private static double ThumbLeft(ToggleSwitch toggle) => Part<Border>(toggle, "Thumb").TranslatePoint(default, Part<Border>(toggle, "Box"))!.Value.X;

    private static T Part<T>(Visual parent, string name) where T : Control => parent.GetVisualDescendants().OfType<T>().First(part => part.Name == name);

    private static void Click(Window window, Point at)
    {
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }

    private static void WithWindow(Control content, Action<Window> check, string variant = "Light")
    {
        var window = Show(new Border { Padding = new Thickness(24), Child = content }, variant, 260, 120);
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
