using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace PlainBytes.Ui;

/// <summary>
/// The PlainBytes theme. Add it to the application styles after <c>FluentTheme</c>.
/// </summary>
public class PlainBytesTheme : Styles
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlainBytesTheme"/> class.
    /// </summary>
    /// <param name="sp">The parent's service provider.</param>
    public PlainBytesTheme(IServiceProvider? sp = null)
    {
        AvaloniaXamlLoader.Load(sp, this);
    }
}
