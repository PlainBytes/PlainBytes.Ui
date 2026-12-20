using Avalonia.Controls;
using Avalonia.Interactivity;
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

    private async void OpenDialog(object? sender, RoutedEventArgs e)
    {
        var keep = new Button { Content = "Keep run", IsCancel = true };
        var delete = new Button { Content = "Delete run", Classes = { "danger-fill" } };
        var dialog = new Window
        {
            Classes = { "dialog" },
            Title = "Delete this run?",
            // A window doesn't take the theme of its owner.
            RequestedThemeVariant = RequestedThemeVariant,
            Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "Its log, artifacts and worktree branch will be removed. This can't be undone." },
                    new StackPanel { Classes = { "actions" }, Children = { keep, delete } },
                },
            },
        };
        keep.Click += (_, _) => dialog.Close(false);
        delete.Click += (_, _) => dialog.Close(true);
        await dialog.ShowDialog<bool>(this);
    }

    private void ChangeTheme(object? sender, SelectionChangedEventArgs e)
    {
        if (Themes.SelectedItem is ListBoxItem { Tag: ThemeVariant variant }) RequestedThemeVariant = variant;
    }
}
