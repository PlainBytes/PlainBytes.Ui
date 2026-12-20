using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace PlainBytes.Ui;

/// <summary>
/// For a ScrollViewer round a SelectableTextBlock, which has the focus and takes the keys for selecting. The arrow keys,
/// Home and End scroll, and the viewer has <c>:text-focus-visible</c> while the text has the focus from the keyboard, so
/// its ring goes round the part that shows and not round the whole text.
/// </summary>
internal sealed class ScrollerFocus
{
    private const string TextFocusVisible = ":text-focus-visible";

    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<ScrollerFocus, ScrollViewer, bool>("IsOn");

    static ScrollerFocus() => IsOnProperty.Changed.AddClassHandler<ScrollViewer>((scroller, change) =>
    {
        scroller.GotFocus -= OnGotFocus;
        scroller.LostFocus -= OnLostFocus;
        scroller.KeyDown -= OnKeyDown;
        scroller.DetachedFromVisualTree -= OnDetached;
        if (change.NewValue is not true) return;
        scroller.GotFocus += OnGotFocus;
        scroller.LostFocus += OnLostFocus;
        scroller.KeyDown += OnKeyDown;
        scroller.DetachedFromVisualTree += OnDetached;
    });

    public static bool GetIsOn(ScrollViewer scroller) => scroller.GetValue(IsOnProperty);

    public static void SetIsOn(ScrollViewer scroller, bool value) => scroller.SetValue(IsOnProperty, value);

    private static void OnGotFocus(object? sender, RoutedEventArgs e) =>
        Set(sender, e.Source is SelectableTextBlock text && text.Classes.Contains(":focus-visible"));

    private static void OnLostFocus(object? sender, RoutedEventArgs e) => Set(sender, false);

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Set(sender, false);

    private static void Set(object? sender, bool value) => ((IPseudoClasses)((ScrollViewer)sender!).Classes).Set(TextFocusVisible, value);

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var scroller = (ScrollViewer)sender!;
        if (e.KeyModifiers != KeyModifiers.None || e.Source is not SelectableTextBlock) return;
        // A key that has nothing to scroll is left to what is around it.
        var (isWide, isHigh) = (scroller.ScrollBarMaximum.X > 0, scroller.ScrollBarMaximum.Y > 0);
        switch (e.Key)
        {
            case Key.Left when isWide: scroller.LineLeft(); break;
            case Key.Right when isWide: scroller.LineRight(); break;
            case Key.Up when isHigh: scroller.LineUp(); break;
            case Key.Down when isHigh: scroller.LineDown(); break;
            case Key.Home when isHigh: scroller.ScrollToHome(); break;
            case Key.End when isHigh: scroller.ScrollToEnd(); break;
            case Key.Home when isWide: scroller.SetCurrentValue(ScrollViewer.OffsetProperty, scroller.Offset.WithX(0)); break;
            case Key.End when isWide: scroller.SetCurrentValue(ScrollViewer.OffsetProperty, scroller.Offset.WithX(scroller.ScrollBarMaximum.X)); break;
            default: return;
        }
        e.Handled = true;
    }
}
