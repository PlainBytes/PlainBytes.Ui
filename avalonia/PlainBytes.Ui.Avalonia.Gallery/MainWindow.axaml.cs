using Avalonia.Controls;

namespace PlainBytes.Ui.Gallery;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        foreach (var component in Samples.Components)
        {
            List.Children.Add(new TextBlock { Text = component, Classes = { "heading" } });
            List.Children.Add(Samples.Load(component));
        }
    }
}
