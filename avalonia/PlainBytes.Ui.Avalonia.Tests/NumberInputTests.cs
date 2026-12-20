using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class NumberInputTests
{
    [AvaloniaFact]
    public void A_click_on_the_upper_half_adds_a_step_and_on_the_lower_half_removes_one()
    {
        var number = Number();
        WithWindow(number, window =>
        {
            Assert.Equal(Resource<double>("ControlM"), number.Bounds.Height);
            var right = number.Bounds.Width;
            foreach (var x in new[] { right - 3, right - 16, right - 30 })
            {
                Click(number, x, 4, window);
                Assert.Equal(4, number.Value);
                Click(number, x, 28, window);
                Assert.Equal(3, number.Value);
            }
            Click(number, right - 40, 4, window);
            Assert.Equal(3, number.Value);
        });
    }

    [AvaloniaFact]
    public void The_arrow_keys_stop_at_the_limits()
    {
        var number = Number();
        WithWindow(number, window =>
        {
            number.Focus();
            foreach (var (key, expected) in new[] { (PhysicalKey.ArrowUp, 4m), (PhysicalKey.ArrowUp, 4m), (PhysicalKey.ArrowDown, 3m), (PhysicalKey.ArrowDown, 2m), (PhysicalKey.ArrowDown, 1m), (PhysicalKey.ArrowDown, 1m) })
            {
                window.KeyPressQwerty(key, RawInputModifiers.None);
                Assert.Equal(expected, number.Value);
            }
            Click(number, number.Bounds.Width - 16, 28, window);
            Assert.Equal(1, number.Value);
        });
    }

    [AvaloniaFact]
    public void Tab_stops_once_in_both_directions()
    {
        var number = Number();
        var (before, after) = (new Button { Content = "Before" }, new Button { Content = "After" });
        WithWindow(new StackPanel { Children = { before, number, after } }, window =>
        {
            before.Focus();
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(Inner(number).IsFocused);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(after.IsFocused);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(Inner(number).IsFocused);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(before.IsFocused);
        });
    }

    [AvaloniaFact]
    public void The_label_focuses_and_names_the_text_inside()
    {
        var number = Number();
        var field = new StackPanel { Classes = { "field" }, Children = { new Label { Content = "Parallel runs" }, number, new TextBlock { Classes = { "hint" }, Text = "1 to 8" } } };
        WithWindow(field, window =>
        {
            Click((Control)field.Children[0], 4, 4, window);
            Assert.True(Inner(number).IsFocused);
            var peer = ControlAutomationPeer.CreatePeerForElement(Inner(number));
            Assert.Equal(("Parallel runs", "1 to 8"), (peer.GetName(), peer.GetHelpText()));

            DataValidationErrors.SetError(number, new DataValidationException("Use 1 to 8"));
            window.UpdateLayout();
            Assert.Equal("Use 1 to 8", peer.GetHelpText());
            Assert.Single(number.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Use 1 to 8" && text.IsEffectivelyVisible);
            Assert.Equal(Resource<double>("ControlM"), Part<Panel>(number, "Box").Bounds.Height);
            Assert.False(field.Children[2].IsVisible);
        });
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void It_looks_like_a_text_input_in_every_state(string variant)
    {
        var number = Number();
        WithWindow(number, window =>
        {
            Expect("Surface", "LineStrong", "InkMuted");
            window.MouseMove(number.TranslatePoint(new Point(20, 10), window)!.Value);
            Expect("Surface", "InkMuted", "InkMuted");
            number.Focus();
            Expect("Surface", "Indigo", "InkMuted");
            Assert.True(Part<Border>(number, "Ring").IsVisible);
            Assert.False(Inner(number).GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Ring").IsVisible);
            DataValidationErrors.SetError(number, new DataValidationException("Use 1 to 8"));
            Expect("Surface", "SignalFail", "InkMuted");
            number.IsEnabled = false;
            Expect("SurfaceSunken", "Line", "LineStrong");
            Assert.Equal(Resource<Color>("InkMuted", variant), ColourOf(Inner(number).Foreground));
        }, variant);

        void Expect(string fill, string edge, string chevrons)
        {
            var box = Part<Border>(number, "PART_BorderElement");
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(box.Background));
            Assert.Equal(Resource<Color>(edge, variant), ColourOf(box.BorderBrush));
            var paths = number.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().ToList();
            Assert.Equal(2, paths.Count);
            Assert.All(paths, path => Assert.Equal(Resource<Color>(chevrons, variant), ColourOf(path.Fill)));
        }
    }

    [AvaloniaFact]
    public void Without_the_spinner_the_text_has_the_full_width()
    {
        var number = Number();
        number.ShowButtonSpinner = false;
        WithWindow(number, window =>
        {
            Assert.Equal(number.Bounds.Width - 2, Inner(number).Bounds.Width);
            Assert.DoesNotContain(number.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>(), path => path.IsEffectivelyVisible);
            Click(number, number.Bounds.Width - 16, 4, window);
            Assert.Equal(3, number.Value);
        });
    }

    [AvaloniaFact]
    public void The_spinner_can_stand_on_the_left()
    {
        var number = Number();
        number.ButtonSpinnerLocation = Location.Left;
        WithWindow(number, window =>
        {
            Click(number, 16, 4, window);
            Assert.Equal(4, number.Value);
            Click(number, 16, 28, window);
            Assert.Equal(3, number.Value);
            Assert.Equal(1 + Resource<double>("ControlM"), Inner(number).TranslatePoint(default, number)!.Value.X);
        });
    }

    private static NumericUpDown Number() => new() { Value = 3, Minimum = 1, Maximum = 4 };

    private static TextBox Inner(NumericUpDown number) => Part<TextBox>(number, "PART_TextBox");

    private static T Part<T>(NumericUpDown number, string name) where T : Control =>
        number.GetVisualDescendants().OfType<T>().Single(part => part.Name == name && part.TemplatedParent == number);

    private static void Click(Control control, double x, double y, Window window)
    {
        var at = control.TranslatePoint(new Point(x, y), window)!.Value;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }

    private static void WithWindow(Control content, Action<Window> check, string variant = "Light")
    {
        var window = Show(new Border { Padding = new Thickness(24), Child = content }, variant, 250, 200);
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
