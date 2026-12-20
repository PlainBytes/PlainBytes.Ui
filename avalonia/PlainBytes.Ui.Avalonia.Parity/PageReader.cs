using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;

namespace PlainBytes.Ui.ParityCheck;

/// <summary>Shows a sample in a window as its preview is shown on a page, and measures it at rest and in each state.</summary>
internal sealed class PageReader : IDisposable
{
    // The padding every preview gives its body.
    private const double Padding = 24;

    // Room under the page for the pointer to rest on nothing.
    private const double Park = 40;

    private readonly Window window;
    private readonly Control host;
    private readonly List<Control> items;
    private readonly ISet<string> problems;
    private readonly List<Control> controls;
    private readonly ISet<int> stops;

    private PageReader(Page page, string theme, ISet<string> problems, ISet<int> stops)
    {
        this.problems = problems;
        this.stops = stops;
        var sample = page.Fixture is null
            ? Samples.Load(page.Name)
            : (Control)AvaloniaXamlLoader.Load(new Uri($"avares://{typeof(PageReader).Assembly.GetName().Name}/Fixtures/{page.Fixture}"));
        host = new Border { Padding = new Thickness(Padding), VerticalAlignment = VerticalAlignment.Top, Child = sample };
        window = new Window
        {
            Content = host, Width = page.Width, Height = page.Height + Park,
            RequestedThemeVariant = theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        // The web page is opened with reduced motion too, so both spinners stand still.
        window.Resources["ReduceMotion"] = true;
        // As the gallery's window does.
        window.Bind(TemplatedControl.BackgroundProperty, window.GetResourceObservable("SurfaceBrush"));
        window.Bind(TemplatedControl.ForegroundProperty, window.GetResourceObservable("InkBrush"));
        window.Show();
        if (host.DesiredSize.Height > page.Height) window.Height = host.DesiredSize.Height + Park;
        items = [.. Samples.Items(sample)];
        Settle();
        controls = [.. Shown().OfType<Control>()];
    }

    public void Dispose() => window.Close();

    public static Measurement Measure(Page page, string theme, string? image)
    {
        var problems = new SortedSet<string>(StringComparer.Ordinal);
        var stops = FindStops(page, theme);
        using var rest = new PageReader(page, theme, problems, stops);
        if (image is not null)
        {
            using var frame = rest.window.CaptureRenderedFrame()!;
            frame.Save(image, new PngBitmapEncoderOptions());
        }

        List<Shot> shots = [rest.Shoot(null, "at rest")];
        for (var i = 0; i < rest.items.Count; i++)
        {
            // A window of its own for each, because a control may select or open something when it is used.
            var parts = rest.UsedIn(i);
            if (!parts.Contains(rest.items[i]))
            {
                using var hovered = new PageReader(page, theme, problems, stops);
                hovered.window.MouseMove(hovered.CentreOf(hovered.items[i]));
                shots.Add(hovered.Shoot(i, "hover"));
            }
            for (var part = 0; part < parts.Count; part++)
            {
                using var used = new PageReader(page, theme, problems, stops);
                shots.AddRange(used.Use(i, part));
            }
        }
        return new Measurement([.. rest.items.Select(rest.ItemOf)], shots, rest.LabelsOf(null), problems);
    }

    private Item ItemOf(Control item, int index) => new(
        item.Name!, Index(PlaceOf(item)), item.IsEffectivelyEnabled,
        UsedIn(index).Count(control => !IsRow(control)), UsedIn(index).Count(IsRow), LabelsOf(index));

    private List<Shot> Use(int item, int index)
    {
        var part = UsedIn(item)[index];
        var number = index == 0 ? "" : $" {index + 1}";
        var shots = new List<Shot>();

        window.MouseMove(CentreOf(part));
        if (!part.IsPointerOver) problems.Add($"the pointer can't reach {Name(part)} in {items[item].Name}");
        var hover = Shoot(item, $"hover on part {index + 1}");
        shots.Add(hover);
        if (part == items[item]) shots.Add(hover with { State = "hover" });
        window.MouseMove(Resting);

        // A row of an open menu takes the focus when the pointer is on it, and wouldn't take it again from the keyboard.
        window.FocusManager?.Focus(null);
        if (!part.Focus(NavigationMethod.Tab)) problems.Add($"{Name(part)} in {items[item].Name} does not take the focus");
        shots.Add(Shoot(item, $"focused{number}"));
        window.FocusManager?.Focus(null);

        // On its track, a slider would move.
        var target = part is RangeBase ? part.GetVisualDescendants().OfType<Thumb>().FirstOrDefault() ?? part : part;
        window.MouseMove(CentreOf(target));
        window.MouseDown(CentreOf(target), MouseButton.Left);
        shots.Add(Shoot(item, $"pressed{number}"));
        window.MouseMove(Resting);
        window.MouseUp(Resting, MouseButton.Left);
        return shots;

        static string Name(Control control) => control.Name ?? control.GetType().Name;
    }

    private Point Resting => new(window.Width - 1, window.Height - 1);

    private Point CentreOf(Control control) => control.TranslatePoint(AreaOf(control).Center, window) ?? default;

    /// <summary>The item around an item. The rows of a tree are beside each other, as on the web, though Avalonia has them in the row of their folder.</summary>
    private Control? PlaceOf(Control item) => ItemAround(item is TreeViewItem ? item.FindLogicalAncestorOfType<TreeView>() : item.GetLogicalParent());

    /// <summary>What a control takes up. For a row of a tree that is the row alone, without the rows in it.</summary>
    private static Rect AreaOf(Control control)
    {
        var all = new Rect(control.Bounds.Size);
        if (control is not TreeViewItem) return all;
        var inside = control.GetVisualDescendants().OfType<ItemsPresenter>().FirstOrDefault(presenter => presenter.TemplatedParent == control && presenter.IsEffectivelyVisible);
        return inside?.TranslatePoint(default, control) is { } start ? all.WithHeight(start.Y) : all;
    }

    /// <summary>The keyboard stops and the rows of menus in an item, the item itself included, but not in an item inside it.</summary>
    private List<Control> UsedIn(int item) =>
        [.. controls.Where((control, i) => (stops.Contains(i) || IsRow(control)) && ItemAround(control) == items[item])];

    /// <summary>A row of a menu that can be used. The arrow keys go from one to the next, so Tab stops at one or none of them.</summary>
    private static bool IsRow(Control control) => control is MenuItem { IsEffectivelyEnabled: true, IsEffectivelyVisible: true };

    /// <summary>
    /// The numbers of the controls that Tab reaches, found by pressing it in a window of its own. A list or a tree has a
    /// say in that: Tab stops at one row only, the selected one. FindNextElement doesn't know that row.
    /// </summary>
    private static HashSet<int> FindStops(Page page, string theme)
    {
        using var reader = new PageReader(page, theme, new HashSet<string>(), new HashSet<int>());
        var (window, controls) = (reader.window, reader.controls);
        var reached = new HashSet<int>();
        // Between two stops of its own, because from the last control Tab would go on to the first row of a list.
        var (before, after) = (new Border { Focusable = true }, new Border { Focusable = true });
        window.Content = null;
        window.Content = new Panel { Children = { before, reader.host, after } };
        reader.Settle();
        before.Focus();
        PressTab(reached);
        // Tab doesn't go from the sample into an open popup, so start inside.
        foreach (var layer in reader.Roots().Skip(1).ToList())
        {
            var inside = controls.Where(control => control is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true } && layer.IsVisualAncestorOf(control)).ToList();
            if (inside.FirstOrDefault(control => control.Focus(NavigationMethod.Tab)) is not { } first) continue;
            var found = new HashSet<int>();
            PressTab(found);
            if (!inside.Any(control => found.Contains(controls.IndexOf(control)))) found.Add(controls.IndexOf(first));
            reached.UnionWith(found);
        }
        return reached;

        void PressTab(HashSet<int> found)
        {
            do window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            while (window.FocusManager?.GetFocusedElement() is Control control && controls.IndexOf(control) is >= 0 and var number && found.Add(number));
        }
    }

