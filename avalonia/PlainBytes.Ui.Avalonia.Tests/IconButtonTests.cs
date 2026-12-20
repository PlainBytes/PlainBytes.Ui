using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace PlainBytes.Ui.Tests;

public class IconButtonTests
{
    private const string Rest = "rest", Hover = "hover", Pressed = "pressed", Disabled = "disabled";
    private const string Plain = "button", Unchecked = "toggle", Checked = "checked toggle";

    private static readonly Point Centre = new(100, 50);

    // A null fill is transparent.
    private static (string? Fill, string Icon) Expected(string control, string kind, string state) => (control, kind, state) switch
    {
        (_, _, Disabled) => (null, "LineStrong"),
        (_, "danger", Hover or Pressed) => ("SignalFailTint", "SignalFail"),
        (Checked, _, _) => ("IndigoTint", "Indigo"),
        (_, "danger", _) => (null, "SignalFail"),
        (_, _, Hover or Pressed) => ("SurfaceHover", "Ink"),
        _ => (null, "InkMuted"),
    };

    public static TheoryData<string, string, string, string, string> Looks()
    {
        var data = new TheoryData<string, string, string, string, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var control in new[] { Plain, Unchecked, Checked })
        foreach (var kind in new[] { "", "danger" })
        foreach (var size in new[] { "", "s" })
        foreach (var state in new[] { Rest, Hover, Pressed, Disabled })
            data.Add(variant, control, kind, size, state);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void Every_kind_size_and_state_uses_the_tokens(string variant, string control, string kind, string size, string state)
    {
        var button = Create(control, "icon", kind, size);
        button.IsEnabled = state != Disabled;
        var window = Show(button, variant);
        try
        {
            if (state is Hover or Pressed) window.MouseMove(Centre);
            if (state is Pressed) window.MouseDown(Centre, MouseButton.Left);
            window.UpdateLayout();
            Assert.Equal(state is Hover or Pressed, button.IsPointerOver);
            Assert.Equal(state is Pressed, button.IsPressed);

            var presenter = button.GetVisualDescendants().OfType<ContentPresenter>().Single();
            var icon = button.GetVisualDescendants().OfType<PathIcon>().Single();
            var small = size == "s";
            var side = Resource<double>(small ? "ControlS" : "ControlM", variant);
            var iconSide = Resource<double>(small ? "IconS" : "IconM", variant);

            Assert.Equal(new Size(side, side), button.Bounds.Size);
            Assert.Equal(button.Bounds.Size, presenter.Bounds.Size);
            Assert.Equal(Resource<CornerRadius>("RadiusM", variant), presenter.CornerRadius);
            Assert.Equal(new Size(iconSide, iconSide), icon.Bounds.Size);
            Assert.Equal(button.Bounds.Size.Width / 2, icon.TranslatePoint(icon.Bounds.WithX(0).WithY(0).Center, button)!.Value.X);
            Assert.Equal(button.Bounds.Size.Height / 2, icon.TranslatePoint(icon.Bounds.WithX(0).WithY(0).Center, button)!.Value.Y);

            var look = Expected(control, kind, state);
            Assert.Equal(look.Fill is null ? Colors.Transparent : Resource<Color>(look.Fill, variant), ColourOf(presenter.Background));
            Assert.Equal(Resource<Color>(look.Icon, variant), ColourOf(icon.GetVisualDescendants().OfType<ShapePath>().Single().Fill));
        }
        finally
        {
            window.Close();
        }
    }

