using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;

namespace PlainBytes.Ui.Consumer;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
