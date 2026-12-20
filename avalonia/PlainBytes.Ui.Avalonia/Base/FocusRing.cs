using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace PlainBytes.Ui;

/// <summary>
/// The corners of the focus ring, from the control's corners, the ring's offset and its width. The ring keeps its
/// distance around a rounded corner, and stays square around a square one, as a browser draws an outline. Without an
/// offset, the ring hugs the edge, as it does on an input.
/// </summary>
internal sealed class FocusRing : IMultiValueConverter
{
    public static FocusRing Corners { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var (control, distance) = values switch
        {
            [CornerRadius corners, double width] => (corners, width),
            [CornerRadius corners, double offset, double width] => (corners, offset + width),
            _ => (default, double.NaN),
        };
        if (double.IsNaN(distance)) return AvaloniaProperty.UnsetValue;
        return new CornerRadius(Around(control.TopLeft), Around(control.TopRight), Around(control.BottomRight), Around(control.BottomLeft));

        double Around(double radius) => radius > 0 ? radius + distance : 0;
    }
}
