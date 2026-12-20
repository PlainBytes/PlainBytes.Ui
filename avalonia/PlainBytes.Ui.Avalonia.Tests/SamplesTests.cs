using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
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

    [AvaloniaFact]
    public void The_gallery_starts_by_following_the_system()
    {
        Assert.Equal(ThemeVariant.Default, new App().RequestedThemeVariant ?? ThemeVariant.Default);
        var application = Application.Current!;
        var before = application.RequestedThemeVariant;
        var window = new MainWindow();
        window.Show();
        try
        {
            Assert.Equal("System", Assert.IsType<ListBoxItem>(List(window, "Themes").SelectedItem).Content);
            // The app has the system's theme unless it is given one, and the window follows the app.
            foreach (var variant in new[] { "Dark", "Light" })
            {
                application.RequestedThemeVariant = Variant(variant);
                AssertTheme(window, variant);
            }
        }
        finally
        {
            application.RequestedThemeVariant = before;
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_gallery_shows_the_chosen_component_in_the_chosen_theme()
    {
        var errors = ErrorsIn(() =>
        {
            var window = new MainWindow();
            window.Show();
            try
            {
                var (components, themes) = (List(window, "Components"), List(window, "Themes"));
                Assert.Equal(Samples.Components, components.Items);
                foreach (var (variant, index) in new[] { ("Light", 1), ("Dark", 2) })
                {
                    themes.SelectedIndex = index;
                    foreach (var component in Samples.Components)
                    {
                        components.SelectedItem = component;
                        AssertTheme(window, variant);
                        Assert.Equal(component, window.FindControl<TextBlock>("Heading")!.Text);
                        var sample = Assert.IsType<Control>(window.FindControl<ContentControl>("Sample")!.Content, exactMatch: false);
                        Assert.Equal(Samples.Items(Samples.Load(component)).Select(item => item.Name), Samples.Items(sample).Select(item => item.Name));
                        Assert.All(Samples.Items(sample), item => Assert.Equal(Variant(variant), item.ActualThemeVariant));
                    }
                }
            }
            finally
            {
                window.Close();
            }
        });

        Assert.Empty(errors);
    }

    [AvaloniaFact]
    public void The_keyboard_reaches_the_lists_of_the_gallery()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            var (components, themes) = (List(window, "Components"), List(window, "Themes"));
            TabTo(components);
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal(1, components.SelectedIndex);
            TabTo(themes);
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            AssertTheme(window, "Light");
        }
        finally
        {
            window.Close();
        }

        void TabTo(ListBox list)
        {
            for (var i = 0; i < 50 && !list.IsKeyboardFocusWithin; i++) window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(list.IsKeyboardFocusWithin, $"Tab doesn't reach {list.Name}");
        }
    }

    [AvaloniaFact]
    public void Tab_reaches_the_components_before_the_theme()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(List(window, "Components").IsKeyboardFocusWithin);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(List(window, "Themes").IsKeyboardFocusWithin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_gallery_shows_the_whole_focus_ring_of_a_sample()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            List(window, "Themes").SelectedIndex = 1;
            List(window, "Components").SelectedItem = "AppButton";
            window.UpdateLayout();
            var button = Samples.Items((Control)window.FindControl<ContentControl>("Sample")!.Content!)[0];
            button.Focus(NavigationMethod.Tab);
            // The ring joins the scene one frame after the focus change.
            window.CaptureRenderedFrame()?.Dispose();
            using var frame = window.CaptureRenderedFrame()!;

            var area = new Rect(button.TranslatePoint(default, window)!.Value, button.Bounds.Size);
            Point[] sides = [new(area.Center.X, area.Top - 3), new(area.Right + 2, area.Center.Y), new(area.Center.X, area.Bottom + 2), new(area.Left - 3, area.Center.Y)];
            Assert.All(sides, side => Assert.Equal(Resource<Color>("Indigo"), Pixel(frame, side)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_sample_larger_than_the_window_scrolls()
    {
        var window = new MainWindow { Width = 400, Height = 100 };
        window.Show();
        try
        {
            var scroller = window.FindControl<ScrollViewer>("Scroller")!;
            Assert.True(scroller.Extent.Width > scroller.Viewport.Width && scroller.Extent.Height > scroller.Viewport.Height);
            scroller.Offset = new Vector(10, 10);
            Assert.Equal(new Vector(10, 10), scroller.Offset);
            List(window, "Components").SelectedIndex = 1;
            Assert.Equal(default, scroller.Offset);
        }
        finally
        {
            window.Close();
        }
    }

    private static ListBox List(MainWindow window, string name) => window.FindControl<ListBox>(name)!;

    /// <summary>Looks at a pixel of the list's pane and one of the sample's.</summary>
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
