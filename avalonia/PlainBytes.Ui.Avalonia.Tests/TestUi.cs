using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;

namespace PlainBytes.Ui.Tests;

/// <summary>What the component tests share: windows in a theme, resources, pixels and contrast.</summary>
internal static class TestUi
{
    public static ThemeVariant Variant(string name) => name switch
    {
        "Light" => ThemeVariant.Light,
        "Dark" => ThemeVariant.Dark,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    public static T Resource<T>(string key, string variant = "Light")
    {
        Assert.True(Application.Current!.TryGetResource(key, Variant(variant), out var value), $"{key} is missing");
        return Assert.IsType<T>(value, exactMatch: false);
    }

    public static Window Show(Control content, string variant, double width = 200, double height = 100)
    {
        var window = new Window { Content = content, Width = width, Height = height, RequestedThemeVariant = Variant(variant) };
        window.Show();
        return window;
    }

    public static Color Pixel(WriteableBitmap frame, Point at) => Pixel(frame, (int)at.X, (int)at.Y);

    public static Color Pixel(WriteableBitmap frame, int x, int y)
    {
        using var buffer = frame.Lock();
        var pixel = new byte[4];
        Marshal.Copy(buffer.Address + y * buffer.RowBytes + x * pixel.Length, pixel, 0, pixel.Length);
        return buffer.Format == PixelFormat.Rgba8888
            ? Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2])
            : Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    public static Color ColourOf(IBrush? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;

    /// <summary>A brush laid over an opaque colour, for Fluent's translucent neutral fills.</summary>
    public static Color Over(IBrush? brush, Color ground)
    {
        var colour = ColourOf(brush);
        var alpha = colour.A / 255d * brush!.Opacity;
        byte Mix(byte top, byte bottom) => (byte)Math.Round(top * alpha + bottom * (1 - alpha));
        return Color.FromRgb(Mix(colour.R, ground.R), Mix(colour.G, ground.G), Mix(colour.B, ground.B));
    }

    public static double Contrast(Color a, Color b)
    {
        static double Linear(byte channel) => channel / 255d is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Luminance(Color colour) => 0.2126 * Linear(colour.R) + 0.7152 * Linear(colour.G) + 0.0722 * Linear(colour.B);
        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
    }
}
