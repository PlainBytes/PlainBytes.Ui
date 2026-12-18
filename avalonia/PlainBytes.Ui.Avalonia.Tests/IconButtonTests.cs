using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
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
            var side = Token<double>(small ? "ControlS" : "ControlM", variant);
            var iconSide = Token<double>(small ? "IconS" : "IconM", variant);

            Assert.Equal(new Size(side, side), button.Bounds.Size);
            Assert.Equal(button.Bounds.Size, presenter.Bounds.Size);
            Assert.Equal(Token<CornerRadius>("RadiusM", variant), presenter.CornerRadius);
            Assert.Equal(new Size(iconSide, iconSide), icon.Bounds.Size);
            Assert.Equal(button.Bounds.Size.Width / 2, icon.TranslatePoint(icon.Bounds.WithX(0).WithY(0).Center, button)!.Value.X);
            Assert.Equal(button.Bounds.Size.Height / 2, icon.TranslatePoint(icon.Bounds.WithX(0).WithY(0).Center, button)!.Value.Y);

            var look = Expected(control, kind, state);
            Assert.Equal(look.Fill is null ? Colors.Transparent : Token<Color>(look.Fill, variant), ColourOf(presenter.Background));
            Assert.Equal(Token<Color>(look.Icon, variant), ColourOf(icon.GetVisualDescendants().OfType<ShapePath>().Single().Fill));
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
            var colour = Token<Color>("InkMuted", variant);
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
            var indigo = Token<Color>("Indigo", variant);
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

            Assert.Equal(Token<Color>("Indigo", variant), ColourOf(presenter.Background));
            Assert.Equal(Token<Thickness>("ButtonPadding", variant), presenter.Padding);
            Assert.Equal(Token<Thickness>("ToggleButtonBorderThemeThickness", variant), presenter.BorderThickness);
            Assert.Equal(Token<CornerRadius>("ControlCornerRadius", variant), presenter.CornerRadius);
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
            var fill = Over(toggle.GetVisualDescendants().OfType<ContentPresenter>().Single().Background, Token<Color>("Surface", variant));
            if (isChecked == true) Assert.Equal(Token<Color>("OnIndigo", variant), ColourOf(text));
            Assert.InRange(Contrast(Over(text, fill), fill), 4.5, 21);
        }
        finally
        {
            window.Close();
        }
    }

    // Fluent's neutral fills are translucent.
    private static Color Over(IBrush? brush, Color ground)
    {
        var colour = ColourOf(brush);
        var alpha = colour.A / 255d * brush!.Opacity;
        byte Mix(byte top, byte bottom) => (byte)Math.Round(top * alpha + bottom * (1 - alpha));
        return Color.FromRgb(Mix(colour.R, ground.R), Mix(colour.G, ground.G), Mix(colour.B, ground.B));
    }

    private static double Contrast(Color a, Color b)
    {
        static double Linear(byte channel) => channel / 255d is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Luminance(Color colour) => 0.2126 * Linear(colour.R) + 0.7152 * Linear(colour.G) + 0.0722 * Linear(colour.B);
        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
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

    private static Window Show(Control content, string variant)
    {
        var window = new Window { Content = content, Width = 200, Height = 100, RequestedThemeVariant = Variant(variant) };
        window.Show();
        return window;
    }

    private static ThemeVariant Variant(string name) => name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static T Token<T>(string key, string variant)
    {
        Assert.True(Application.Current!.TryGetResource(key, Variant(variant), out var value), $"{key} is missing");
        return Assert.IsType<T>(value);
    }

    private static Color Pixel(WriteableBitmap frame, int x, int y)
    {
        using var buffer = frame.Lock();
        var pixel = new byte[4];
        Marshal.Copy(buffer.Address + y * buffer.RowBytes + x * pixel.Length, pixel, 0, pixel.Length);
        return buffer.Format == PixelFormat.Rgba8888
            ? Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2])
            : Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    private static Color ColourOf(IBrush? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;
}
