using Avalonia.Controls;
using Avalonia.Styling;

namespace PlainBytes.Ui.Gallery;

/// <summary>Shows the sample of the component chosen in the list, in the system's theme or a fixed one.</summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Components.ItemsSource = Samples.Components;
        Components.SelectedIndex = 0;
        Themes.SelectedIndex = 0;
    }

    private void ShowSample(object? sender, SelectionChangedEventArgs e)
    {
        if (Components.SelectedItem is not string component) return;
        Heading.Text = component;
        Sample.Content = Samples.Load(component);
        Scroller.Offset = default;
    }

    private void ChangeTheme(object? sender, SelectionChangedEventArgs e)
    {
        if (Themes.SelectedItem is ListBoxItem { Tag: ThemeVariant variant }) RequestedThemeVariant = variant;
    }
}
