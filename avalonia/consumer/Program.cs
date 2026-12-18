using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PlainBytes.Ui.Consumer;

// The values are written out, so a package that lost its tokens can't agree with itself.
(ThemeVariant Variant, string Secondary, string Primary, string Danger)[] themes =
[
    (ThemeVariant.Light, "#F5F5F6", "#4F46D8", "#C03A2B"),
    (ThemeVariant.Dark, "#1F1F23", "#9B95F7", "#F2826F"),
];

using var session = HeadlessUnitTestSession.StartNew(typeof(App));
// Blocks instead of awaiting: the code after an await would run on the session's own thread, and disposing it there never ends.
var problems = session.Dispatch(
    () => themes.SelectMany(theme => Check(theme.Variant, theme.Secondary, theme.Primary, theme.Danger)).ToList(),
    CancellationToken.None).GetAwaiter().GetResult();

foreach (var problem in problems) Console.Error.WriteLine(problem);
Console.WriteLine(problems.Count == 0 ? "The buttons are PlainBytes buttons in both themes." : $"{problems.Count} checks failed.");
return problems.Count == 0 ? 0 : 1;

static List<string> Check(ThemeVariant variant, string secondary, string primary, string danger)
{
    var problems = new List<string>();
    void Expect<T>(string what, T expected, T actual)
    {
        if (!Equals(expected, actual)) problems.Add($"{variant}: {what} is {actual}, expected {expected}");
    }

    var plain = new Button { Content = "Save" };
    var large = new Button { Content = "Save", Classes = { "primary", "l" } };
    var fill = new Button { Content = "Save", Classes = { "danger-fill" } };
    var icon = new Button { Content = new PathIcon { Data = Geometry.Parse("M0 0M24 24M4 4H20V20H4Z") }, Classes = { "icon" } };
    var window = new Window
    {
        Content = new StackPanel { Children = { plain, large, fill, icon } },
        Width = 200, Height = 200, RequestedThemeVariant = variant,
    };
    window.Show();
    using var frame = window.CaptureRenderedFrame()!;

    Expect("the height of a button", 32, plain.Bounds.Height);
    Expect("the height of a large button", 40, large.Bounds.Height);
    Expect("the size of an icon button", new Size(32, 32), icon.Bounds.Size);
    Expect("the radius of a button", new CornerRadius(6), plain.CornerRadius);
    Expect("the alignment of a button", HorizontalAlignment.Left, plain.HorizontalAlignment);

    Expect("the fill of a button", Color.Parse(secondary), FillOf(plain));
    Expect("the fill of a primary button", Color.Parse(primary), FillOf(large));
    Expect("the fill of a danger button", Color.Parse(danger), FillOf(fill));

    var label = plain.GetVisualDescendants().OfType<TextBlock>().Single();
    var typeface = new Typeface(label.FontFamily, label.FontStyle, label.FontWeight);
    Expect("the typeface of a label", "Archivo",
        FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs) ? glyphs.TypographicFamilyName ?? glyphs.FamilyName : "missing");

    window.Close();
    return problems;

    // Inside the edge and left of the label.
    Color FillOf(Button button)
    {
        var at = button.TranslatePoint(new Point(4, button.Bounds.Height / 2), window)!.Value;
        return Pixel(frame, (int)at.X, (int)at.Y);
    }
}

static Color Pixel(WriteableBitmap frame, int x, int y)
{
    using var buffer = frame.Lock();
    var pixel = new byte[4];
    Marshal.Copy(buffer.Address + y * buffer.RowBytes + x * pixel.Length, pixel, 0, pixel.Length);
    return buffer.Format == PixelFormat.Rgba8888
        ? Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2])
        : Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
}
