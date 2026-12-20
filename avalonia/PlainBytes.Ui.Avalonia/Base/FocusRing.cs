using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace PlainBytes.Ui;

/// <summary>
/// The corners of the focus ring, from the control's corners, the ring's offset and its width. The ring keeps its
/// distance around a rounded corner, and stays square around a square one, as a browser draws an outline.
/// </summary>
internal sealed class FocusRing : IMultiValueConverter
{
    public static FocusRing Corners { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [CornerRadius control, double offset, double width]) return AvaloniaProperty.UnsetValue;
        return new CornerRadius(Around(control.TopLeft), Around(control.TopRight), Around(control.BottomRight), Around(control.BottomLeft));

        double Around(double radius) => radius > 0 ? radius + offset + width : 0;
    }
}
