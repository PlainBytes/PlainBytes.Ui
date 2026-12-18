using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using PlainBytes.Ui.Tests;

[assembly: AvaloniaTestApplication(typeof(App))]

namespace PlainBytes.Ui.Tests;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    // Skia, not the headless drawing stub, so the bundled fonts load as they do in an app.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
