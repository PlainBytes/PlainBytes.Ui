using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// Makes a ListBox a log: the copy keys copy the selected lines from top to bottom, the left and right arrows scroll
/// sideways, Home and End go to the first and last line, and while the reader is at the end, the list stays there as
/// lines are added or the oldest ones go. When the line with the focus goes, another one gets it, so the keys still work.
/// </summary>
internal sealed class LogLines
{
    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool>("IsOn");

    /// <summary>Whether the reader is at the end. Null until the list had its first size.</summary>
    private static readonly AttachedProperty<bool?> IsAtEndProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool?>("IsAtEnd");

    /// <summary>Whether lines came or went at the end, and the layout doesn't show it yet.</summary>
    private static readonly AttachedProperty<bool> IsMovingProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool>("IsMoving");

    /// <summary>Whether the line with the focus shows its ring.</summary>
    private static readonly AttachedProperty<bool> ShowsRingProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool>("ShowsRing");

    static LogLines()
    {
        ItemsControl.ItemCountProperty.Changed.AddClassHandler<ListBox>((list, _) => OnLinesChanged(list));
        ScrollViewer.OffsetProperty.Changed.AddClassHandler<ScrollViewer>((scroller, _) => OnOffsetChanged(scroller));
        IsOnProperty.Changed.AddClassHandler<ListBox>((list, change) =>
        {
            list.RemoveHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
            list.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
            list.RemoveHandler(InputElement.LostFocusEvent, OnLostFocus);
            list.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            if (change.NewValue is not true) return;
            list.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
            list.AddHandler(InputElement.GotFocusEvent, OnGotFocus);
            list.AddHandler(InputElement.LostFocusEvent, OnLostFocus);
            // Before the list, which selects the line again with the left and right arrows.
            list.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        });
    }

    public static bool GetIsOn(ListBox list) => list.GetValue(IsOnProperty);

    public static void SetIsOn(ListBox list, bool value) => list.SetValue(IsOnProperty, value);

    // When the oldest lines go, the scroller keeps its place by the lines in view. That isn't the reader scrolling up.
    private static void OnLinesChanged(ListBox list)
    {
        if (!GetIsOn(list) || list.GetValue(IsMovingProperty) || list.GetValue(IsAtEndProperty) != true) return;
        list.SetValue(IsMovingProperty, true);
        list.LayoutUpdated += OnLayoutUpdated;
    }

    private static void OnLayoutUpdated(object? sender, EventArgs e)
    {
        var list = (ListBox)sender!;
        list.LayoutUpdated -= OnLayoutUpdated;
        list.SetValue(IsMovingProperty, false);
        if (list.GetValue(IsAtEndProperty) == true && list.Scroll is ScrollViewer scroller) ToEnd(scroller);
    }

    // Until the layout has the new lines, only the reader scrolls.
    private static void OnOffsetChanged(ScrollViewer scroller)
    {
        if (scroller.TemplatedParent is ListBox list && list.GetValue(IsMovingProperty) && list.ItemsPanelRoot is { IsMeasureValid: false } && !IsAtEnd(scroller))
            list.SetValue(IsAtEndProperty, false);
    }

    private static bool IsAtEnd(ScrollViewer scroller, double below = 0) => scroller.Offset.Y >= scroller.ScrollBarMaximum.Y - below - 1;

    private static void ToEnd(ScrollViewer scroller) => scroller.SetCurrentValue(ScrollViewer.OffsetProperty, scroller.Offset.WithY(double.PositiveInfinity));

