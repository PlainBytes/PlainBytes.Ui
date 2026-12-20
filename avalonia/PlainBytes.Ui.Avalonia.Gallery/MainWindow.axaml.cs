using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;

namespace PlainBytes.Ui.Gallery;

/// <summary>An app shell with a page for each group of components, in the system's theme or a fixed one.</summary>
public partial class MainWindow : Window
{
    private const string Frame = "M0 0M24 24M8.25 3.75L2.75 3.75L2.75 20.25L21.25 20.25L21.25 3.75L8.25 3.75ZM8.25 5.25L4.25 5.25L4.25 18.75L8.25 18.75L8.25 5.25ZM9.75 18.75L19.75 18.75L19.75 5.25L9.75 5.25L9.75 18.75Z";

    private static readonly Geometry CollapseData = Geometry.Parse(Frame + "M13.56 12L16.06 9.5L15 8.44L11.44 12L15 15.56L16.06 14.5L13.56 12Z");
    private static readonly Geometry ExpandData = Geometry.Parse(Frame + "M15.94 12L13.44 9.5L14.5 8.44L18.06 12L14.5 15.56L13.44 14.5L15.94 12Z");

    public MainWindow()
    {
        InitializeComponent();
        Pages.ItemsSource = SampleGroup.All.Select((group, index) => new GalleryPage(group, isCurrent: index == 0)).ToList();
        Show(SampleGroup.All[0]);
        Shell.PropertyChanged += (_, change) =>
        {
            if (change.Property == SplitView.IsPaneOpenProperty) NameCollapse();
        };
        NameCollapse();
        NameTheme("System");
        // A tree brings its selected row into view when it is shown. Only the focus may scroll the page.
        Sections.AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled |= !Sections.IsKeyboardFocusWithin);
    }

    private void ShowPage(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true, DataContext: GalleryPage page } && Heading.Text != page.Group.Name) Show(page.Group);
    }

    private void Show(SampleGroup group)
    {
        Heading.Text = group.Name;
        Facts.Text = group.Components.Count == 1 ? "1 component" : $"{group.Components.Count} components";
        Sections.ItemsSource = group.Components.Select(component =>
        {
            var sample = Samples.Load(component);
            // The dialog's scrim reaches over the edge of its preview. Here it would cover the heading.
            if (sample.Margin.Top < 0) sample.Margin = default;
            return new GallerySection(component, sample);
        }).ToList();
        Scroller.Offset = default;
    }

    private void CollapseSidebar(object? sender, RoutedEventArgs e) => Shell.IsPaneOpen = !Shell.IsPaneOpen;

    private void NameCollapse()
    {
        var name = Shell.IsPaneOpen ? "Collapse sidebar" : "Expand sidebar";
        CollapseLabel.Text = name;
        CollapseIcon.Data = Shell.IsPaneOpen ? CollapseData : ExpandData;
        AutomationProperties.SetName(Collapse, name);
        ToolTip.SetTip(Collapse, name);
    }

    private void ChangeTheme(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: ThemeVariant variant, Header: string name }) return;
        RequestedThemeVariant = variant;
        NameTheme(name);
    }

    private void NameTheme(string name)
    {
        ThemeName.Text = $"{name} theme";
        AutomationProperties.SetName(ThemeSwitcher, $"Theme, {name}");
        ToolTip.SetTip(ThemeSwitcher, $"Theme, {name}");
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
}
