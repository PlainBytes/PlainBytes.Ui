using Avalonia;
using Avalonia.Controls;

namespace PlainBytes.Ui.Gallery;

/// <summary>What a sample tells the parity check, which compares it with its web preview.</summary>
public static class Parity
{
    /// <summary>
    /// Marks a control that draws itself, such as a spinner. The check can't see what such a control paints, so it
    /// compares its size and its foreground with an icon of the preview.
    /// </summary>
    public static readonly AttachedProperty<bool> IsDrawingProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsDrawing", typeof(Parity));

    public static bool GetIsDrawing(Control control) => control.GetValue(IsDrawingProperty);

    public static void SetIsDrawing(Control control, bool value) => control.SetValue(IsDrawingProperty, value);
}