    private static void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        var list = (ListBox)sender!;
        // Not a scroller in a line.
        if (e.Source is not ScrollViewer scroller || scroller != list.Scroll || list.GetValue(IsMovingProperty)) return;
        var isResized = e.ExtentDelta.Y != 0 || e.ViewportDelta.Y != 0;
        // A reader who scrolls up stops it, also when a line comes at the same moment.
        if (isResized && e.OffsetDelta.Y >= 0 && list.GetValue(IsAtEndProperty) == true) ToEnd(scroller);
        // The End key and ScrollIntoView go down to the last line, and not past the space below it.
        else list.SetValue(IsAtEndProperty, IsAtEnd(scroller, e.OffsetDelta.Y > 0 ? list.Padding.Bottom : 0));
    }

    private static void OnGotFocus(object? sender, FocusChangedEventArgs e) =>
        ((ListBox)sender!).SetValue(ShowsRingProperty, e.Source is Control control && control.Classes.Contains(":focus-visible"));

    // The panel takes the line with the focus away when that line goes, and nothing has the focus then.
    private static void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        var list = (ListBox)sender!;
        if (e.NewFocusedElement is not null || e.Source is not Visual source || !IsShown(list)) return;
        // Still in the list, so the app or the system took the focus.
        if (source.FindAncestorOfType<ListBoxItem>(true) is { IsVisible: true } line && line.IsAttachedToVisualTree()) return;
        Dispatcher.UIThread.Post(() => FocusAgain(list), DispatcherPriority.Loaded);
    }

    private static bool IsShown(ListBox list) => list.IsAttachedToVisualTree() && list.IsEffectivelyVisible && list.IsEffectivelyEnabled;

    private static void FocusAgain(ListBox list)
    {
        if (!GetIsOn(list) || !IsShown(list) || list.Scroll is not ScrollViewer scroller) return;
        if (TopLevel.GetTopLevel(list) is not { } top || top is WindowBase { IsActive: false } || top.FocusManager?.GetFocusedElement() is not null) return;
        // The selected line, or the first that shows in full.
        var lines = list.GetRealizedContainers().Where(line => line.IsVisible).OrderBy(line => line.Bounds.Y).ToList();
        var selected = list.SelectedIndex < 0 ? null : list.ContainerFromIndex(list.SelectedIndex);
        if ((selected ?? lines.FirstOrDefault(line => line.Bounds.Y >= scroller.Offset.Y) ?? lines.FirstOrDefault()) is not { } next)
        {
            list.Focus();
            return;
        }
        // The reader stays where they are.
        next.AddHandler(Control.RequestBringIntoViewEvent, StayInPlace);
        next.Focus(list.GetValue(ShowsRingProperty) ? NavigationMethod.Tab : NavigationMethod.Unspecified);
        next.RemoveHandler(Control.RequestBringIntoViewEvent, StayInPlace);
    }

    private static void StayInPlace(object? sender, RequestBringIntoViewEventArgs e) => e.Handled = true;

    private static async void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var list = (ListBox)sender!;
        // A control in a line keeps its keys.
        if (e.Handled || e.Source is not (ListBox or ListBoxItem)) return;
        if (Application.Current?.PlatformSettings?.HotkeyConfiguration.Copy.Any(gesture => gesture.Matches(e)) == true)
        {
            if (list.Selection.Count == 0) return;
            e.Handled = true;
            await CopyButton.Copy(list, string.Join(Environment.NewLine, list.Selection.SelectedIndexes.Select(index => TextOf(list.ItemsView[index]))));
        }
        else if (e.Key is Key.Left or Key.Right && e.KeyModifiers == KeyModifiers.None && list.Scroll is ScrollViewer { ScrollBarMaximum.X: > 0 } scroller)
        {
            e.Handled = true;
            if (e.Key == Key.Left) scroller.LineLeft();
            else scroller.LineRight();
        }
        else if (e.Key is Key.Home or Key.End && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift && list.ItemCount > 0)
        {
            e.Handled = true;
            GoTo(list, e.Key == Key.Home ? 0 : list.ItemCount - 1, e.KeyModifiers == KeyModifiers.Shift);
        }
    }

    private static void GoTo(ListBox list, int index, bool isRange)
    {
        var selection = list.Selection;
        var from = isRange && !selection.SingleSelect && selection.AnchorIndex >= 0 ? selection.AnchorIndex : index;
        selection.BeginBatchUpdate();
        selection.Clear();
        if (from == index) selection.Select(index);
        else selection.SelectRange(from, index);
        selection.EndBatchUpdate();
        list.ScrollIntoView(index);
        list.ContainerFromIndex(index)?.Focus();
    }

    private static string? TextOf(object? line) => line switch
    {
        ContentControl item => TextOf(item.Content),
        TextBlock text => text.Inlines?.Text ?? text.Text,
        _ => line?.ToString(),
    };
}
