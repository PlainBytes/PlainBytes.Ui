using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;

namespace PlainBytes.Ui.Tests;

public class ThemeTests
{
    private static readonly Color FluentBlue = Color.Parse("#0078D7");

    public static TheoryData<string> Variants => ["Light", "Dark"];

    private static ThemeVariant Variant(string name) => name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static T Resource<T>(string key, string variant = "Light")
    {
        Assert.True(Application.Current!.TryGetResource(key, Variant(variant), out var value), $"{key} is missing");
        return Assert.IsType<T>(value, exactMatch: false);
    }

    [AvaloniaTheory]
    [InlineData("Light", "#FFFFFF", "#4F46D8")]
    [InlineData("Dark", "#18181B", "#9B95F7")]
    public void Tokens_follow_the_theme(string variant, string surface, string indigo)
    {
        Assert.Equal(Color.Parse(surface), Resource<ISolidColorBrush>("SurfaceBrush", variant).Color);
        Assert.Equal(Color.Parse(indigo), Resource<ISolidColorBrush>("IndigoBrush", variant).Color);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_accent_is_indigo(string variant)
    {
        Assert.Equal(Resource<Color>("Indigo", variant), Resource<Color>("SystemAccentColor", variant));
        Assert.Equal(Resource<Color>("Indigo", variant), Resource<ISolidColorBrush>("SystemControlHighlightAccentBrush", variant).Color);
    }

    [AvaloniaTheory]
    [InlineData("Light", "Brand50", "Brand60", "Brand70", "Brand90", "Brand100", "Brand110")]
    [InlineData("Dark", "Brand70", "Brand80", "Brand90", "Brand110", "Brand120", "Brand130")]
    public void The_accent_shades_are_the_brand_ramp(string variant, params string[] ramp)
    {
        string[] shades = ["Dark3", "Dark2", "Dark1", "Light1", "Light2", "Light3"];
        Assert.Equal(
            ramp.Select(step => Resource<Color>(step, variant)),
            shades.Select(shade => Resource<Color>($"SystemAccentColor{shade}", variant)));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void No_resource_keeps_the_default_blue(string variant)
    {
        var colours = StyleKeys(Application.Current!.Styles)
            .Distinct()
            .Select(key => (key, value: Application.Current!.TryGetResource(key, Variant(variant), out var value) ? value : null))
            .Select(entry => (entry.key, colour: entry.value switch
            {
                Color colour => colour,
                ISolidColorBrush brush => brush.Color,
                _ => (Color?)null,
            }))
            .Where(entry => entry.colour is not null)
            .ToList();

        Assert.Contains(colours, entry => Equals(entry.key, "AccentButtonBackground"));
        Assert.DoesNotContain(colours, entry => SameRgb(entry.colour!.Value, FluentBlue));
    }

    [AvaloniaFact]
    public void Corner_radii_come_from_the_tokens()
    {
        Assert.Equal(Resource<CornerRadius>("RadiusS"), Resource<CornerRadius>("ControlCornerRadius"));
        Assert.Equal(Resource<CornerRadius>("RadiusL"), Resource<CornerRadius>("OverlayCornerRadius"));
    }

    [AvaloniaFact]
    public void Generated_tokens_do_not_replace_fluent_resources()
    {
        // From the file, because the compiled dictionary also holds the ones the theme merges into it.
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var file = Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "PlainBytes.Ui.Avalonia", "Generated", "Tokens.axaml");
        var tokens = XDocument.Load(file).Descendants().Attributes(x + "Key").Select(key => key.Value)
            .Except(["Default", "Dark"]).ToList();
        var fluent = StyleKeys(Application.Current!.Styles.OfType<FluentTheme>().Single()).ToHashSet();

        Assert.Contains("ScrollBarSize", fluent);
        Assert.Contains("ScrollBarWidth", tokens);
        Assert.DoesNotContain(tokens, fluent.Contains);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void Component_values_are_typed(string variant)
    {
        Assert.Equal(new Thickness(18, 0), Resource<Thickness>("ButtonSidePadding", variant));
        Assert.Equal(new Thickness(12, 0), Resource<Thickness>("Space3Inset", variant));
        Assert.Equal(FontWeight.Medium, Resource<FontWeight>("IconButtonTipKeyWeight", variant));
        Assert.Equal(6d, Resource<double>("AppButtonIconGap", variant));
        Assert.Equal(Resource<Color>("ButtonPrimaryHover", variant), Resource<ISolidColorBrush>("ButtonPrimaryHoverBrush", variant).Color);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_focus_ring_is_2px_indigo_2px_outside_the_control(string variant)
    {
        var button = new Button { Content = "Save", Width = 80, Height = 32 };
        var window = new Window { Content = button, Width = 200, Height = 100, RequestedThemeVariant = Variant(variant) };
        window.Show();
        try
        {
            button.Focus(NavigationMethod.Tab);
            window.UpdateLayout();

            var ring = Assert.Single(AdornerLayer.GetAdornerLayer(button)!.GetVisualDescendants().OfType<Border>());
            Assert.Equal(new Thickness(2), ring.BorderThickness);
            Assert.Equal(Resource<Color>("Indigo", variant), Assert.IsType<ISolidColorBrush>(ring.BorderBrush, exactMatch: false).Color);
            Assert.Equal(new Size(80 + 8, 32 + 8), ring.Bounds.Size);
        }
        finally
        {
            window.Close();
        }
    }

    private static bool SameRgb(Color a, Color b) => (a.R, a.G, a.B) == (b.R, b.G, b.B);

    private static IEnumerable<object> StyleKeys(Styles styles) =>
        ResourceKeys(styles.Resources).Concat(styles.OfType<Styles>().SelectMany(StyleKeys));

    private static IEnumerable<object> ResourceKeys(IResourceProvider provider) => provider switch
    {
        ResourceInclude include => ResourceKeys(include.Loaded),
        IResourceDictionary dictionary => dictionary.Keys
            .Concat(dictionary.ThemeDictionaries.Values.SelectMany(ResourceKeys))
            .Concat(dictionary.MergedDictionaries.SelectMany(ResourceKeys)),
        _ => [],
    };
}
