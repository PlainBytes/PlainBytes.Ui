using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace PlainBytes.Ui;

/// <summary>
/// The line height of a text, from its own font size and the size and the line height of a type style. As in CSS, where
/// it is a ratio, a text with another size keeps its lines apart and isn't cut. Set it on a text, and never on a control
/// that other content inherits it from.
/// </summary>
internal sealed class LineHeights : IMultiValueConverter
{
    public static LineHeights Scaled { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) => values switch
    {
        [double size, double styleSize, double styleLine] when size == styleSize => styleLine,
        [double size, double styleSize, double styleLine] when styleSize > 0 => size * styleLine / styleSize,
        _ => AvaloniaProperty.UnsetValue,
    };
}
