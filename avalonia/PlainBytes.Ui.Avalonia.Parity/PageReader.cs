using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;

namespace PlainBytes.Ui.Parity;

/// <summary>Shows a sample in a window as its preview is shown on a page, and measures it.</summary>
internal sealed class PageReader
{
    // The padding every preview gives its body.
    private const double Padding = 24;

    // Room under the page for the pointer to rest on nothing.
    private const double Park = 40;

    private readonly Window window;
    private readonly Control host;
    private readonly List<Control> items;
    private readonly SortedSet<string> problems = new(StringComparer.Ordinal);

    private PageReader(Window window, Control host, Control sample)
    {
        this.window = window;
        this.host = host;
        items = [.. Samples.Items(sample)];
    }

    public static Measurement Measure(Page page, string theme)
    {
        var sample = Samples.Load(page.Name);
        var host = new Border { Padding = new Thickness(Padding), VerticalAlignment = VerticalAlignment.Top, Child = sample };
        var window = new Window
        {
            Content = host, Width = page.Width, Height = page.Height + Park,
            RequestedThemeVariant = theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        // As the gallery's window does.
        window.Bind(TemplatedControl.BackgroundProperty, window.GetResourceObservable("SurfaceBrush"));
        window.Bind(TemplatedControl.ForegroundProperty, window.GetResourceObservable("InkBrush"));
        window.Show();
        try
        {
            if (host.DesiredSize.Height > page.Height) window.Height = host.DesiredSize.Height + Park;
            return new PageReader(window, host, sample).Read();
        }
        finally
        {
            window.Close();
        }
    }

    private Measurement Read()
    {
        List<Shot> shots = [Shoot("at rest")];
        return new Measurement([.. items.Select(item => new Item(item.Name!, Index(ItemAround(item.GetLogicalParent()))))], shots, problems);
    }

    private Shot Shoot(string state)
    {
        window.CaptureRenderedFrame()?.Dispose();
        var reader = new ThingReader(window, visual => Index(ItemAround(visual)), problems);
        reader.Read(host);
        if (AdornerLayer.GetAdornerLayer(host) is { } adorners) reader.Read(adorners);
        if (OverlayLayer.GetOverlayLayer(host) is { } overlays) reader.Read(overlays);
        return new Shot(state, [.. items.Select(FrameOf)], reader.Things);
    }

    private Frame FrameOf(Control item)
    {
        var rect = new Rect(item.Bounds.Size).TransformToAABB(item.TransformToVisual(window) ?? Matrix.Identity);
        return new Frame(rect.X, rect.Y, rect.Width, rect.Height);
    }

    private int? Index(Control? item) => item is null ? null : items.IndexOf(item);

    /// <summary>The item something is in. What a popup or an adorner shows belongs to the control it was opened from.</summary>
    private Control? ItemAround(ILogical? start)
    {
        for (var at = start as object; at is not null && at != window;)
        {
            if (at is Control control && items.Contains(control)) return control;
            at = at switch
            {
                Visual visual when visual.GetVisualParent() is AdornerLayer => AdornerLayer.GetAdornedElement(visual),
                Visual visual when visual.GetVisualParent() is { } parent and not OverlayLayer => parent,
                ILogical logical => logical.GetLogicalParent(),
                _ => null,
            };
        }
        return null;
    }
}