    // A 10px square in the middle of a 20px grid, so the margin has to survive and the edges fall on whole pixels.
    [AvaloniaTheory]
    [InlineData("Light", Plain, "", 10)]
    [InlineData("Light", Plain, "s", 8)]
    [InlineData("Light", Unchecked, "", 10)]
    [InlineData("Light", Unchecked, "s", 8)]
    [InlineData("Dark", Plain, "", 10)]
    [InlineData("Dark", Plain, "s", 8)]
    [InlineData("Dark", Unchecked, "", 10)]
    [InlineData("Dark", Unchecked, "s", 8)]
    public void The_icon_is_drawn_at_its_size(string variant, string control, string size, int side)
    {
        var button = Create(control, "icon", size);
        ((PathIcon)button.Content!).Data = Geometry.Parse("M0 0M20 20M5 5H15V15H5Z");
        var window = Show(button, variant);
        try
        {
            using var frame = window.CaptureRenderedFrame()!;
            var colour = Resource<Color>("InkMuted", variant);
            var drawn = (from x in Enumerable.Range(0, 200) from y in Enumerable.Range(0, 100) where Pixel(frame, x, y) == colour select (x, y)).ToList();

            Assert.Equal(side * side, drawn.Count);
            Assert.Equal((100 - side / 2, 100 + side / 2 - 1), (drawn.Min(at => at.x), drawn.Max(at => at.x)));
            Assert.Equal((50 - side / 2, 50 + side / 2 - 1), (drawn.Min(at => at.y), drawn.Max(at => at.y)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(Plain)]
    [InlineData(Unchecked)]
    public void The_look_follows_the_class(string control)
    {
        var button = Create(control);
        var window = Show(button, "Light");
        try
        {
            window.UpdateLayout();
            var before = button.Bounds.Size;

            button.Classes.Add("icon");
            window.UpdateLayout();
            Assert.Equal(new Size(32, 32), button.Bounds.Size);

            button.Classes.Remove("icon");
            window.UpdateLayout();
            Assert.Equal(before, button.Bounds.Size);
            Assert.NotEqual(new Size(32, 32), before);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light", Plain)]
    [InlineData("Light", Unchecked)]
    [InlineData("Dark", Plain)]
    [InlineData("Dark", Unchecked)]
    public void The_focus_ring_is_drawn_outside_the_button(string variant, string control)
    {
        var button = Create(control, "icon");
        var window = Show(button, variant);
        try
        {
            button.Focus(NavigationMethod.Tab);
            // The ring joins the scene one frame after the focus change.
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;

            // 2px of gap, then the 2px ring.
            var indigo = Resource<Color>("Indigo", variant);
            Assert.NotEqual(indigo, Pixel(frame, 100, (int)button.Bounds.Top - 1));
            Assert.Equal(indigo, Pixel(frame, 100, (int)button.Bounds.Top - 3));
            Assert.Equal(indigo, Pixel(frame, 100, (int)button.Bounds.Bottom + 2));
            Assert.Equal(indigo, Pixel(frame, (int)button.Bounds.Left - 3, 50));
            Assert.Equal(indigo, Pixel(frame, (int)button.Bounds.Right + 2, 50));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_text_toggle_keeps_the_fluent_look_with_the_accent(string variant)
    {
        var toggle = new ToggleButton { Content = "Wrap", IsChecked = true, HorizontalAlignment = HorizontalAlignment.Center };
        var window = Show(toggle, variant);
        try
        {
            window.UpdateLayout();
            var presenter = toggle.GetVisualDescendants().OfType<ContentPresenter>().Single();

            Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(presenter.Background));
            Assert.Equal(Resource<Thickness>("ButtonPadding", variant), presenter.Padding);
            Assert.Equal(Resource<Thickness>("ToggleButtonBorderThemeThickness", variant), presenter.BorderThickness);
            Assert.Equal(Resource<CornerRadius>("ControlCornerRadius", variant), presenter.CornerRadius);
        }
        finally
        {
            window.Close();
        }
    }

    public static TheoryData<string, bool?, string> TextToggles()
    {
        var data = new TheoryData<string, bool?, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var isChecked in new bool?[] { false, true, null })
        foreach (var state in new[] { Rest, Hover, Pressed })
            data.Add(variant, isChecked, state);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(TextToggles))]
    public void The_text_of_a_toggle_is_readable_in_every_state(string variant, bool? isChecked, string state)
    {
        var toggle = new ToggleButton { Content = "Wrap", IsThreeState = true, IsChecked = isChecked, HorizontalAlignment = HorizontalAlignment.Center };
        var window = Show(toggle, variant);
        try
        {
            if (state is Hover or Pressed) window.MouseMove(Centre);
            if (state is Pressed) window.MouseDown(Centre, MouseButton.Left);
            window.UpdateLayout();
            Assert.Equal(state is Hover or Pressed, toggle.IsPointerOver);
            Assert.Equal(state is Pressed, toggle.IsPressed);

            var text = toggle.GetVisualDescendants().OfType<TextBlock>().Single().Foreground;
            var fill = Over(toggle.GetVisualDescendants().OfType<ContentPresenter>().Single().Background, Resource<Color>("Surface", variant));
            if (isChecked == true) Assert.Equal(Resource<Color>("OnIndigo", variant), ColourOf(text));
            Assert.InRange(Contrast(Over(text, fill), fill), 4.5, 21);
        }
        finally
        {
            window.Close();
        }
    }

    public static TheoryData<string, bool, string, string> SplitToggles()
    {
        var data = new TheoryData<string, bool, string, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var isChecked in new[] { false, true })
        foreach (var part in new[] { "PART_PrimaryButton", "PART_SecondaryButton" })
        foreach (var state in new[] { Rest, Hover, Pressed })
            data.Add(variant, isChecked, part, state);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(SplitToggles))]
    public void A_split_toggle_is_readable_in_every_state(string variant, bool isChecked, string partName, string state)
    {
        var toggle = new ToggleSplitButton { Content = "Wrap", IsChecked = isChecked, HorizontalAlignment = HorizontalAlignment.Center };
        var window = Show(toggle, variant);
        try
        {
            window.UpdateLayout();
            var part = toggle.GetVisualDescendants().OfType<Button>().Single(button => button.Name == partName);
            var centre = part.TranslatePoint(new Rect(part.Bounds.Size).Center, window)!.Value;
            if (state is Hover or Pressed) window.MouseMove(centre);
            if (state is Pressed) window.MouseDown(centre, MouseButton.Left);
            window.UpdateLayout();
            Assert.Equal(state is Hover or Pressed, part.IsPointerOver);
            Assert.Equal(state is Pressed, part.IsPressed);

            var text = partName == "PART_PrimaryButton"
                ? part.GetVisualDescendants().OfType<TextBlock>().Single().Foreground
                : part.GetVisualDescendants().OfType<PathIcon>().Single().Foreground;
            var fill = Over(part.GetVisualDescendants().OfType<ContentPresenter>().First().Background, Resource<Color>("Surface", variant));
            if (isChecked)
            {
                Assert.Equal(Resource<Color>("OnIndigo", variant), ColourOf(text));
                Assert.Equal(Resource<Color>(state == Rest ? "Indigo" : "ButtonPrimaryHover", variant), fill);
            }
            Assert.InRange(Contrast(Over(text, fill), fill), 4.5, 21);
        }
        finally
        {
            window.Close();
        }
    }

    private static Button Create(string control, params string[] classes)
    {
        var icon = new PathIcon { Data = Geometry.Parse("M0 0 H20 V20 H0 Z") };
        var button = control == Plain ? new Button() : new ToggleButton { IsChecked = control == Checked };
        button.Content = icon;
        button.HorizontalAlignment = HorizontalAlignment.Center;
        button.Classes.AddRange(classes.Where(name => name != ""));
        return button;
    }
}
