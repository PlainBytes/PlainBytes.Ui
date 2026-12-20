using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;
using static PlainBytes.Ui.Tests.Floating;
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
                // Tall enough for the whole sample, because what lies outside the window isn't drawn.
                host.Measure(new Size(900, double.PositiveInfinity));
                window.Height = Math.Max(window.Height, host.DesiredSize.Height);
                window.UpdateLayout();
                using var frame = window.CaptureRenderedFrame()!;
                foreach (var item in Samples.Items(host.Child))
                {
                    Assert.True(item.Bounds.Width > 0 && item.Bounds.Height > 0, $"{item.Name} has no size");
                    // A pixel outside the frame would be read from other memory.
                    var area = new Rect(item.TranslatePoint(default, window)!.Value, item.Bounds.Size).Intersect(new Rect(frame.PixelSize.ToSize(1)));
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

    [Fact]
    public void Every_component_is_on_the_page_of_its_group_in_the_catalogue()
    {
        Assert.Equal(Samples.Components, SampleGroup.All.SelectMany(group => group.Components).Order(StringComparer.Ordinal));
        Assert.All(SampleGroup.All, group => Assert.All(group.Components, component =>
        {
            var preview = File.ReadAllText(Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "..", "components", component, "preview.html"));
            Assert.Contains($"@dsCard group=\"{group.Name}\"", preview);
        }));
    }

    [AvaloniaFact]
    public void The_gallery_starts_by_following_the_system()
    {
        Assert.Equal(ThemeVariant.Default, new App().RequestedThemeVariant ?? ThemeVariant.Default);
        var application = Application.Current!;
        var before = application.RequestedThemeVariant;
        using var gallery = new Gallery();
        try
        {
            Assert.Equal("Theme, System", AutomationProperties.GetName(gallery.ThemeSwitcher));
            // The app has the system's theme unless it is given one, and the window follows the app.
            foreach (var variant in new[] { "Dark", "Light" })
            {
                application.RequestedThemeVariant = Variant(variant);
                AssertTheme(gallery.Window, variant);
            }
        }
        finally
        {
            application.RequestedThemeVariant = before;
        }
    }

    [AvaloniaFact]
    public void The_gallery_shows_the_components_of_each_group_in_the_chosen_theme()
    {
        var errors = ErrorsIn(() =>
        {
            using var gallery = new Gallery();
            Assert.Equal(SampleGroup.All.Select(group => group.Name), gallery.Pages.Select(page => AutomationProperties.GetName(page)));
            foreach (var variant in new[] { "Light", "Dark" })
            {
                gallery.Choose(variant);
                foreach (var (page, group) in gallery.Pages.Zip(SampleGroup.All))
                {
                    page.IsChecked = true;
                    Settle(gallery.Window);
                    AssertTheme(gallery.Window, variant);
                    Assert.Equal(group.Name, gallery.Window.FindControl<TextBlock>("Heading")!.Text);
                    Assert.Equal(group.Components, gallery.Sections.Select(section => section.Component));
                    foreach (var (component, sample) in gallery.Sections)
                    {
                        Assert.Contains(gallery.Window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == component && AutomationProperties.GetHeadingLevel(text) == 2);
                        Assert.True(sample.IsEffectivelyVisible, component);
                        Assert.Equal(Samples.Items(Samples.Load(component)).Select(item => item.Name), Samples.Items(sample).Select(item => item.Name));
                        Assert.All(Samples.Items(sample), item => Assert.Equal(Variant(variant), item.ActualThemeVariant));
                    }
                }
            }
        });

        Assert.Empty(errors);
    }

    [AvaloniaFact]
    public void The_sections_of_a_page_do_not_overlap()
    {
        using var gallery = new Gallery();
        foreach (var page in gallery.Pages)
        {
            page.IsChecked = true;
            Settle(gallery.Window);
            Assert.Equal(default, gallery.Window.FindControl<ScrollViewer>("Scroller")!.Offset);
            var end = double.NegativeInfinity;
            foreach (var (component, sample) in gallery.Sections)
            {
                var heading = gallery.Window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == component && AutomationProperties.GetHeadingLevel(text) == 2);
                Assert.True(Top(heading) > end, component);
                Assert.True(Top(sample) >= Top(heading) + heading.Bounds.Height, component);
                end = Top(sample) + sample.Bounds.Height;
            }
        }

        double Top(Visual visual) => visual.TranslatePoint(default, gallery.Window)!.Value.Y;
    }

    [AvaloniaFact]
    public void The_keyboard_changes_the_theme_and_the_page()
    {
        using var gallery = new Gallery();
        Press(gallery.Window, PhysicalKey.Tab);
        Assert.True(gallery.ThemeSwitcher.IsFocused);
        Press(gallery.Window, PhysicalKey.Enter);
        // The first row is System, which is in use.
        for (var i = 0; i < 3 && gallery.Window.FocusManager!.GetFocusedElement() is not MenuItem { Header: "Dark" }; i++) Press(gallery.Window, PhysicalKey.ArrowDown);
        Press(gallery.Window, PhysicalKey.Enter);
        AssertTheme(gallery.Window, "Dark");
        Assert.Equal("Theme, Dark", AutomationProperties.GetName(gallery.ThemeSwitcher));
        Assert.Equal("Dark theme", gallery.Window.FindControl<TextBlock>("ThemeName")!.Text);
        Assert.Equal(["Dark"], gallery.Themes.Where(theme => theme.IsChecked).Select(theme => theme.Header));
        Assert.True(gallery.ThemeSwitcher.IsFocused);

        Press(gallery.Window, PhysicalKey.Tab);
        Assert.True(gallery.Pages[0].IsFocused);
        Press(gallery.Window, PhysicalKey.Tab);
        Press(gallery.Window, PhysicalKey.Space);
        Assert.True(gallery.Pages[1].IsFocused);
        Assert.Equal(SampleGroup.All[1].Components, gallery.Sections.Select(section => section.Component));
    }

    [AvaloniaFact]
    public void The_sidebar_of_the_gallery_collapses_and_the_sample_of_the_shell_does_not()
    {
        using var gallery = new Gallery();
        gallery.Pages.Single(page => AutomationProperties.GetName(page) == "App layout").IsChecked = true;
        Settle(gallery.Window);
        var collapse = gallery.Window.FindControl<Button>("Collapse")!;
        var inner = gallery.Sections.Single(section => section.Component == "AppShell").Sample;
        Assert.Equal("Collapse sidebar", AutomationProperties.GetName(collapse));
        Press(collapse);
        Assert.Equal("Expand sidebar", AutomationProperties.GetName(collapse));
        Assert.False(Label(gallery.Pages[0]).IsEffectivelyVisible);
        Assert.True(Label(Samples.Items(inner).Single(item => item.Name == "RunsItem")).IsEffectivelyVisible);
        Press(collapse);
        Assert.True(Label(gallery.Pages[0]).IsEffectivelyVisible);
        Assert.Equal("App layout", gallery.Window.FindControl<TextBlock>("Heading")!.Text);

        static TextBlock Label(Visual item) => item.GetVisualDescendants().OfType<TextBlock>().Last();

        void Press(Button button)
        {
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle(gallery.Window);
        }
    }

    [AvaloniaFact]
    public void The_gallery_shows_the_whole_focus_ring()
    {
        using var gallery = new Gallery();
        gallery.Choose("Light");
        var sample = Samples.Items(gallery.Sections.Single(section => section.Component == "AppButton").Sample)[0];
        foreach (var control in new[] { sample, gallery.ThemeSwitcher, gallery.Pages[0], gallery.Pages[^1] })
        {
            control.Focus(NavigationMethod.Tab);
            // The ring joins the scene one frame after the focus change.
            gallery.Window.CaptureRenderedFrame()?.Dispose();
            using var frame = gallery.Window.CaptureRenderedFrame()!;

            var area = new Rect(control.TranslatePoint(default, gallery.Window)!.Value, control.Bounds.Size);
            Point[] sides = [new(area.Center.X, area.Top - 3), new(area.Right + 2, area.Center.Y), new(area.Center.X, area.Bottom + 2), new(area.Left - 3, area.Center.Y)];
            Assert.All(sides, side => Assert.Equal(Resource<Color>("Indigo"), Pixel(frame, side)));
        }
    }

    [AvaloniaFact]
    public void A_page_larger_than_the_window_scrolls()
    {
        using var gallery = new Gallery(500, 400);
        var scroller = gallery.Window.FindControl<ScrollViewer>("Scroller")!;
        Assert.True(scroller.Extent.Width > scroller.Viewport.Width && scroller.Extent.Height > scroller.Viewport.Height);
        scroller.Offset = new Vector(10, 10);
        Assert.Equal(new Vector(10, 10), scroller.Offset);
        gallery.Window.FindControl<SplitView>("Shell")!.IsPaneOpen = true;
        Settle(gallery.Window);
        gallery.Pages[1].IsChecked = true;
        Assert.Equal(default, scroller.Offset);
    }

    private sealed class Gallery : IDisposable
    {
        public Gallery(double width = 1120, double height = 720)
        {
            Window = new MainWindow { Width = width, Height = height };
            Window.Show();
            Settle(Window);
        }

        public MainWindow Window { get; }
        public Button ThemeSwitcher => Window.FindControl<Button>("ThemeSwitcher")!;
        public IReadOnlyList<MenuItem> Themes => [.. ((MenuFlyout)ThemeSwitcher.Flyout!).Items.Cast<MenuItem>()];
        public IReadOnlyList<RadioButton> Pages => [.. Window.FindControl<ItemsControl>("Pages")!.GetVisualDescendants().OfType<RadioButton>()];
        public IReadOnlyList<GallerySection> Sections => [.. Window.FindControl<ItemsControl>("Sections")!.Items.Cast<GallerySection>()];

        public void Choose(string theme)
        {
            Themes.Single(item => item.Header is string name && name == theme).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Settle(Window);
        }

        public void Dispose() => Window.Close();
    }

    /// <summary>Looks at a pixel of the sidebar and one of the page.</summary>
    private static void AssertTheme(Window window, string variant)
    {
        using var frame = window.CaptureRenderedFrame()!;
        Assert.Equal(Resource<Color>("SurfaceSunken", variant), Pixel(frame, 2, 2));
        Assert.Equal(Resource<Color>("Surface", variant), Pixel(frame, (int)window.Width - 20, 2));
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

    [GeneratedRegex(@"\{(Dynamic|Static)Resource\s+(ResourceKey\s*=\s*)?(?<key>\w+)\s*\}")]
    private static partial Regex ResourceReference();
}
