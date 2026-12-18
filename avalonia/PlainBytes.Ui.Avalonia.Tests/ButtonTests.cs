using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace PlainBytes.Ui.Tests;

public class ButtonTests
{
    private const string Rest = "rest", Hover = "hover", Pressed = "pressed", Disabled = "disabled";

    private static readonly string[] Kinds = ["", "primary", "accent", "ghost", "danger", "danger-fill"];

    private sealed record Look(string? Fill, string Text, string? Edge);

    // Null is no fill or no edge.
    private static Look Expected(string kind, string state) => (kind, state) switch
    {
        (_, Disabled) => new("SurfaceSunken", "InkMuted", "Line"),
        ("", Rest) => new("SurfaceSunken", "Ink", "LineStrong"),
        ("", _) => new("SurfaceHover", "Ink", "LineStrong"),
        ("primary" or "accent", Rest) => new("Indigo", "OnIndigo", null),
        ("primary" or "accent", _) => new("ButtonPrimaryHover", "OnIndigo", null),
        ("ghost", _) => new(null, "Indigo", null),
        ("danger", Rest) => new("SurfaceSunken", "SignalFail", "LineStrong"),
        ("danger", _) => new("SurfaceSunken", "SignalFail", "SignalFail"),
        ("danger-fill", Rest) => new("SignalFail", "Surface", null),
        ("danger-fill", _) => new("AppButtonDangerFillHover", "Surface", null),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static TheoryData<string, string, string, string> Looks()
    {
        var data = new TheoryData<string, string, string, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var kind in Kinds)
        foreach (var size in new[] { "", "l" })
        foreach (var state in new[] { Rest, Hover, Pressed, Disabled })
            data.Add(variant, kind, size, state);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void Every_kind_size_and_state_uses_the_tokens(string variantName, string kind, string size, string state)
    {
        var variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        T Token<T>(string key)
        {
            Assert.True(Application.Current!.TryGetResource(key, variant, out var value), $"{key} is missing");
            return Assert.IsType<T>(value);
        }

        var button = new Button { Content = "Save", IsEnabled = state != Disabled, HorizontalAlignment = HorizontalAlignment.Center };
        button.Classes.AddRange(new[] { kind, size }.Where(name => name != ""));
        var window = new Window { Content = button, Width = 200, Height = 100, RequestedThemeVariant = variant };
        window.Show();
        try
        {
            var centre = new Point(100, 50);
            if (state is Hover or Pressed) window.MouseMove(centre);
            if (state is Pressed) window.MouseDown(centre, MouseButton.Left);
            window.UpdateLayout();
            Assert.Equal(state is Hover or Pressed, button.IsPointerOver);
            Assert.Equal(state is Pressed, button.IsPressed);

            var fill = button.GetVisualDescendants().OfType<ContentPresenter>().Single();
            var edge = button.GetVisualDescendants().OfType<Border>().Single();
            var label = button.GetVisualDescendants().OfType<TextBlock>().Single();
            var large = size == "l";

            Assert.Equal(Token<double>(large ? "ControlL" : "ControlM"), button.Bounds.Height);
            var padding = Token<Thickness>((large, kind) switch
            {
                (false, _) => "Space3Inset",
                (true, "ghost") => "Space2Inset",
                (true, _) => "ButtonSidePadding",
            });
            Assert.Equal(padding, fill.Padding);
            // The edge adds no width, so every kind is as wide as its label and padding.
            Assert.Equal(label.Bounds.Width + padding.Left + padding.Right, button.Bounds.Width, 0.01);

            Assert.Equal(Token<CornerRadius>("RadiusM"), fill.CornerRadius);
            Assert.Equal(Token<CornerRadius>("RadiusM"), edge.CornerRadius);

            var look = Expected(kind, state);
            Assert.Equal(look.Fill is null ? Colors.Transparent : Token<Color>(look.Fill), ColourOf(fill.Background));
            Assert.Equal(Token<Color>(look.Text), ColourOf(label.Foreground));
            Assert.Equal(Token<Thickness>("HairlineThickness"), edge.BorderThickness);
            Assert.Equal(look.Edge is null ? Colors.Transparent : Token<Color>(look.Edge), ColourOf(edge.BorderBrush));

            Assert.Equal(Token<FontFamily>("FontSans"), label.FontFamily);
            Assert.Equal(Token<double>(large ? "ButtonLabelSize" : "TypeAppLabelSize"), label.FontSize);
            Assert.Equal(Token<FontWeight>(large ? "TypeLabelWeight" : "TypeAppLabelWeight"), label.FontWeight);

            if (kind == "ghost" && state is Hover or Pressed)
            {
                var underline = Assert.Single(label.TextDecorations!);
                Assert.Equal(TextDecorationLocation.Baseline, underline.Location);
                Assert.Equal(Token<double>("ButtonGhostUnderlineOffset"), underline.StrokeOffset);
                Assert.Equal(Token<double>("Hairline"), underline.StrokeThickness);
                // The label clips to its bounds, so the line has to fit under the baseline.
                var below = label.Bounds.Height - label.TextLayout.TextLines[0].Baseline;
                Assert.True(below >= underline.StrokeOffset + underline.StrokeThickness / 2, $"Only {below}px under the baseline");
            }
            else
            {
                Assert.Null(label.TextDecorations);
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
    public void The_focus_ring_is_drawn_outside_the_button(string variantName)
    {
        var variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        Assert.True(Application.Current!.TryGetResource("Indigo", variant, out var indigo));

        var button = new Button { Content = "Save", HorizontalAlignment = HorizontalAlignment.Center };
        var window = new Window { Content = button, Width = 200, Height = 100, RequestedThemeVariant = variant };
        window.Show();
        try
        {
            button.Focus(NavigationMethod.Tab);
            // The ring joins the scene one frame after the focus change.
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;

            // 2px of gap, then the 2px ring.
            Assert.NotEqual(indigo, Pixel(frame, 100, (int)button.Bounds.Top - 1));
            Assert.Equal(indigo, Pixel(frame, 100, (int)button.Bounds.Top - 3));
            Assert.Equal(indigo, Pixel(frame, 100, (int)button.Bounds.Bottom + 2));
        }
        finally
        {
            window.Close();
        }
    }

    public static TheoryData<string, string, string> FluentParts()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var part in new[] { "PART_BackButton", "PART_OverflowButton" })
        foreach (var state in new[] { Rest, Hover, Disabled })
            data.Add(variant, part, state);
        return data;
    }

    // Fluent's NavigationPage and CommandBar hold a plain button that has to stay without an edge.
    [AvaloniaTheory]
    [MemberData(nameof(FluentParts))]
    public async Task Buttons_inside_fluent_controls_have_no_edge(string variantName, string part, string state)
    {
        var navigation = new NavigationPage { PageTransition = null };
        Control host = part == "PART_BackButton"
            ? navigation
            : new CommandBar { OverflowButtonVisibility = CommandBarOverflowButtonVisibility.Visible, VerticalAlignment = VerticalAlignment.Top };
        var window = new Window
        {
            Content = host, Width = 300, Height = 200,
            RequestedThemeVariant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        window.Show();
        try
        {
            if (host == navigation)
            {
                await navigation.PushAsync(new ContentPage { Header = "First" });
                await navigation.PushAsync(new ContentPage { Header = "Second" });
            }
            window.UpdateLayout();

            var button = window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == part);
            Assert.True(button.IsEffectivelyVisible);
            button.IsEnabled = state != Disabled;
            var left = button.TranslatePoint(new Point(0, button.Bounds.Height / 2), window)!.Value;
            if (state is Hover) window.MouseMove(left + new Point(4, 0));
            Assert.Equal(state is Hover, button.IsPointerOver);

            using var frame = window.CaptureRenderedFrame()!;
            Assert.Equal(Pixel(frame, (int)left.X + 3, (int)left.Y), Pixel(frame, (int)left.X, (int)left.Y));
        }
        finally
        {
            window.Close();
        }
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
