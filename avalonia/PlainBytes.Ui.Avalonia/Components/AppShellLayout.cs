using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// Fits an app shell to the width of its window, as the web's media queries do: the whole sidebar, then a rail of icons,
/// then a drawer over the page. It also moves the focus into the drawer and back. The theme turns it on.
/// </summary>
internal sealed class AppShellLayout : AvaloniaObject
{
    private const double RailFrom = 600, SidebarFrom = 900;

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<AppShellLayout, SplitView, bool>("IsEnabled");

    /// <summary>Whether the nearest shell shows its rail. Inherited, so a shell on the page of another one follows its own.</summary>
    public static readonly AttachedProperty<bool> IsRailProperty =
        AvaloniaProperty.RegisterAttached<AppShellLayout, Control, bool>("IsRail", inherits: true);

    private static readonly AttachedProperty<AppShellLayout?> LayoutProperty =
        AvaloniaProperty.RegisterAttached<AppShellLayout, SplitView, AppShellLayout?>("Layout");

    /// <summary>Whether the sidebar opens in a wide window. On the shell, because it gets a new layout when it is shown again.</summary>
    private static readonly AttachedProperty<bool?> IsOpenWhenWideProperty =
        AvaloniaProperty.RegisterAttached<AppShellLayout, SplitView, bool?>("IsOpenWhenWide");

    private readonly SplitView shell;
    private TopLevel? window;
    private Form? form;
    private InputElement? focusedBefore;
    private bool hadRingBefore;

    static AppShellLayout() => IsEnabledProperty.Changed.AddClassHandler<SplitView>((shell, change) =>
    {
        shell.GetValue(LayoutProperty)?.Stop();
        shell.SetValue(LayoutProperty, change.NewValue is true ? new AppShellLayout(shell) : null);
    });

    private AppShellLayout(SplitView shell)
    {
        this.shell = shell;
        // Open, unless the app says otherwise.
        if (shell.GetValue(IsOpenWhenWideProperty) is null) shell.SetValue(IsOpenWhenWideProperty, shell.IsPaneOpen || !shell.IsSet(SplitView.IsPaneOpenProperty));
        shell.AttachedToVisualTree += OnAttached;
        shell.DetachedFromVisualTree += OnDetached;
        shell.PaneOpened += OnOpened;
        shell.PaneClosed += OnClosed;
        shell.AddHandler(Button.ClickEvent, OnClick, handledEventsToo: true);
        Follow(TopLevel.GetTopLevel(shell));
    }

    private enum Form { Drawer, Rail, Sidebar }

    private bool IsDrawer => shell.DisplayMode == SplitViewDisplayMode.Overlay;

    public static bool GetIsEnabled(SplitView shell) => shell.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(SplitView shell, bool value) => shell.SetValue(IsEnabledProperty, value);

    public static bool GetIsRail(Control control) => control.GetValue(IsRailProperty);

    public static void SetIsRail(Control control, bool value) => control.SetValue(IsRailProperty, value);

    private void Stop()
    {
        shell.AttachedToVisualTree -= OnAttached;
        shell.DetachedFromVisualTree -= OnDetached;
        shell.PaneOpened -= OnOpened;
        shell.PaneClosed -= OnClosed;
        shell.RemoveHandler(Button.ClickEvent, OnClick);
        Follow(null);
        // A whole sidebar says itself whether it is open.
        if (form == Form.Sidebar) shell.SetValue(IsOpenWhenWideProperty, null);
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Follow(TopLevel.GetTopLevel(shell));

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Follow(null);

    private void Follow(TopLevel? next)
    {
        if (window == next) return;
        if (window is not null) window.SizeChanged -= OnSizeChanged;
        window = next;
        if (window is null) return;
        window.SizeChanged += OnSizeChanged;
        Fit(window.ClientSize.Width);
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e) => Fit(e.NewSize.Width);

    /// <summary>Changes the form at a limit only, so a pane that the person opened or closed stays so in between.</summary>
    private void Fit(double width)
    {
        if (width <= 0) return;
        var next = width < RailFrom ? Form.Drawer : width < SidebarFrom ? Form.Rail : Form.Sidebar;
        if (next == form) return;
        if (form == Form.Sidebar) shell.SetValue(IsOpenWhenWideProperty, shell.IsPaneOpen);
        form = next;
        var focused = window?.FocusManager?.GetFocusedElement() as InputElement;
        var hadRing = HasRing(focused);
        focusedBefore = null;
        // Closed first, so a pane is never open as a drawer that nobody opened.
        if (next != Form.Sidebar) shell.SetCurrentValue(SplitView.IsPaneOpenProperty, false);
        shell.SetCurrentValue(SplitView.DisplayModeProperty, next == Form.Drawer ? SplitViewDisplayMode.Overlay : SplitViewDisplayMode.CompactInline);
        if (next == Form.Sidebar) shell.SetCurrentValue(SplitView.IsPaneOpenProperty, shell.GetValue(IsOpenWhenWideProperty) ?? true);
        if (focused is not null && shell.IsVisualAncestorOf(focused)) KeepFocus(focused, hadRing);
    }

    /// <summary>Gives the focus back to a part that was hidden for a moment, or to what leads to it when it is hidden now.</summary>
    private void KeepFocus(InputElement focused, bool hadRing)
    {
        var next = focused.IsEffectivelyVisible ? focused
            : IsDrawer ? shell.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(button => button.Classes.Contains("sidebar-toggle"))
            : FirstIn(Pane);
        if (next is { IsFocused: false }) next.Focus(MethodFor(hadRing));
    }

    private void OnOpened(object? sender, RoutedEventArgs e)
    {
        if (e.Source != shell || !IsDrawer) return;
        focusedBefore = window?.FocusManager?.GetFocusedElement() as InputElement;
        hadRingBefore = HasRing(focusedBefore);
        // After the layout, which puts the content in a pane that was never shown.
        Dispatcher.UIThread.Post(() =>
        {
            if (IsDrawer && shell.IsPaneOpen) FirstIn(Pane)?.Focus(MethodFor(hadRingBefore));
        }, DispatcherPriority.Loaded);
    }

    private void OnClosed(object? sender, RoutedEventArgs e)
    {
        if (e.Source != shell || !IsDrawer || focusedBefore is not { } back) return;
        focusedBefore = null;
        // Unless the app moved the focus to the page itself.
        var focused = window?.FocusManager?.GetFocusedElement() as Visual;
        if (focused is null || focused == back || Pane?.IsVisualAncestorOf(focused) == true) back.Focus(MethodFor(hadRingBefore));
    }

    private void OnClick(object? sender, RoutedEventArgs e)
    {
        if (IsDrawer && e.Source is Button button && button.Classes.Contains("nav")) shell.SetCurrentValue(SplitView.IsPaneOpenProperty, false);
    }

    /// <summary>Shows the focus ring only when it was shown before, as after a key and not after a click.</summary>
    private static NavigationMethod MethodFor(bool hadRing) => hadRing ? NavigationMethod.Tab : NavigationMethod.Unspecified;

    private static bool HasRing(InputElement? element) => element?.Classes.Contains(":focus-visible") ?? false;

    private static InputElement? FirstIn(Visual? part) => part?.GetVisualDescendants().OfType<InputElement>()
        .FirstOrDefault(element => element is { Focusable: true, IsTabStop: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true });

    private Panel? Pane => shell.GetVisualDescendants().OfType<Panel>().FirstOrDefault(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent == shell);
}
