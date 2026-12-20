using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace PlainBytes.Ui;

/// <summary>
/// Opens a tooltip when its control gets the focus from the keyboard, as the web does, and closes an open one with
/// Escape. Avalonia opens it for the pointer only. It also puts it below its control instead of at the pointer, when it
/// opens: a style for that would be on every control, and cost each one time and memory. The theme turns it on for every
/// window.
/// </summary>
internal sealed class TooltipKeys : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TooltipKeys, TopLevel, bool>("IsEnabled");

    private static readonly AttachedProperty<TooltipKeys?> KeysProperty =
        AvaloniaProperty.RegisterAttached<TooltipKeys, TopLevel, TooltipKeys?>("Keys");

    /// <summary>The window that an open tooltip's control is in, because the control may have left it when it closes.</summary>
    private static readonly AttachedProperty<TooltipKeys?> OpenInProperty =
        AvaloniaProperty.RegisterAttached<TooltipKeys, Control, TooltipKeys?>("OpenIn");

    /// <summary>The place that was set here, until the tooltip opens again. With the priority of a style, so the app's own wins.</summary>
    private static readonly AttachedProperty<IDisposable[]?> PlacedProperty =
        AvaloniaProperty.RegisterAttached<TooltipKeys, Control, IDisposable[]?>("Placed");

    private readonly TopLevel window;
    private readonly List<Control> open = [];

    /// <summary>The control whose tooltip is open because of the focus.</summary>
    private Control? focused;

    static TooltipKeys()
    {
        ToolTip.ToolTipOpeningEvent.AddClassHandler<Control>((control, _) => Place(control));
        ToolTip.IsOpenProperty.Changed.AddClassHandler<Control>((control, _) => OnIsOpenChanged(control));
        IsEnabledProperty.Changed.AddClassHandler<TopLevel>((window, change) =>
        {
            window.GetValue(KeysProperty)?.Stop();
            window.SetValue(KeysProperty, change.NewValue is true ? new TooltipKeys(window) : null);
        });
    }

    private TooltipKeys(TopLevel window)
    {
        this.window = window;
        window.AddHandler(InputElement.GotFocusEvent, OnGotFocus, handledEventsToo: true);
        window.AddHandler(InputElement.LostFocusEvent, OnLostFocus, handledEventsToo: true);
        window.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        if (window is WindowBase own) own.Deactivated += OnDeactivated;
    }

    public static bool GetIsEnabled(TopLevel window) => window.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(TopLevel window, bool value) => window.SetValue(IsEnabledProperty, value);

    private void Stop()
    {
        window.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
        window.RemoveHandler(InputElement.LostFocusEvent, OnLostFocus);
        window.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        if (window is WindowBase own) own.Deactivated -= OnDeactivated;
    }

    private static TooltipKeys? KeysOf(Control control)
    {
        var root = TopLevel.GetTopLevel(control);
        while (root is PopupRoot popup) root = popup.ParentTopLevel;
        return root?.GetValue(KeysProperty);
    }

    private static void Place(Control control)
    {
        foreach (var value in control.GetValue(PlacedProperty) ?? []) value.Dispose();
        control.ClearValue(PlacedProperty);
        if (KeysOf(control) is null) return;
        List<IDisposable?> placed = [];
        if (!control.IsSet(ToolTip.PlacementProperty)) placed.Add(control.SetValue(ToolTip.PlacementProperty, PlacementMode.Bottom, BindingPriority.Style));
        // Avalonia's offset is for the pointer. ShadowRoom keeps the distance to a control.
        if (!control.IsSet(ToolTip.VerticalOffsetProperty) && ToolTip.GetPlacement(control) != PlacementMode.Pointer)
        {
            placed.Add(control.SetValue(ToolTip.VerticalOffsetProperty, 0, BindingPriority.Style));
        }
        control.SetValue(PlacedProperty, [.. placed.OfType<IDisposable>()]);
    }

    private static void OnIsOpenChanged(Control control)
    {
        if (ToolTip.GetIsOpen(control))
        {
            if (KeysOf(control) is not { } keys || keys.open.Contains(control)) return;
            keys.open.Add(control);
            control.SetValue(OpenInProperty, keys);
        }
        else if (control.GetValue(OpenInProperty) is { } keys)
        {
            keys.open.Remove(control);
            if (keys.focused == control) keys.focused = null;
            control.ClearValue(OpenInProperty);
        }
    }

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.NavigationMethod is not (NavigationMethod.Tab or NavigationMethod.Directional) || HostOf(e.Source) is not { } host) return;
        if (!ToolTip.GetIsOpen(host)) host.SetCurrentValue(ToolTip.IsOpenProperty, true);
        // The app can refuse it in ToolTipOpening.
        if (ToolTip.GetIsOpen(host)) focused = host;
    }

    private void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (focused is null || HostOf(e.NewFocusedElement) == focused) return;
        // While the pointer is on the control, it keeps the tooltip.
        if (focused.IsPointerOver) focused = null;
        else CloseFocused();
    }

    private void OnDeactivated(object? sender, EventArgs e) => CloseFocused();

    private void CloseFocused()
    {
        if (focused is { } host) host.SetCurrentValue(ToolTip.IsOpenProperty, false);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None) return;
        // One that the app opens and closes itself stays.
        foreach (var host in open.Where(ToolTip.GetServiceEnabled).ToList())
        {
            host.SetCurrentValue(ToolTip.IsOpenProperty, false);
            e.Handled = true;
        }
    }

    /// <summary>The control whose tooltip belongs to a focused part: the part, or the control that has it in its template, such as a number input round its text box.</summary>
    private static Control? HostOf(object? part)
    {
        for (var at = part as StyledElement; at is not null; at = at.TemplatedParent as StyledElement)
        {
            if (at is Control control && ToolTip.GetTip(control) is not null) return ToolTip.GetServiceEnabled(control) ? control : null;
        }
        return null;
    }
}