    private List<string> LabelsOf(int? item) =>
        [.. Shown().OfType<Control>().Where(control => control.IsEffectivelyVisible && Index(ItemAround(control)) == item)
            .Select(AutomationProperties.GetName).OfType<string>().Where(name => name.Length > 0)];

    private IEnumerable<Visual> Shown() => Roots().SelectMany(root => root.GetSelfAndVisualDescendants());

    /// <summary>The sample, and the layers over it that hold focus rings and popups.</summary>
    private IEnumerable<Visual> Roots() =>
        host.GetVisualAncestors().OfType<VisualLayerManager>().SelectMany(layers => ThingReader.InOrder(layers.GetVisualChildren()))
            .Where(layer => !layer.IsVisualAncestorOf(host)).Prepend(host);

    private Shot Shoot(int? item, string state)
    {
        Settle();
        var reader = new ThingReader(window, visual => Index(ItemAround(visual)), problems, withInk: item is null);
        foreach (var root in Roots()) reader.Read(root);
        return new Shot(item, state, [.. items.Select(FrameOf)], reader.Things);
    }

    /// <summary>Finishes the layout, and takes out transitions, so a state shows its end and not its way there.</summary>
    private void Settle()
    {
        window.CaptureRenderedFrame()?.Dispose();
        foreach (var visual in Shown())
        {
            if (visual is Animatable { Transitions: not null } animated) animated.Transitions = null;
            // The tooltips a sample opens stay. None opens because the pointer rests on something for a while.
            if (visual is Control control && ToolTip.GetTip(control) is not null) ToolTip.SetServiceEnabled(control, false);
        }
        window.CaptureRenderedFrame()?.Dispose();
    }

    private Frame FrameOf(Control item)
    {
        var rect = AreaOf(item).TransformToAABB(item.TransformToVisual(window) ?? Matrix.Identity);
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
                Visual visual and not OverlayPopupHost when visual.GetVisualParent() is { } parent => parent,
                ILogical logical => logical.GetLogicalParent(),
                _ => null,
            };
        }
        return null;
    }
}
