using System.Globalization;
using Avalonia.Controls.Converters;
using Avalonia.Data.Converters;

namespace PlainBytes.Ui;

/// <summary>Writes a shortcut as the web does, such as "Ctrl R" instead of "Ctrl+R". On macOS the system's symbols stay.</summary>
internal sealed class KeyText : IValueConverter
{
    private static readonly PlatformKeyGestureConverter s_platform = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (s_platform.Convert(value, typeof(string), parameter, culture) is not string { Length: > 0 } text) return null;
        // The last one can be the key itself, as in "Ctrl++".
        return text[..^1].Replace('+', ' ') + text[^1];
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
