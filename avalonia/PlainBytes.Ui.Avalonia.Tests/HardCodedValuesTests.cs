using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Media;

namespace PlainBytes.Ui.Tests;

/// <summary>Every value in a theme comes from a token. New files under the scanned folders are covered as they are added.</summary>
public partial class HardCodedValuesTests
{
    private static readonly string[] ScannedFolders = ["Base", "Components"];

    private static readonly string[] AllowedValues = ["0", "Transparent", "Auto", "*", "NaN"];

    // Names, text and drawings, and the numbers that place or order an element instead of sizing it.
    private static readonly HashSet<string> IgnoredProperties =
    [
        "Name", "Classes", "Selector", "Property", "TargetType", "Source", "ResourceKey", "Text", "Content", "Data", "StreamGeometry",
        "Row", "Column", "RowSpan", "ColumnSpan", "ZIndex", "TabIndex", "MaxLines",
    ];

    [Fact]
    public void Themes_take_every_value_from_a_token()
    {
        var package = Path.Combine(AvaloniaFolder(), "PlainBytes.Ui.Avalonia");
        var files = ScannedFolders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(package, folder), "*", SearchOption.AllDirectories))
            .Where(file => Path.GetExtension(file) is ".axaml" or ".xaml")
            .ToList();

        Assert.All(ScannedFolders, folder => Assert.Contains(files, file => file.StartsWith(Path.Combine(package, folder), StringComparison.Ordinal)));
        Assert.Empty(files.SelectMany(file => HardCodedValues(File.ReadAllText(file)).Select(found => $"{Path.GetRelativePath(package, file)}{found}")));
    }

    [Theory]
    // Colours
    [InlineData("""<Border Background="#FF0000" />""")]
    [InlineData("""<Border Background="Red" />""")]
    [InlineData("""<Border Background="rgb(255, 0, 0)" />""")]
    [InlineData("""<Border Background="{x:Static Brushes.Red}" />""")]
    [InlineData("""<Border Background="{x:Static Member=Brushes.Red}" />""")]
    [InlineData("""<Border Background="{Binding Fill, FallbackValue=Red}" />""")]
    [InlineData("""<Setter Property="Foreground" Value="White" />""")]
    [InlineData("""<Setter Property="Foreground"><SolidColorBrush Color="#80FFFFFF" /></Setter>""")]
    [InlineData("""<Color x:Key="Fill">#FF0000</Color>""")]
    [InlineData("""<Border><Border.Background>Red</Border.Background></Border>""")]
    [InlineData("""<BoxShadows x:Key="Shadow">0 0 0 0 Red</BoxShadows>""")]
    // Sizes
    [InlineData("""<Border Width="32" />""")]
    [InlineData("""<Setter Property="MinHeight" Value="32" />""")]
    [InlineData("""<Setter Property="MinHeight">32</Setter>""")]
    [InlineData("""<x:Double x:Key="Height">32</x:Double>""")]
    [InlineData("""<Grid ColumnDefinitions="Auto,*,12" />""")]
    [InlineData("""<Setter Property="TextElement.FontSize" Value="13" />""")]
    [InlineData("""<Border Width="{OnPlatform 32, macOS=0}" />""")]
    [InlineData("""<Setter Property="Width"><OnPlatform><On Options="Linux" Content="47" /></OnPlatform></Setter>""")]
    [InlineData("""<Border><Border.Width><OnPlatform><On Options="Linux" Content="47" /></OnPlatform></Border.Width></Border>""")]
    [InlineData("""<OnPlatform x:Key="Height" x:TypeArguments="x:Double"><On Options="Linux" Content="47" /></OnPlatform>""")]
    // Thicknesses
    [InlineData("""<Border Padding="12,0" />""")]
    [InlineData("""<Border BorderThickness="0 0 0 1" />""")]
    [InlineData("""<Setter Property="Margin" Value="-2" />""")]
    [InlineData("""<Setter Property="Margin"><Thickness>4</Thickness></Setter>""")]
    [InlineData("""<Border><Border.Margin><Thickness Left="4" /></Border.Margin></Border>""")]
    // Radii
    [InlineData("""<Border CornerRadius="6" />""")]
    [InlineData("""<Setter Property="CornerRadius" Value="6,6,0,0" />""")]
    [InlineData("""<CornerRadius x:Key="Radius">6</CornerRadius>""")]
    // Fonts
    [InlineData("""<TextBlock FontFamily="Inter" />""")]
    [InlineData("""<Setter Property="FontFamily" Value="avares://App/Fonts#Archivo" />""")]
    [InlineData("""<FontFamily x:Key="Font">Arial</FontFamily>""")]
    // Weights
    [InlineData("""<TextBlock FontWeight="SemiBold" />""")]
    [InlineData("""<TextBlock FontWeight="{x:Static FontWeight.Bold}" />""")]
    [InlineData("""<Setter Property="FontWeight" Value="600" />""")]
    [InlineData("""<Setter Property="FontWeight"><OnPlatform><On Options="Linux" Content="Bold" /></OnPlatform></Setter>""")]
    [InlineData("""<OnPlatform x:Key="Weight" x:TypeArguments="FontWeight"><On Options="Linux" Content="Bold" /></OnPlatform>""")]
    [InlineData("""<Setter Property="(TextElement.FontWeight)" Value="Normal" />""")]
    [InlineData("""<FontWeight x:Key="Weight">Bold</FontWeight>""")]
    public void A_hard_coded_value_is_found(string xaml) => Assert.Single(HardCodedValues(Wrap(xaml)));

    [Theory]
    [InlineData("""<Border Background="Transparent" BorderThickness="0" Padding="0,0" Width="NaN" />""")]
    [InlineData("""<Grid ColumnDefinitions="Auto,*" Grid.Column="1" />""")]
    [InlineData("""<Setter Property="Background" Value="{DynamicResource IndigoBrush}" />""")]
    [InlineData("""<StaticResource x:Key="ControlCornerRadius" ResourceKey="RadiusS" />""")]
    [InlineData("""<SolidColorBrush x:Key="Fill" Color="{DynamicResource Indigo}" />""")]
    [InlineData("""<Border Padding="{TemplateBinding Padding}" Width="{Binding Bounds.Width, ElementName=Edge}" />""")]
    [InlineData("""<Setter Property="HorizontalAlignment" Value="Center" />""")]
    [InlineData("""<Path Data="M5 12 L10 17" />""")]
    [InlineData("""<!-- 32px --><Border />""")]
    public void Tokens_and_structural_values_are_allowed(string xaml) => Assert.Empty(HardCodedValues(Wrap(xaml)));

    private static string Wrap(string xaml) =>
        $"""<Styles xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">{xaml}</Styles>""";

    private static IEnumerable<string> HardCodedValues(string xaml) =>
        from element in XDocument.Parse(xaml, LoadOptions.SetLineInfo).Descendants()
        from pair in Values(element)
        where IsHardCoded(pair.Property, pair.Value)
        select $"({((IXmlLineInfo)element).LineNumber}): {pair.Property} = {pair.Value}";

    private static IEnumerable<(string Property, string Value)> Values(XElement element)
    {
        var name = LastPart(element.Name.LocalName);
        // In a setter or key frame, the value belongs to the property it names.
        var target = element.Attribute("Property") is { } property ? LastPart(property.Value) : null;
        // In an OnPlatform or OnFormFactor branch, it belongs to the property around them, or to their type in a resource.
        var branch = name == "On" ? EnclosingProperty(element) ?? ResourceType(element) ?? name : null;

        foreach (var attribute in element.Attributes())
        {
            // x:Key, x:Name and the namespaces.
            if (attribute.IsNamespaceDeclaration || attribute.Name.NamespaceName != "") continue;
            var attributeName = LastPart(attribute.Name.LocalName);
            var owner = attributeName switch { "Value" => target, "Content" => branch, _ => null };
            yield return (owner ?? attributeName, attribute.Value.Trim());
        }

        foreach (var text in element.Nodes().OfType<XText>().Where(text => !string.IsNullOrWhiteSpace(text.Value)))
        {
            var owner = name == "Value" ? element.Parent?.Attribute("Property")?.Value : null;
            yield return (owner is not null ? LastPart(owner) : target ?? branch ?? name, text.Value.Trim());
        }
    }

    private static string? EnclosingProperty(XElement element) => element.Ancestors()
        .Select(ancestor => ancestor.Attribute("Property")?.Value ?? (ancestor.Name.LocalName.Contains('.') ? ancestor.Name.LocalName : null))
        .Where(property => property is not null and not "Setter.Value")
        .Select(property => LastPart(property!))
        .FirstOrDefault();

    private static string? ResourceType(XElement branch) =>
        branch.Parent?.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "TypeArguments")?.Value.Split(':')[^1];

    // "Border.Padding" and "(TextElement.FontWeight)" both name their last part.
    private static string LastPart(string name) => name.Trim('(', ')').Split('.')[^1];

    private static bool IsHardCoded(string property, string value)
    {
        if (IgnoredProperties.Contains(property) || AllowedValues.Contains(value)) return false;
        if (value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal)) return HasHardCodedArgument(property, value);
        if (property is "FontFamily") return true;
        if (property is "FontWeight" && Enum.TryParse<FontWeight>(value, ignoreCase: true, out _)) return true;
        return IsColour(value) || value.Split([' ', ',', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Any(IsLiteral);
    }

    private static bool IsLiteral(string part) =>
        !AllowedValues.Contains(part)
        && (IsColour(part) || double.TryParse(part.TrimEnd('*'), NumberStyles.Float, CultureInfo.InvariantCulture, out _));

    private static bool IsColour(string value) => Color.TryParse(value, out _);

    private static bool HasHardCodedArgument(string property, string extension)
    {
        if (StaticMember().IsMatch(extension)) return true;
        var perPlatform = PlatformExtension().Match(extension);
        var arguments = perPlatform.Success
            ? perPlatform.Groups["arguments"].Value.Split(',').Select(argument => argument.Split('=')[^1])
            : FallbackArgument().Matches(extension).Select(match => match.Groups["value"].Value);
        return arguments.Any(argument => IsHardCoded(property, argument.Trim(' ', '\'')));
    }

    [GeneratedRegex(@"\{x:Static\s+(Member\s*=\s*)?(\w+:)?(Brushes|Colors|FontWeight)\.")]
    private static partial Regex StaticMember();

    [GeneratedRegex(@"^\{(OnPlatform|OnFormFactor)\s+(?<arguments>.*)\}$", RegexOptions.Singleline)]
    private static partial Regex PlatformExtension();

    [GeneratedRegex(@"\b(FallbackValue|TargetNullValue)\s*=\s*(?<value>'[^']*'|[^,{}]+)")]
    private static partial Regex FallbackArgument();

    internal static string AvaloniaFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "PlainBytes.Ui.slnx"))) folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("PlainBytes.Ui.slnx is not above the test output.");
    }
}
