using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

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
    public void Every_kind_size_and_state_uses_the_tokens(string variant, string kind, string size, string state)
    {
        T Token<T>(string key) => Resource<T>(key, variant);

        var button = new Button { Content = "Save", IsEnabled = state != Disabled, HorizontalAlignment = HorizontalAlignment.Center };
        button.Classes.AddRange(new[] { kind, size }.Where(name => name != ""));
        var window = Show(button, variant);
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
            // The edge adds no width, so every kind is as wide as its label and padding, up to the next whole pixel.
            Assert.InRange(button.Bounds.Width - (label.Bounds.Width + padding.Left + padding.Right), -0.01, 0.99);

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

    // The row the baseline is on in Chromium, with the same CSS and font: 1px below the last row of a capital.
    private static int BaselineInCss(string size) => size == "l" ? 24 : 20;

    private static TextBlock Text(string text, double? fontSize = null)
    {
        var block = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        if (fontSize is not null) block.FontSize = fontSize.Value;
        return block;
    }

    private static StackPanel IconAndLabel() => new()
    {
        Orientation = Orientation.Horizontal,
        Children = { new PathIcon { Width = 16, Height = 16, Data = Geometry.Parse("M0 0M24 24") }, Text("HHH") },
    };

    /// <summary>How much of each row of the button is drawn on, from 0 to 1, at the row's most drawn pixel.</summary>
    private static List<double> Ink(Button button, Window window)
    {
        // The ghost's underline joins the scene one frame after the hover.
        window.CaptureRenderedFrame();
        using var frame = window.CaptureRenderedFrame()!;
        var area = new Rect(button.TranslatePoint(default, window)!.Value, button.Bounds.Size);
        var fill = Pixel(frame, (int)area.X + 4, (int)area.Center.Y);
        var text = ColourOf(button.Foreground);
        double full = Math.Abs(text.R - fill.R) + Math.Abs(text.G - fill.G) + Math.Abs(text.B - fill.B);
        return
        [
            .. Enumerable.Range(0, (int)area.Height).Select(y => y < 2 || y >= area.Height - 2 ? 0 : Enumerable.Range((int)area.X + 6, (int)area.Width - 12)
                .Select(x => Pixel(frame, x, (int)area.Y + y))
                .Max(pixel => (Math.Abs(pixel.R - fill.R) + Math.Abs(pixel.G - fill.G) + Math.Abs(pixel.B - fill.B)) / full)),
        ];
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void The_label_sits_where_the_css_puts_it(string variant, string kind, string size, string state)
    {
        foreach (var content in new object[] { "HHH", IconAndLabel() })
        {
            var button = new Button { Content = content, IsEnabled = state != Disabled, HorizontalAlignment = HorizontalAlignment.Center };
            button.Classes.AddRange(new[] { kind, size }.Where(name => name != ""));
            var window = Show(button, variant);
            try
            {
                if (state is Hover or Pressed) window.MouseMove(new Point(100, 50));
                if (state is Pressed) window.MouseDown(new Point(100, 50), MouseButton.Left);
                var ink = Ink(button, window);
                var top = ink.FindIndex(row => row > 0.5);
                var baseline = ink.FindIndex(top, row => row < 0.5);
                Assert.Equal(BaselineInCss(size), baseline);

                // Whole, and with its top edge the offset below the baseline, as in the CSS.
                var underline = ink.Skip(baseline).ToList();
                if (kind == "ghost" && state is Hover or Pressed)
                {
                    Assert.Equal(Resource<double>("Hairline", variant), underline.Sum(), 0.1);
                    var middle = underline.Select((row, index) => row * (index + 0.5)).Sum() / underline.Sum();
                    Assert.Equal(Resource<double>("ButtonGhostUnderlineOffset", variant) + 0.5, middle, 0.5);
                }
                else
                {
                    Assert.Equal(0, underline.Sum(), 0.1);
                }
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("l")]
    public void Larger_text_in_a_ghost_button_is_not_cut_off(string size)
    {
        int Rows(string kind)
        {
            var button = new Button { Content = Text("Hg", 26), HorizontalAlignment = HorizontalAlignment.Center };
            button.Classes.AddRange(new[] { kind, size }.Where(name => name != ""));
            var window = Show(button, "Light");
            try
            {
                return Ink(button, window).Count(row => row > 0.1);
            }
            finally
            {
                window.Close();
            }
        }

        Assert.InRange(Rows("ghost"), 20, 40);
        Assert.Equal(Rows("danger"), Rows("ghost"));
    }

    public static TheoryData<string, string, double> IconPlaces()
    {
        var data = new TheoryData<string, string, double>();
        foreach (var place in new[] { "beside", "nested", "template" })
        foreach (var size in new[] { "", "l" })
        foreach (var scale in new[] { 1d, 2d })
            data.Add(place, size, scale);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(IconPlaces))]
    public void An_icon_beside_a_label_has_crisp_edges(string place, string size, double scale)
    {
        // Labels of different widths, because some leave the icon on a whole pixel by chance.
        foreach (var label in new[] { "Save", "Edit with AI", "Delete", "Run" })
        {
            var icon = new PathIcon { Width = 16, Height = 16, Data = Geometry.Parse("M0 0H24V24H0Z") };
            Control Row(Control first) => new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { first, Text(label) } };
            var button = new Button { HorizontalAlignment = HorizontalAlignment.Center };
            button.Classes.AddRange(new[] { "primary", size }.Where(name => name != ""));
            if (place == "template")
            {
                button.Content = label;
                button.ContentTemplate = new FuncDataTemplate<string>((_, _) => Row(icon));
            }
            else
            {
                button.Content = Row(place == "nested" ? new Border { Child = new Panel { Children = { icon } } } : icon);
            }

            var window = Show(button, "Light");
            try
            {
                window.SetRenderScaling(scale);
                window.UpdateLayout();
                using var frame = window.CaptureRenderedFrame()!;
                Assert.Equal(200 * scale, frame.PixelSize.Width);

                var ink = Resource<Color>("OnIndigo");
                var fill = Resource<Color>("Indigo");
                var at = icon.TranslatePoint(new Point(8, 8), window)!.Value * scale;
                var reach = (int)(10 * scale);
                var across = Enumerable.Range((int)at.X - reach, 2 * reach).Select(x => Pixel(frame, x, (int)at.Y)).ToList();
                var down = Enumerable.Range((int)at.Y - reach, 2 * reach).Select(y => Pixel(frame, (int)at.X, y)).ToList();
                Assert.All([across, down], line =>
                {
                    Assert.Equal(16 * scale, line.Count(pixel => pixel == ink));
                    Assert.Equal(4 * scale, line.Count(pixel => pixel == fill));
                });
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaTheory]
    [InlineData("", Rest)]
    [InlineData("", Hover)]
    [InlineData("l", Rest)]
    [InlineData("l", Hover)]
    public void A_long_ghost_label_stays_inside_its_button(string size, string state)
    {
        var button = new Button { Content = "Restore starter workflows", Width = 80 };
        button.Classes.AddRange(new[] { "ghost", size }.Where(name => name != ""));
        Border Beside() => new() { Width = 60, Height = 60 };
        var (left, right) = (Beside(), Beside());
        var window = Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { left, button, right } }, "Light");
        try
        {
            if (state is Hover) window.MouseMove(button.TranslatePoint(new Point(40, 16), window)!.Value);
            Assert.Equal(state is Hover, button.IsPointerOver);
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;

            Assert.Contains(Colours(button), colour => colour == Resource<Color>("Indigo"));
            Assert.Single(Colours(left).Concat(Colours(right)).Distinct());

            List<Color> Colours(Control control)
            {
                var area = new Rect(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);
                return
                [
                    .. from y in Enumerable.Range((int)area.Y, (int)area.Height)
                       from x in Enumerable.Range((int)area.X, (int)area.Width)
                       select Pixel(frame, x, y),
                ];
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light", "primary")]
    [InlineData("Light", "ghost")]
    [InlineData("Dark", "danger")]
    [InlineData("Dark", "ghost")]
    public void The_focus_ring_is_drawn_outside_the_button(string variant, string kind)
    {
        var indigo = Resource<Color>("Indigo", variant);
        var button = new Button { Content = "Save", HorizontalAlignment = HorizontalAlignment.Center, Classes = { kind } };
        var window = Show(button, variant);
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
    public async Task Buttons_inside_fluent_controls_have_no_edge(string variant, string part, string state)
    {
        var navigation = new NavigationPage { PageTransition = null };
        Control host = part == "PART_BackButton"
            ? navigation
            : new CommandBar { OverflowButtonVisibility = CommandBarOverflowButtonVisibility.Visible, VerticalAlignment = VerticalAlignment.Top };
        var window = Show(host, variant, 300, 200);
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
}
