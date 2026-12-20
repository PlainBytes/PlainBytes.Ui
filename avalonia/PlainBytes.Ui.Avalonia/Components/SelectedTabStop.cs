using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace PlainBytes.Ui;

/// <summary>
/// Keeps the one Tab stop of a strip of tabs at the selected tab. Avalonia leaves it at the old container when tabs are
/// added or removed, and Tab then goes to another tab, or nowhere when that container is gone. The theme turns it on.
/// </summary>
internal sealed class SelectedTabStop : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<SelectedTabStop, SelectingItemsControl, bool>("IsEnabled");

    private static readonly AttachedProperty<bool> IsWaitingProperty =
        AvaloniaProperty.RegisterAttached<SelectedTabStop, SelectingItemsControl, bool>("IsWaiting");

    static SelectedTabStop() => IsEnabledProperty.Changed.AddClassHandler<SelectingItemsControl>((tabs, change) =>
    {
        tabs.ContainerPrepared -= OnChanged;
        tabs.ContainerIndexChanged -= OnChanged;
        tabs.ContainerClearing -= OnChanged;
        tabs.SelectionChanged -= OnChanged;
        if (change.NewValue is not true) return;
        tabs.ContainerPrepared += OnChanged;
        tabs.ContainerIndexChanged += OnChanged;
        tabs.ContainerClearing += OnChanged;
        tabs.SelectionChanged += OnChanged;
    });

    public static bool GetIsEnabled(SelectingItemsControl tabs) => tabs.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(SelectingItemsControl tabs, bool value) => tabs.SetValue(IsEnabledProperty, value);

    /// <summary>Waits until the tabs and the selection agree again, which is before the next key.</summary>
    private static void OnChanged(object? sender, EventArgs e)
    {
        // A selection inside the content of a TabControl bubbles up to it.
        if (sender is not SelectingItemsControl tabs || e is RoutedEventArgs { Source: { } source } && source != tabs) return;
        if (tabs.GetValue(IsWaitingProperty)) return;
        tabs.SetValue(IsWaitingProperty, true);
        Dispatcher.UIThread.Post(() =>
        {
            tabs.SetValue(IsWaitingProperty, false);
            if (!GetIsEnabled(tabs)) return;
            var selected = tabs.ContainerFromIndex(tabs.SelectedIndex);
            KeyboardNavigation.SetTabOnceActiveElement(tabs, selected);
            // In a TabControl the panel of the tabs is the stop.
            if (tabs is TabControl { ItemsPanelRoot: { } panel }) KeyboardNavigation.SetTabOnceActiveElement(panel, selected);
        });
    }
}
