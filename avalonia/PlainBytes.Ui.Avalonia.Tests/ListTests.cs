using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class ListTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_plain_list_has_rows_that_show_their_state(string variant)
    {
        var list = new ListBox { ItemsSource = new[] { "a", "b", "c" }, SelectedIndex = 1 };
        using var scene = new Scene(list, variant);
        Assert.All(Rows(list), row => Assert.Equal(32, row.Bounds.Height));
        Assert.Equal(Colors.Transparent, ColourOf(list.Background));
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush", variant).Color, Ground(Rows(list)[1]));
        scene.Window.MouseMove(Rows(list)[2].TranslatePoint(new Point(20, 10), scene.Window)!.Value);
        scene.Settle();
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceHoverBrush", variant).Color, Ground(Rows(list)[2]));
        Assert.Equal(Colors.Transparent, Ground(Rows(list)[0]));
        // The selected row stays so under the pointer, as on the web.
        scene.Window.MouseMove(Rows(list)[1].TranslatePoint(new Point(20, 10), scene.Window)!.Value);
        scene.Settle();
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush", variant).Color, Ground(Rows(list)[1]));
    }

    [AvaloniaFact]
    public void The_list_is_one_tab_stop()
    {
        var (before, list, after) = (new Button(), new ListBox { ItemsSource = new[] { "a", "b", "c" }, SelectedIndex = 1 }, new Button());
        using var scene = new Scene(new StackPanel { Children = { before, list, after } });
        before.Focus();
        scene.Press(PhysicalKey.Tab);
        Assert.True(Rows(list)[1].IsFocused);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal(2, list.SelectedIndex);
        scene.Press(PhysicalKey.Tab);
        Assert.True(after.IsFocused);
        scene.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.True(Rows(list)[2].IsFocused);
        scene.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.True(before.IsFocused);
    }

    [AvaloniaFact]
    public void Shift_and_select_all_select_more_than_one()
    {
        var list = new ListBox { ItemsSource = new[] { "a", "b", "c", "d" }, SelectionMode = SelectionMode.Multiple };
        using var scene = new Scene(list);
        Click(1);
        Click(3, RawInputModifiers.Shift);
        Assert.Equal([1, 2, 3], list.Selection.SelectedIndexes);
        Click(2, RawInputModifiers.Control);
        Assert.Equal([1, 3], list.Selection.SelectedIndexes);
        scene.Press(PhysicalKey.A, RawInputModifiers.Control);
        Assert.Equal(4, list.Selection.Count);
        Assert.All(Rows(list), row => Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush").Color, Ground(row)));

        void Click(int index, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            var at = Rows(list)[index].TranslatePoint(new Point(20, 10), scene.Window)!.Value;
            scene.Window.MouseDown(at, MouseButton.Left, modifiers);
            scene.Window.MouseUp(at, MouseButton.Left, modifiers);
            scene.Settle();
        }
    }

    [AvaloniaFact]
    public void Only_the_rows_in_view_are_built()
    {
        var list = new ListBox { ItemsSource = Enumerable.Range(0, 50_000).ToList(), Height = 320 };
        using var scene = new Scene(list);
        Assert.InRange(Rows(list).Count, 10, 40);
        list.ScrollIntoView(49_999);
        scene.Settle();
        Assert.InRange(Rows(list).Count, 10, 40);
        Assert.NotNull(list.ContainerFromIndex(49_999));
    }

    [AvaloniaFact]
    public void Lines_that_an_app_puts_between_the_rows_show()
    {
        var list = new ListBox { ItemsSource = new[] { "a", "b" }, VerticalAlignment = VerticalAlignment.Top };
        using var scene = new Scene(list, style: new Style(x => x.OfType<ListBoxItem>())
        {
            Setters =
            {
                new Setter(TemplatedControl.BorderBrushProperty, Brushes.Red),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(0, 0, 0, 1)),
                new Setter(TemplatedControl.CornerRadiusProperty, default(CornerRadius)),
            },
        });
        var bottom = (int)Rows(list)[0].Bounds.Bottom;
        using var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(Colors.Red, Pixel(frame, 100, bottom - 1));
        Assert.Equal(Colors.Red, Pixel(frame, 0, bottom - 1));
        Assert.NotEqual(Colors.Red, Pixel(frame, 100, bottom));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_ring_shows_in_full_inside_the_row(string variant)
    {
        var list = new ListBox { ItemsSource = new[] { "a", "b" }, Width = 200, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        using var scene = new Scene(list, variant);
        Rows(list)[0].Focus(NavigationMethod.Tab);
        scene.Settle();
        using var frame = scene.Window.CaptureRenderedFrame()!;
        var indigo = Resource<ISolidColorBrush>("IndigoBrush", variant).Color;
        Assert.All(new[] { (100, 0), (100, 1), (100, 30), (100, 31), (0, 16), (1, 16), (198, 16), (199, 16) }, at => Assert.Equal(indigo, Pixel(frame, at.Item1, at.Item2)));
        // The corners are round, as the row's are.
        Assert.All(new[] { (100, 2), (100, 29), (100, 32), (2, 16), (197, 16), (200, 16), (0, 0), (199, 31) }, at => Assert.NotEqual(indigo, Pixel(frame, at.Item1, at.Item2)));
    }

    [AvaloniaFact]
    public void A_row_has_an_icon_a_name_that_is_cut_and_a_fact()
    {
        var list = new ListBox
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = new[] { "a-very-long-mediator-name.axaml.cs" },
            ItemTemplate = new FuncDataTemplate<string>((name, _) => new Grid
            {
                Classes = { "row" },
                ColumnDefinitions = new("Auto,*,Auto"),
                Children = { new PathIcon(), new TextBlock { Classes = { "file" }, Text = name }, new TextBlock { Classes = { "facts" }, Text = "2 KB" } },
            }),
        };
        using var scene = new Scene(list);
        var grid = list.GetVisualDescendants().OfType<Grid>().Single(part => part.Classes.Contains("row"));
        var (icon, name, fact) = (grid.Children[0], (TextBlock)grid.Children[1], grid.Children[2]);
        Assert.Equal(new Rect(0, 8, 16, 16), icon.Bounds.Translate(new Vector(0, grid.TranslatePoint(default, Rows(list)[0])!.Value.Y)));
        Assert.Equal(26, name.Bounds.X);
        Assert.Equal(184, fact.Bounds.Right, 1d);
        Assert.EndsWith("e.axaml.cs", string.Concat(name.TextLayout.TextLines[0].TextRuns.Select(run => run.Text.ToString())));
        scene.Window.FlowDirection = FlowDirection.RightToLeft;
        scene.Settle();
        Assert.True(icon.TranslatePoint(default, scene.Window)!.Value.X > fact.TranslatePoint(default, scene.Window)!.Value.X);
    }

    [AvaloniaFact]
    public void Large_text_in_a_row_is_not_cut()
    {
        var text = new TextBlock { Text = "Large", FontSize = 32 };
        var list = new ListBox { Items = { new ListBoxItem { Content = new Border { Child = text } } } };
        using var scene = new Scene(list);
        Assert.True(text.Bounds.Height >= 32);
        Assert.True(Rows(list)[0].Bounds.Height >= text.Bounds.Height);
    }

    [AvaloniaFact]
    public void A_list_in_the_template_of_an_app_and_shown_again_keeps_what_is_set()
    {
        var host = new ContentControl
        {
            Template = new FuncControlTemplate<ContentControl>((_, _) => new ListBox
            {
                [!TemplatedControl.BackgroundProperty] = new TemplateBinding(TemplatedControl.BackgroundProperty),
                ItemsSource = new[] { "a", "b" },
                SelectedIndex = 1,
            }),
            Background = Brushes.Red,
        };
        var tabs = new TabControl { ItemsSource = new[] { new TabItem { Header = "one", Content = host }, new TabItem { Header = "two" } } };
        using var scene = new Scene(tabs);
        foreach (var index in new[] { 1, 0 })
        {
            tabs.SelectedIndex = index;
            scene.Settle();
        }
        var list = scene.Window.GetVisualDescendants().OfType<ListBox>().Single();
        Assert.Equal(Colors.Red, ColourOf(list.Background));
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush").Color, Ground(Rows(list)[1]));
    }

    [AvaloniaFact]
    public void The_suggestions_of_a_box_can_be_chosen()
    {
        var box = new AutoCompleteBox { ItemsSource = new[] { "apple", "apricot", "banana" }, MinimumPrefixLength = 1, MinimumPopulateDelay = TimeSpan.Zero, FilterMode = AutoCompleteFilterMode.StartsWith };
        using var scene = new Scene(new StackPanel { Children = { box } });
        box.Focus();
        scene.Window.KeyTextInput("ap");
        scene.Settle();
        Assert.True(box.IsDropDownOpen);
        var list = Open<ListBox>(scene.Window);
        Assert.Equal(["apple", "apricot"], Rows(list).Select(row => row.Content));
        Assert.All(Rows(list), row => Assert.Equal(32, row.Bounds.Height));
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal(Resource<ISolidColorBrush>("SurfaceSelectedBrush").Color, Ground(Rows(list)[0]));
        scene.Press(PhysicalKey.Enter);
        Assert.Equal("apple", box.Text);
        Assert.False(box.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void The_pickers_keep_the_rows_of_Fluent()
    {
        foreach (var picker in new TemplatedControl[] { new DatePicker { SelectedDate = new DateTimeOffset(2026, 3, 12, 0, 0, 0, TimeSpan.Zero) }, new TimePicker { SelectedTime = new TimeSpan(13, 0, 0) } })
        {
            using var scene = new Scene(new StackPanel { Children = { picker } });
            picker.GetVisualDescendants().OfType<Button>().First().RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            scene.Settle();
            var panels = OpenAll<DateTimePickerPanel>(scene.Window).Where(panel => panel.IsEffectivelyVisible).ToList();
            Assert.NotEmpty(panels);
            foreach (var panel in panels)
            {
                var rows = panel.Children.OfType<ListBoxItem>().ToList();
                Assert.NotEmpty(rows);
                Assert.All(rows, row => Assert.Equal(panel.ItemHeight, row.Bounds.Height));
                // The item theme of the pickers is based on Fluent's own rows, and not on those of a list.
                Assert.All(rows, row => Assert.True(row.Theme is { BasedOn: { } basis } && basis != ListRow()));
                Assert.All(rows, row => Assert.Equal(0, row.MinHeight));
                Assert.All(rows, row => Assert.Equal(default, row.CornerRadius));
                // The band behind the selected row is the picker's own.
                Assert.All(rows.Where(row => row.IsSelected), row => Assert.Equal(Colors.Transparent, Ground(row)));
            }
        }
    }

    [AvaloniaFact]
    public void A_pips_pager_and_a_combo_box_stay_as_they_are()
    {
        var pager = new PipsPager { NumberOfPages = 5 };
        var combo = new ComboBox { ItemsSource = new[] { "a", "b" }, SelectedIndex = 0 };
        using var scene = new Scene(new StackPanel { Children = { pager, combo } });
        var pips = pager.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        Assert.Equal(5, pips.Count);
        Assert.All(pips, pip => Assert.Equal((Resource<double>("PipsPagerItemWidth"), Resource<double>("PipsPagerItemHeight")), (pip.Bounds.Width, pip.Bounds.Height)));
        var at = pips[2].TranslatePoint(new Point(pips[2].Bounds.Width / 2, pips[2].Bounds.Height / 2), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Window.MouseUp(at, MouseButton.Left);
        scene.Settle();
        Assert.Equal(2, pager.SelectedPageIndex);

        combo.IsDropDownOpen = true;
        scene.Settle();
        Assert.Empty(OpenAll<ListBoxItem>(scene.Window).Where(row => row is not ComboBoxItem).Except(pips));
        Assert.Equal(2, OpenAll<ComboBoxItem>(scene.Window).Count());
    }

    private static object? ListRow() => Application.Current!.TryGetResource(typeof(ListBoxItem), ThemeVariant.Light, out var theme) ? theme : null;

    private static List<ListBoxItem> Rows(ListBox list) => [.. list.GetVisualDescendants().OfType<ListBoxItem>().Where(row => row.IsVisible).OrderBy(row => row.Bounds.Y)];

    private static Color Ground(ListBoxItem row) => ColourOf(row.GetVisualDescendants().OfType<ContentPresenter>().First(part => part.TemplatedParent == row).Background);

    /// <summary>The controls of a type in the window and its open popups.</summary>
    private static IEnumerable<T> OpenAll<T>(Window window) where T : Control
    {
        var popups = window.GetVisualDescendants().OfType<Control>().SelectMany(control => control.GetVisualDescendants().OfType<Popup>().Append(FlyoutPopup(control))).OfType<Popup>();
        return popups.Where(popup => popup.IsOpen).Select(popup => popup.Child).OfType<Control>().Distinct()
            .SelectMany(child => child.GetSelfAndVisualDescendants().OfType<T>())
            .Concat(window.GetVisualDescendants().OfType<T>()).Distinct();

        static Popup? FlyoutPopup(Control control) => control as Popup;
    }

    private static T Open<T>(Window window) where T : Control => OpenAll<T>(window).Single();

    private sealed class Scene : IDisposable
    {
        public Scene(Control content, string variant = "Light", Style? style = null)
        {
            Window = new Window { Content = content, Width = 400, Height = 400, RequestedThemeVariant = Variant(variant) };
            if (style is not null) Window.Styles.Add(style);
            Window.Show();
            Settle();
        }

        public Window Window { get; }

        public void Settle()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Settle();
        }

        public void Dispose() => Window.Close();
    }
}
