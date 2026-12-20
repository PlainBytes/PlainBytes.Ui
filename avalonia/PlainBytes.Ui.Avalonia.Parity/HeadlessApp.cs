using Avalonia;
using Avalonia.Headless;
using PlainBytes.Ui.Gallery;

namespace PlainBytes.Ui.ParityCheck;

/// <summary>The gallery app without a desktop, drawn by Skia so the bundled fonts load as they do in an app.</summary>
internal static class HeadlessApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
