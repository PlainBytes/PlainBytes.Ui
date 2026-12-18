using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

namespace PlainBytes.Ui.Tests;

public class FontTests
{
    private static FontFamily Family(string key)
    {
        Assert.True(Application.Current!.TryGetResource(key, null, out var value), $"{key} is missing");
        return Assert.IsType<FontFamily>(value);
    }

    // 650 has no file of its own and shows as 700.
    [AvaloniaTheory]
    [InlineData("FontSans", "Archivo", 400, 400)]
    [InlineData("FontSans", "Archivo", 500, 500)]
    [InlineData("FontSans", "Archivo", 600, 600)]
    [InlineData("FontSans", "Archivo", 650, 700)]
    [InlineData("FontSans", "Archivo", 700, 700)]
    [InlineData("FontMono", "JetBrains Mono", 400, 400)]
    [InlineData("FontMono", "JetBrains Mono", 500, 500)]
    public void Each_weight_is_a_real_face(string key, string family, int weight, int face)
    {
        var typeface = new Typeface(Family(key), FontStyle.Normal, (FontWeight)weight);

        Assert.True(FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs));
        // The typographic name is only set on faces whose family name carries the weight, such as Archivo SemiBold.
        Assert.Equal(family, glyphs.TypographicFamilyName is { Length: > 0 } name ? name : glyphs.FamilyName);
        Assert.Equal((FontWeight)face, glyphs.Weight);
        Assert.Equal(FontSimulations.None, glyphs.FontSimulations);
    }

    [AvaloniaFact]
    public void Families_keep_their_fallbacks()
    {
        Assert.Equal(["Archivo", "Helvetica Neue", "Arial"], Family("FontSans").FamilyNames);
        Assert.Equal(["JetBrains Mono", "Menlo", "Consolas"], Family("FontMono").FamilyNames);
    }

    [AvaloniaFact]
    public void A_window_sets_its_text_in_archivo()
    {
        var window = new Window();
        window.Show();
        try
        {
            Assert.Equal(Family("FontSans"), window.FontFamily);
        }
        finally
        {
            window.Close();
        }
    }
}
