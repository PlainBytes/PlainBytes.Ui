using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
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

public class ScrollBarTests
{
    private const double Side = 200, Bar = 8, Extent = 800;

    public static TheoryData<string, Orientation> Bars => new()
    {
        { "Light", Orientation.Vertical }, { "Light", Orientation.Horizontal },
        { "Dark", Orientation.Vertical }, { "Dark", Orientation.Horizontal },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Bars))]
    public void The_thumb_is_square_and_shown_at_rest(string variant, Orientation orientation)
    {
        using var scene = new Scene(variant, orientation);
        using var frame = scene.Window.CaptureRenderedFrame()!;

        Assert.Equal(8, Resource<double>("ScrollBarWidth", variant));
        Assert.Equal(orientation == Orientation.Vertical ? new Size(Bar, Side) : new Size(Side, Bar), scene.ScrollBar.Bounds.Size);

        // All four corners, so it is full size and not rounded, then the clear track after it.
        var thumb = scene.Thumb.Bounds.Size;
        var length = orientation == Orientation.Vertical ? thumb.Height : thumb.Width;
        Assert.Equal(Side * Side / Extent, length);
        var lineStrong = Resource<Color>("LineStrong", variant);
        foreach (var along in new[] { 0, length - 1 })
        foreach (var across in new[] { Side - Bar, Side - 1 })
            Assert.Equal(lineStrong, scene.PixelAt(frame, along, across));
        Assert.Equal(Resource<Color>("Surface", variant), scene.PixelAt(frame, length + 4, Side - 4));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Bars))]
    public void The_thumb_turns_indigo_on_hover_and_drag(string variant, Orientation orientation)
    {
        using var scene = new Scene(variant, orientation);
        Color Fill() => Assert.IsType<ISolidColorBrush>(scene.Thumb.GetVisualDescendants().OfType<Border>().Single().Background, exactMatch: false).Color;

        scene.Window.MouseMove(scene.At(10, Side - 4));
        Assert.Equal(Resource<Color>("Indigo", variant), Fill());

        // Dragged with the pointer off the bar.
        scene.Window.MouseDown(scene.At(10, Side - 4), MouseButton.Left);
        scene.Window.MouseMove(scene.At(20, 50));
        Assert.Equal(Resource<Color>("Indigo", variant), Fill());

        scene.Window.MouseUp(scene.At(20, 50), MouseButton.Left);
        Assert.Equal(Resource<Color>("LineStrong", variant), Fill());
    }

    [AvaloniaTheory]
    [InlineData(Orientation.Vertical)]
    [InlineData(Orientation.Horizontal)]
    public void Dragging_the_thumb_scrolls(Orientation orientation)
    {
        using var scene = new Scene("Light", orientation);

        scene.Window.MouseMove(scene.At(10, Side - 4));
        scene.Window.MouseDown(scene.At(10, Side - 4), MouseButton.Left);
        scene.Window.MouseMove(scene.At(85, Side - 4));
        scene.Window.MouseUp(scene.At(85, Side - 4), MouseButton.Left);

        // Half of the 150px the thumb can move is half of the 600px the content can.
        Assert.Equal(300, scene.Offset, 0.01);
    }

    [AvaloniaTheory]
    [InlineData(Orientation.Vertical)]
    [InlineData(Orientation.Horizontal)]
    public void Clicking_the_track_pages_both_ways(Orientation orientation)
    {
        using var scene = new Scene("Light", orientation);

        scene.Click(Side - 5);
        Assert.Equal(Side, scene.Offset);

        scene.Click(5);
        Assert.Equal(0, scene.Offset);
    }

    public static TheoryData<string> Scrollers => ["ScrollViewer", "ListBox", "TextBox", "TreeView", "TableView"];

    // These hand their own AllowAutoHide to the viewer in their template.
    [AvaloniaTheory]
    [MemberData(nameof(Scrollers))]
    public void The_bars_do_not_cover_the_content(string name)
    {
        var lines = Enumerable.Range(0, 60).Select(line => $"Line {line} {new string('x', 80)}").ToList();
        Control scroller = name switch
        {
            "ScrollViewer" => new ScrollViewer { Content = new Border { Width = Extent, Height = Extent } },
            "ListBox" => new ListBox { ItemsSource = lines },
            "TextBox" => new TextBox { AcceptsReturn = true, Text = string.Join('\n', lines) },
            "TreeView" => new TreeView { ItemsSource = lines },
            "TableView" => new TableView { ItemsSource = lines },
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(scroller, ScrollBarVisibility.Visible);
        ScrollViewer.SetVerticalScrollBarVisibility(scroller, ScrollBarVisibility.Visible);
        var window = new Window { Content = scroller, Width = Side, Height = Side };
        window.Show();
        try
        {
            window.UpdateLayout();
            Rect InWindow(Visual visual) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);

            var content = InWindow(scroller.GetVisualDescendants().OfType<ScrollContentPresenter>().First());
            var bars = scroller.GetVisualDescendants().OfType<ScrollBar>().Where(bar => bar.IsEffectivelyVisible).ToList();
            Assert.Equal(2, bars.Count);
            Assert.All(bars, bar =>
            {
                Assert.Equal(Bar, Math.Min(bar.Bounds.Width, bar.Bounds.Height));
                var overlap = content.Intersect(InWindow(bar));
                Assert.True(overlap.Width <= 0 || overlap.Height <= 0, $"The {bar.Orientation} bar covers {overlap}");
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("ComboBox", "PopupBorder")]
    [InlineData("AutoCompleteBox", "PART_SuggestionsContainer")]
    [InlineData("Flyout", "LayoutRoot")]
    public void The_thumb_stays_inside_rounded_popups(string name, string part)
    {
        var lines = Enumerable.Range(0, 60).Select(line => $"Line {line}").ToList();
        var flyout = new Flyout { Content = new Border { Width = 100, Height = 2000 } };
        Control owner = name switch
        {
            "ComboBox" => new ComboBox { ItemsSource = lines, MaxDropDownHeight = 200 },
            "AutoCompleteBox" => new AutoCompleteBox { ItemsSource = lines, MaxDropDownHeight = 200, MinimumPrefixLength = 0 },
            "Flyout" => new Button { Content = "Open", Flyout = flyout },
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
        };
        owner.VerticalAlignment = VerticalAlignment.Top;
        owner.Width = 150;
        var window = new Window { Content = owner, Width = 400, Height = 400 };
        window.Show();
        try
        {
            if (owner is ComboBox combo) combo.IsDropDownOpen = true;
            else if (owner is AutoCompleteBox box)
            {
                box.Focus();
                box.Text = "Line";
                box.IsDropDownOpen = true;
            }
            else flyout.ShowAt(owner);
            window.CaptureRenderedFrame();
            using var frame = window.CaptureRenderedFrame()!;

            var popup = window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == part);
            var thumb = popup.GetVisualDescendants().OfType<Thumb>().Single(thumb => thumb.IsEffectivelyVisible);
            var lineStrong = Resource<Color>("LineStrong", "Light");
            var corner = thumb.TranslatePoint(new Point(Bar - 1, 0), window)!.Value;

            Assert.Equal(lineStrong, Pixel(frame, corner + new Point(-3, 12)));
            Assert.NotEqual(lineStrong, Pixel(frame, corner));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_corner_between_the_bars_is_clear(string variant)
    {
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = Extent, Height = Extent },
            HorizontalScrollBarVisibility = ScrollBarVisibility.Visible,
        };
        var window = new Window { Content = viewer, Width = Side, Height = Side, RequestedThemeVariant = Variant(variant) };
        window.Show();
        try
        {
            var separator = viewer.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "PART_ScrollBarsSeparator");
            Assert.Equal(new Size(Bar, Bar), separator.Bounds.Size);
            Assert.Equal(Colors.Transparent, Assert.IsType<ISolidColorBrush>(separator.Background, exactMatch: false).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Templates_that_read_the_fluent_size_get_ours(string variant) =>
        Assert.Equal(Resource<double>("ScrollBarWidth", variant), Resource<double>("ScrollBarSize", variant));

    private static ThemeVariant Variant(string name) => name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static T Resource<T>(string key, string variant)
    {
        Assert.True(Application.Current!.TryGetResource(key, Variant(variant), out var value), $"{key} is missing");
        return Assert.IsType<T>(value);
    }

    private static Color Pixel(WriteableBitmap frame, Point at)
    {
        using var buffer = frame.Lock();
        var pixel = new byte[4];
        Marshal.Copy(buffer.Address + (int)at.Y * buffer.RowBytes + (int)at.X * pixel.Length, pixel, 0, pixel.Length);
        return buffer.Format == PixelFormat.Rgba8888
            ? Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2])
            : Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    /// <summary>A viewer that scrolls one way. Positions are along its bar and across it.</summary>
    private sealed class Scene : IDisposable
    {
        private readonly bool _vertical;
        private readonly ScrollViewer _viewer;

        public Scene(string variant, Orientation orientation)
        {
            _vertical = orientation == Orientation.Vertical;
            _viewer = new ScrollViewer
            {
                Content = _vertical ? new Border { Height = Extent } : new Border { Width = Extent },
                HorizontalScrollBarVisibility = _vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = _vertical ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            };
            Window = new Window
            {
                Content = _viewer, Width = Side, Height = Side,
                RequestedThemeVariant = Variant(variant),
                Background = new SolidColorBrush(Resource<Color>("Surface", variant)),
            };
            Window.Show();
            Window.UpdateLayout();
            ScrollBar = _viewer.GetVisualDescendants().OfType<ScrollBar>().Single(bar => bar.Orientation == orientation);
        }

        public Window Window { get; }

        public ScrollBar ScrollBar { get; }

        public Thumb Thumb => ScrollBar.GetVisualDescendants().OfType<Thumb>().Single();

        public double Offset => _vertical ? _viewer.Offset.Y : _viewer.Offset.X;

        public Point At(double along, double across) => _vertical ? new Point(across, along) : new Point(along, across);

        public void Click(double along)
        {
            Window.MouseMove(At(along, Side - 4));
            Window.MouseDown(At(along, Side - 4), MouseButton.Left);
            Window.MouseUp(At(along, Side - 4), MouseButton.Left);
            Window.UpdateLayout();
        }

        public Color PixelAt(WriteableBitmap frame, double along, double across) => Pixel(frame, At(along, across));

        public void Dispose() => Window.Close();
    }
}
