using System.Net;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

    [AvaloniaTheory]
    [MemberData(nameof(Components))]
    public void A_sample_has_the_labels_of_its_preview_in_order(string component)
    {
        var sample = Samples.Load(component);

        Assert.Equal(PreviewLabels(Preview(component)), SampleLabels(sample));
        var names = Samples.Items(sample).Select(item => item.Name).ToList();
        Assert.NotEmpty(names);
        Assert.Distinct(names);
    }

    private sealed record Item(string Label, string Classes, bool Enabled, bool Pressed, bool Icon);

    [AvaloniaTheory]
    [MemberData(nameof(Components))]
    public void The_buttons_of_a_sample_have_the_kinds_and_states_of_its_preview(string component)
    {
        var preview = Preview(component);
        var expected = ButtonTag().Matches(preview).Select(match =>
        {
            var (attributes, content) = (match.Groups["attributes"].Value, match.Groups["content"].Value);
            return new Item(
                string.Join(' ', PreviewLabels(match.Value)),
                SampleClasses(match.Groups["class"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
                !attributes.Contains(" disabled") && !attributes.Contains("aria-disabled=\"true\""),
                attributes.Contains("aria-pressed=\"true\""),
                content.Contains("<svg"));
        }).ToList();

        var actual = Buttons(Samples.Load(component)).Select(button => new Item(
            string.Join(' ', SampleLabels(button)),
            string.Join(' ', button.Classes.Where(name => !name.StartsWith(':')).Order(StringComparer.Ordinal)),
            button.IsEnabled,
            button is ToggleButton { IsChecked: true },
            button.Content is PathIcon || button.GetLogicalDescendants().OfType<PathIcon>().Any())).ToList();

        // Every button class in the file belongs to a button that was read.
        Assert.Equal(ButtonClass().Count(preview), expected.Count);
        Assert.Equal(expected, actual);
    }

    // Not the controls that derive from a button, such as a check box: they are components of their own.
    private static IEnumerable<Button> Buttons(Control sample) => sample.GetLogicalDescendants().OfType<Button>()
        .Where(button => button.GetType() == typeof(Button) || button.GetType() == typeof(ToggleButton));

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

    private static string Preview(string component) => File.ReadAllText(
        Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "..", "components", component, "preview.html"));

    // Stands for a separator among the labels.
    private const string Separator = "|";

    /// <summary>The accessible names, texts and separators of some HTML, in document order.</summary>
    private static List<string> PreviewLabels(string html) =>
    [
        .. LabelOrText().Matches(NotShown().Replace(html, ""))
            .Select(match => match.Groups["separator"].Success ? Separator : Regex.Replace(WebUtility.HtmlDecode(match.Groups["label"].Value), @"\s+", " ").Trim())
            .Where(label => label != ""),
    ];

    /// <summary>The accessible names, texts and separators of a control, in the order it declares them.</summary>
    private static List<string> SampleLabels(Control control)
    {
        return [.. new[] { control }.Concat(control.GetLogicalDescendants().OfType<Control>()).SelectMany(Labels)];

        static IEnumerable<string> Labels(Control control)
        {
            if (AutomationProperties.GetName(control) is { Length: > 0 } name) yield return name;
            if (control is TextBlock { Text.Length: > 0 } block) yield return block.Text;
            if (control is Avalonia.Controls.Separator || (control is Border && control.Classes.Contains("separator"))) yield return Separator;
            if (control is ContentControl { Content: string content }) yield return content;
        }
    }

    // A plain Button is the 32px app button, so the web's 40px one is l. Secondary is the kind without a class.
    private static string SampleClasses(string[] web)
    {
        var kinds = web.Where(name => name.Contains("--")).Select(name => name.Split("--")[1]).Where(name => name is not ("m" or "secondary"));
        string[] size = web.Contains("pb-iconbtn") ? ["icon"] : web.Contains("pb-btn--m") ? [] : ["l"];
        return string.Join(' ', kinds.Concat(size).Order(StringComparer.Ordinal));
    }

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

    [GeneratedRegex("""<(?<tag>a|button)\b(?<attributes>[^>]*\bclass="(?<class>pb-(btn|iconbtn)\b[^"]*)"[^>]*)>(?<content>.*?)</\k<tag>>""", RegexOptions.Singleline)]
    private static partial Regex ButtonTag();

    [GeneratedRegex("""["\s]pb-(btn|iconbtn)(?=["\s])""")]
    private static partial Regex ButtonClass();

    [GeneratedRegex("<!--.*?-->|<!doctype[^>]*>|<(?<tag>head|script|style|svg)\\b.*?</\\k<tag>>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex NotShown();

    [GeneratedRegex("""(?<separator>class="[^"]*__sep\b)|\baria-label="(?<label>[^"]*)"|(?<=>|^)(?<label>[^<>]+)(?=<|$)""")]
    private static partial Regex LabelOrText();

    [GeneratedRegex(@"\{(Dynamic|Static)Resource\s+(ResourceKey\s*=\s*)?(?<key>\w+)\s*\}")]
    private static partial Regex ResourceReference();
}
