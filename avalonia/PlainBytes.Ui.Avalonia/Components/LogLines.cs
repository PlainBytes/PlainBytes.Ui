using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace PlainBytes.Ui;

/// <summary>
/// Makes a ListBox a log: the copy keys copy the selected lines from top to bottom, the left and right arrows scroll
/// sideways, Home and End go to the first and last line, and while the reader is at the end, the list stays there as
/// lines are added.
/// </summary>
internal sealed class LogLines
{
    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool>("IsOn");

    /// <summary>Whether the reader is at the end. Null until the list had its first size.</summary>
    private static readonly AttachedProperty<bool?> IsAtEndProperty =
        AvaloniaProperty.RegisterAttached<LogLines, ListBox, bool?>("IsAtEnd");

    static LogLines() => IsOnProperty.Changed.AddClassHandler<ListBox>((list, change) =>
    {
        list.RemoveHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
        list.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        if (change.NewValue is not true) return;
        list.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
        // Before the list, which selects the line again with the left and right arrows.
        list.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    });

    public static bool GetIsOn(ListBox list) => list.GetValue(IsOnProperty);

    public static void SetIsOn(ListBox list, bool value) => list.SetValue(IsOnProperty, value);

    private static void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        var list = (ListBox)sender!;
        // Not a scroller in a line.
        if (e.Source is not ScrollViewer scroller || scroller != list.Scroll) return;
        var isResized = e.ExtentDelta.Y != 0 || e.ViewportDelta.Y != 0;
        // A reader who scrolls up stops it, also when a line comes at the same moment.
        if (isResized && e.OffsetDelta.Y >= 0 && list.GetValue(IsAtEndProperty) == true) scroller.SetCurrentValue(ScrollViewer.OffsetProperty, scroller.Offset.WithY(double.PositiveInfinity));
        else list.SetValue(IsAtEndProperty, scroller.Offset.Y >= scroller.ScrollBarMaximum.Y - 1);
    }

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
