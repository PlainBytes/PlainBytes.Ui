using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>Passes the focus of a control on to the TextBox in it, where the keys work. A click on its label focuses the control itself.</summary>
internal static class InnerFocus
{
    public static readonly AttachedProperty<bool> IsPassedProperty =
        AvaloniaProperty.RegisterAttached<TemplatedControl, bool>("IsPassed", typeof(InnerFocus));

    static InnerFocus() => IsPassedProperty.Changed.AddClassHandler<TemplatedControl>((control, e) =>
    {
        control.GotFocus -= OnGotFocus;
        if (e.NewValue is true) control.GotFocus += OnGotFocus;
    });

    public static bool GetIsPassed(TemplatedControl control) => control.GetValue(IsPassedProperty);

    public static void SetIsPassed(TemplatedControl control, bool value) => control.SetValue(IsPassedProperty, value);

    private static void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source == sender) ((TemplatedControl)sender!).GetVisualDescendants().OfType<TextBox>().FirstOrDefault()?.Focus(e.NavigationMethod);
    }
}
