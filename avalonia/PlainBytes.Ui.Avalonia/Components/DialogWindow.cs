using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// What a <see cref="Window"/> with the dialog class does beside its look: room for the shadow, a size that fits the
/// screen, the scrim over its owner, the control that has the focus first, the text a screen reader says with the title,
/// and moving the window by its title. The theme turns it on by setting <see cref="ShadowProperty"/>.
/// </summary>
internal sealed class DialogWindow : AvaloniaObject
{
    public static readonly AttachedProperty<BoxShadows> ShadowProperty =
        AvaloniaProperty.RegisterAttached<DialogWindow, Window, BoxShadows>("Shadow");

    /// <summary>The transparent room round the panel. The same on facing sides, so the panel is in the middle of the window.</summary>
    public static readonly AttachedProperty<Thickness> RoomProperty =
        AvaloniaProperty.RegisterAttached<DialogWindow, Window, Thickness>("Room");

    /// <summary>Whether the platform can't show a transparent window, such as Linux without a compositor.</summary>
    public static readonly AttachedProperty<bool> IsOpaqueProperty =
        AvaloniaProperty.RegisterAttached<DialogWindow, Window, bool>("IsOpaque");

    private static readonly AttachedProperty<DialogWindow?> OwnProperty =
        AvaloniaProperty.RegisterAttached<DialogWindow, Window, DialogWindow?>("Own");

    private readonly Window window;
    private readonly List<IDisposable> bindings = [];
    private Border? scrim;
    private Size? most;
    private bool hadRing;

    static DialogWindow() => ShadowProperty.Changed.AddClassHandler<Window>((window, _) =>
    {
        if (window.GetValue(OwnProperty) is null) window.SetValue(OwnProperty, new DialogWindow(window));
        window.GetValue(OwnProperty)!.MakeRoom();
    });

    private DialogWindow(Window window)
    {
        this.window = window;
        window.PropertyChanged += OnPropertyChanged;
        window.Opened += OnOpened;
        window.Closed += (_, _) => RemoveScrim();
        window.PointerPressed += OnPressed;
        FitScreen();
    }

    public static BoxShadows GetShadow(Window window) => window.GetValue(ShadowProperty);

    public static void SetShadow(Window window, BoxShadows value) => window.SetValue(ShadowProperty, value);

    public static Thickness GetRoom(Window window) => window.GetValue(RoomProperty);

