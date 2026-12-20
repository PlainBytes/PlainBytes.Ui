using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Layout;

namespace PlainBytes.Ui;

/// <summary>
/// The margin of a slider's filled part, from the thumb's length, the orientation and whether the direction is
/// reversed. It reaches half the thumb further than its side of the track, so nothing shows at the thumb's corners.
/// </summary>
internal sealed class SliderFill : IMultiValueConverter
{
    public static SliderFill Margin { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [double thumb, Orientation orientation, bool isReversed]) return AvaloniaProperty.UnsetValue;
        var under = -thumb / 2;
        return (orientation, isReversed) switch
        {
            (Orientation.Horizontal, false) => new Thickness(0, 0, under, 0),
            (Orientation.Horizontal, true) => new Thickness(under, 0, 0, 0),
            (_, false) => new Thickness(0, under, 0, 0),
            (_, true) => new Thickness(0, 0, 0, under),
        };
    }
}
