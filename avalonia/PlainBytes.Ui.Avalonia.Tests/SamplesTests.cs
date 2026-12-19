using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using PlainBytes.Ui.Gallery;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public partial class SamplesTests
{
    private static string Folder => Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "PlainBytes.Ui.Avalonia.Gallery", "Samples");

    public static TheoryData<string> Components => [.. Samples.Components];

    public static TheoryData<string, string> ComponentsInBothThemes()
    {
        var data = new TheoryData<string, string>();
        foreach (var component in Samples.Components)
        foreach (var variant in new[] { "Light", "Dark" })
            data.Add(component, variant);
        return data;
    }

    [AvaloniaFact]
    public void Every_sample_file_is_found_by_its_component()
    {
        Assert.Equal(Directory.EnumerateFiles(Folder, "*.axaml").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal), Samples.Components);
        Assert.All(["Button", "AppButton", "IconButton"], component => Assert.Contains(component, Samples.Components));
        Assert.Throws<ArgumentException>(() => Samples.Load("Missing"));
    }

    // The parity check compares them with the items of the preview.
    [AvaloniaTheory]
    [MemberData(nameof(Components))]
    public void A_sample_names_its_items(string component)
    {
        var names = Samples.Items(Samples.Load(component)).Select(item => item.Name).ToList();
        Assert.NotEmpty(names);
        Assert.Distinct(names);
    }

    [AvaloniaFact]
    public void An_icon_button_shows_its_name_as_the_tooltip() =>
        Assert.All(
            Samples.Items(Samples.Load("IconButton")).OfType<Button>(),
            button => Assert.Equal(AutomationProperties.GetName(button), ToolTip.GetTip(button)));

    [AvaloniaTheory]
    [MemberData(nameof(ComponentsInBothThemes))]
    public void A_sample_renders_without_errors(string component, string variant)
    {
        var surface = Resource<Color>("Surface", variant);
        var errors = ErrorsIn(() =>
        {
            var host = new Border { Padding = new Thickness(24), Background = new SolidColorBrush(surface), Child = Samples.Load(component) };
            var window = Show(host, variant, 900, 400);
            try
            {
                using var frame = window.CaptureRenderedFrame()!;
                foreach (var item in Samples.Items(host.Child))
                {
                    Assert.True(item.Bounds.Width > 0 && item.Bounds.Height > 0, $"{item.Name} has no size");
                    var area = new Rect(item.TranslatePoint(default, window)!.Value, item.Bounds.Size);
                    Assert.True(Drawn(area).Any(colour => colour != surface), $"{item.Name} draws nothing");
                }

                IEnumerable<Color> Drawn(Rect area) =>
                    from y in Enumerable.Range((int)area.Y, (int)area.Height)
                    from x in Enumerable.Range((int)area.X, (int)area.Width)
                    select Pixel(frame, x, y);
            }
            finally
            {
                window.Close();
            }
        });

        Assert.Empty(errors);
    }

    // Avalonia says nothing about a DynamicResource key that isn't there.
    [AvaloniaTheory]
    [MemberData(nameof(ComponentsInBothThemes))]
    public void A_sample_uses_only_resources_that_exist(string component, string variant) =>
        Assert.Empty(MissingResources(File.ReadAllText(Path.Combine(Folder, $"{component}.axaml")), variant));

    [AvaloniaFact]
    public void A_missing_resource_is_found() =>
        Assert.Equal(["Nope"], MissingResources("""<Border Background="{DynamicResource Nope}" Width="{DynamicResource Space1}" />""", "Light"));

    [AvaloniaFact]
    public void A_broken_binding_is_found() =>
        Assert.NotEmpty(ErrorsIn(() =>
        {
            var text = new TextBlock { DataContext = "text" };
#pragma warning disable IL2026
            text.Bind(TextBlock.TextProperty, new ReflectionBinding("Missing"));
#pragma warning restore IL2026
            Show(text, "Light").Close();
        }));

    [AvaloniaFact]
    public void The_gallery_shows_every_sample_and_follows_the_theme()
    {
        var application = Application.Current!;
        var before = application.RequestedThemeVariant;
        var window = new MainWindow();
        window.Show();
        try
        {
            var text = window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToList();
            Assert.All(Samples.Components, component => Assert.Contains(component, text));

            foreach (var variant in new[] { "Light", "Dark" })
            {
                application.RequestedThemeVariant = Variant(variant);
                using var frame = window.CaptureRenderedFrame()!;
                Assert.Equal(Resource<Color>("Surface", variant), Pixel(frame, 2, 2));
            }
        }
        finally
        {
            application.RequestedThemeVariant = before;
            window.Close();
        }
    }

    // Only a fixed variant, on the app or the window, would stop it following the system.
    [Fact]
    public void The_gallery_does_not_fix_a_theme() =>
        Assert.All(
            Directory.EnumerateFiles(Path.GetDirectoryName(Folder)!, "*.axaml*"),
            file => Assert.DoesNotContain("RequestedThemeVariant", File.ReadAllText(file)));

    private static List<string> MissingResources(string xaml, string variant) =>
    [
        .. ResourceReference().Matches(xaml).Select(match => match.Groups["key"].Value).Distinct()
            .Where(key => !Application.Current!.TryGetResource(key, Variant(variant), out _)),
    ];

    private static List<string> ErrorsIn(Action action)
    {
        var before = Logger.Sink;
        var sink = new ErrorSink();
        Logger.Sink = sink;
        try
        {
            action();
        }
        finally
        {
            Logger.Sink = before;
        }
        return sink.Errors;
    }

    private sealed class ErrorSink : ILogSink
    {
        public List<string> Errors { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            if (IsEnabled(level, area)) Errors.Add($"[{area}] {messageTemplate} ({string.Join(", ", propertyValues)}) {source}");
        }
    }

    [GeneratedRegex(@"\{(Dynamic|Static)Resource\s+(ResourceKey\s*=\s*)?(?<key>\w+)\s*\}")]
    private static partial Regex ResourceReference();
}
