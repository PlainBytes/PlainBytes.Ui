using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace PlainBytes.Ui;

/// <summary>
/// What a stock TreeView leaves out. Up and down go to the next row in sight, also past a disabled one, and Home and End
/// to the first and last. Shutting a folder round the selected row selects the folder, and focuses it when the focus was
/// inside: Tab goes to the selected row only, so it would get stuck before the tree while that row can't be seen.
/// </summary>
internal sealed class TreeKeys
{
    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<TreeKeys, TreeView, bool>("IsOn");

    /// <summary>The control in the tree that has the focus, or had it until it was hidden.</summary>
    private static readonly AttachedProperty<Focused?> FocusedProperty =
        AvaloniaProperty.RegisterAttached<TreeKeys, TreeView, Focused?>("Focused");

    static TreeKeys()
    {
        // On the rows, because the tree handles the arrow keys itself when they get to it.
        InputElement.KeyDownEvent.AddClassHandler<TreeViewItem>(OnKeyDown);
        IsOnProperty.Changed.AddClassHandler<TreeView>((tree, change) =>
        {
            tree.RemoveHandler(TreeViewItem.CollapsedEvent, OnCollapsed);
            tree.GotFocus -= OnGotFocus;
            tree.LostFocus -= OnLostFocus;
            if (change.NewValue is not true) return;
            tree.AddHandler(TreeViewItem.CollapsedEvent, OnCollapsed);
            tree.GotFocus += OnGotFocus;
            tree.LostFocus += OnLostFocus;
        });
    }

    public static bool GetIsOn(TreeView tree) => tree.GetValue(IsOnProperty);

    public static void SetIsOn(TreeView tree, bool value) => tree.SetValue(IsOnProperty, value);

    private static void OnKeyDown(TreeViewItem row, KeyEventArgs e)
    {
        // A control in a row keeps its keys.
        if (e.Source != row || e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        if (row.FindLogicalAncestorOfType<TreeView>() is not { } tree || !GetIsOn(tree)) return;
        if (e.Key is not (Key.Home or Key.End) && (e.Key is not (Key.Up or Key.Down) || tree.SelectedItem is null)) return;

        var rows = RowsIn(tree).ToList();
        var at = rows.IndexOf(row);
        var to = e.Key switch { Key.Home => 0, Key.End => rows.Count - 1, Key.Up => at - 1, _ => at + 1 };
        if (at < 0 || to < 0 || to >= rows.Count) return;
        // The tree selects the row that gets the focus this way.
        e.Handled = rows[to].Focus(NavigationMethod.Directional, e.KeyModifiers);
    }

    /// <summary>The rows in sight that can be used, from top to bottom.</summary>
    private static IEnumerable<TreeViewItem> RowsIn(ItemsControl parent)
    {
        for (var i = 0; i < parent.ItemCount; i++)
        {
            if (parent.ContainerFromIndex(i) is not TreeViewItem { IsVisible: true, IsEnabled: true } row) continue;
            yield return row;
            if (!row.IsExpanded) continue;
            foreach (var inside in RowsIn(row)) yield return inside;
        }
    }

    private static void OnCollapsed(object? sender, RoutedEventArgs e)
    {
        var tree = (TreeView)sender!;
        if (e.Source is not TreeViewItem folder) return;

        var hidden = tree.SelectedItems.Cast<object>().Where(item => tree.TreeContainerFromItem(item) is { } row && folder.IsLogicalAncestorOf(row)).ToList();
        if (hidden.Count > 0 && hidden.Count == tree.SelectedItems.Count) tree.SelectedItem = tree.TreeItemFromContainer(folder);
        else foreach (var item in hidden) tree.SelectedItems.Remove(item);

        // Null when the focus is gone with the row, and not when the app put it somewhere else.
        if (tree.GetValue(FocusedProperty) is not { } last || !folder.IsLogicalAncestorOf(last.Control)) return;
        if (TopLevel.GetTopLevel(tree)?.FocusManager?.GetFocusedElement() is { } now && now != last.Control) return;
        folder.Focus(last.ShowsRing ? NavigationMethod.Tab : NavigationMethod.Unspecified);
    }

    private static void OnGotFocus(object? sender, RoutedEventArgs e) =>
        ((TreeView)sender!).SetValue(FocusedProperty, e.Source is Control control ? new Focused(control, control.Classes.Contains(":focus-visible")) : null);

    private static void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.NewFocusedElement is not null) ((TreeView)sender!).SetValue(FocusedProperty, null);
    }

    private sealed record Focused(Control Control, bool ShowsRing);
}