    public static bool GetIsOpaque(Window window) => window.GetValue(IsOpaqueProperty);

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TopLevel.ActualTransparencyLevelProperty) MakeRoom();
        // Hidden or closed.
        else if (e.Property == WindowBase.OwnerProperty && window.Owner is null) RemoveScrim();
        else if (e.Property == WindowBase.OwnerProperty)
        {
            // Read now, because the owner's control loses its focus when this window opens.
            hadRing = (window.Owner as Window)?.FocusManager?.GetFocusedElement() is Control opener && opener.Classes.Contains(":focus-visible");
            FitScreen();
        }
    }

    private void MakeRoom()
    {
        var isOpaque = window.ActualTransparencyLevel == WindowTransparencyLevel.None;
        var reach = isOpaque ? default : ShadowRoom.Reach(GetShadow(window));
        window.SetValue(IsOpaqueProperty, isOpaque);
        window.SetValue(RoomProperty, new Thickness(Math.Max(reach.Left, reach.Right), Math.Max(reach.Top, reach.Bottom)));
    }

    /// <summary>The window is as large as its content. A long body then scrolls instead of leaving the screen.</summary>
    private void FitScreen()
    {
        var screen = (window.Owner is Window owner ? window.Screens.ScreenFromWindow(owner) : null) ?? window.Screens.Primary;
        if (screen is null) return;
        var area = screen.WorkingArea.Size.ToSize(screen.Scaling);
        if (window.MaxWidth == (most?.Width ?? double.PositiveInfinity)) window.SetCurrentValue(Layoutable.MaxWidthProperty, area.Width);
        if (window.MaxHeight == (most?.Height ?? double.PositiveInfinity)) window.SetCurrentValue(Layoutable.MaxHeightProperty, area.Height);
        most = area;
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        if (!window.IsSet(AutomationProperties.HelpTextProperty) && BodyText() is { Length: > 0 } text) window.SetCurrentValue(AutomationProperties.HelpTextProperty, text);
        if (window.IsDialog) AddScrim();
        StartFocus();
    }

    private void AddScrim()
    {
        if (window.Owner is not Window owner || OverlayLayer.GetOverlayLayer(owner) is not { } layer) return;
        RemoveScrim();
        // A new layer has no size yet, and the scrim would be put in the middle of that.
        scrim = new Border { Classes = { "scrim" }, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        // Of an owner that is a dialog itself, only the panel and not the room round it.
        var room = GetRoom(owner);
        if (owner.GetValue(OwnProperty) is not null && owner.GetVisualDescendants().OfType<HeaderedContentControl>().FirstOrDefault(panel => panel.TemplatedParent == owner) is { } around) scrim.CornerRadius = around.CornerRadius;
        Canvas.SetLeft(scrim, room.Left);
        Canvas.SetTop(scrim, room.Top);
        bindings.Add(scrim.Bind(Layoutable.WidthProperty, layer.GetObservable(Visual.BoundsProperty, bounds => Math.Max(0, bounds.Width - room.Left - room.Right))));
        bindings.Add(scrim.Bind(Layoutable.HeightProperty, layer.GetObservable(Visual.BoundsProperty, bounds => Math.Max(0, bounds.Height - room.Top - room.Bottom))));
        layer.Children.Add(scrim);
    }

    private void RemoveScrim()
    {
        foreach (var binding in bindings) binding.Dispose();
        bindings.Clear();
        (scrim?.Parent as Panel)?.Children.Remove(scrim!);
        scrim = null;
    }

    /// <summary>The safe button of a destructive dialog, or else the first field, or the default button. What the app focused itself stays.</summary>
    private void StartFocus()
    {
        if (window.FocusManager?.GetFocusedElement() is Visual focused && focused != window && window.IsVisualAncestorOf(focused)) return;
        var stops = window.GetVisualDescendants().OfType<Control>().Where(control => control is { Focusable: true, IsTabStop: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true }).ToList();
        var buttons = stops.OfType<Button>().Where(button => button is not ToggleButton).ToList();
        var safe = buttons.Any(button => button.Classes.Contains("danger-fill")) ? buttons.FirstOrDefault(button => button.IsCancel) : null;
        var first = safe ?? stops.FirstOrDefault(control => control is not (ScrollViewer or TextBlock) && (control is not Button || control is ToggleButton))
            ?? buttons.FirstOrDefault(button => button.IsDefault) ?? buttons.FirstOrDefault();
        // With a ring when the dialog was opened from the keyboard, and without one after a click.
        first?.Focus(hadRing ? NavigationMethod.Tab : NavigationMethod.Unspecified);
    }

    /// <summary>The paragraphs of the body. Texts that belong to a field or a button are said with those.</summary>
    private string BodyText()
    {
        return window.Content is ILogical body ? string.Join(' ', Texts(body).Where(text => !string.IsNullOrWhiteSpace(text))) : window.Content as string ?? "";

        static IEnumerable<string?> Texts(ILogical part) => part switch
        {
            TextBlock { IsVisible: true } text => [text.Inlines is { Count: > 0 } inlines ? inlines.Text : text.Text],
            Panel { IsVisible: true } panel when !panel.Classes.Contains("field") && !panel.Classes.Contains("radios") && !panel.Classes.Contains("actions") => panel.Children.SelectMany(Texts),
            Decorator { IsVisible: true, Child: { } child } => Texts(child),
            ScrollViewer { IsVisible: true, Content: ILogical content } => Texts(content),
            _ => [],
        };
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.Handled && e.GetCurrentPoint(window).Properties.IsLeftButtonPressed && IsTitleAt(window, e.GetPosition(window))) window.BeginMoveDrag(e);
    }

    /// <summary>Whether a point moves the window: everything in the panel above the body does, as a title bar.</summary>
    internal static bool IsTitleAt(Window window, Point point)
    {
        var body = window.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(part => part.Name == "PART_ContentPresenter" && part.TemplatedParent == window);
        return body?.TranslatePoint(default, window) is { } start && point.Y < start.Y && new Rect(window.Bounds.Size).Deflate(GetRoom(window)).Contains(point);
    }
}
