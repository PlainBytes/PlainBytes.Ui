using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class SelectTests
{
    public static TheoryData<string> Variants => ["Light", "Dark"];

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void A_select_looks_like_a_text_input_in_every_state(string variant)
    {
        WithSelect(Select(), (select, window) =>
        {
            Assert.Equal(new Size(252, Resource<double>("ControlM")), select.Bounds.Size);
            Expect("Surface", "LineStrong", "Ink", "InkMuted");
            window.MouseMove(select.TranslatePoint(new Point(20, 10), window)!.Value);
            Expect("Surface", "InkMuted", "Ink", "InkMuted");
            window.MouseMove(default);
            select.Focus(NavigationMethod.Tab);
            Expect("Surface", "Indigo", "Ink", "InkMuted");
            Assert.True(Part<Border>(select, "Ring").IsVisible);
            DataValidationErrors.SetError(select, new DataValidationException("Pick another"));
            Expect("Surface", "SignalFail", "Ink", "InkMuted");
            select.IsEnabled = false;
            Expect("SurfaceSunken", "Line", "InkMuted", "LineStrong");

            void Expect(string fill, string edge, string text, string chevron)
            {
                var box = Part<Border>(select, "PART_BorderElement");
                Assert.Equal(Resource<Color>(fill, variant), ColourOf(box.Background));
                Assert.Equal(Resource<Color>(edge, variant), ColourOf(box.BorderBrush));
                Assert.Equal(Resource<Color>(text, variant), ColourOf(select.Foreground));
                Assert.Equal(Resource<Color>(chevron, variant), ColourOf(Part<Avalonia.Controls.Shapes.Path>(select, "Chevron").Fill));
            }
        }, variant);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_list_and_its_rows_use_the_tokens(string variant)
    {
        WithSelect(Select(), (select, window) =>
        {
            Open(select, window);
            var list = Part<Border>(window, "PopupBorder");
            Assert.Equal(Resource<Color>("SurfaceRaised", variant), ColourOf(list.Background));
            Assert.Equal(Resource<Color>("Line", variant), ColourOf(list.BorderBrush));
            Assert.Equal(Resource<CornerRadius>("RadiusL"), list.CornerRadius);
            Assert.Equal(select.Bounds.Width, list.Bounds.Width);

            var rows = Rows(select);
            Assert.All(rows, row => Assert.Equal(Resource<double>("ControlM"), row.Bounds.Height));
            window.MouseMove(rows[2].TranslatePoint(new Point(20, 10), window)!.Value);
            Assert.Equal(Resource<Color>("SurfaceSelected", variant), ColourOf(rows[0].Background));
            Assert.Equal(Colors.Transparent, ColourOf(rows[1].Background));
            Assert.Equal(Resource<Color>("SurfaceHover", variant), ColourOf(rows[2].Background));
        }, variant);
    }

    [AvaloniaFact]
    public void The_keys_change_the_choice_and_open_and_close_the_list()
    {
        WithSelect(Select(), (select, window) =>
        {
            select.Focus(NavigationMethod.Tab);
            Press(PhysicalKey.ArrowDown);
            Assert.Equal((1, false), (select.SelectedIndex, select.IsDropDownOpen));
            Press(PhysicalKey.ArrowUp);
            Assert.Equal(0, select.SelectedIndex);

            foreach (var (key, modifiers) in new[] { (PhysicalKey.Enter, RawInputModifiers.None), (PhysicalKey.Space, RawInputModifiers.None), (PhysicalKey.F4, RawInputModifiers.None), (PhysicalKey.ArrowDown, RawInputModifiers.Alt) })
            {
                Press(key, modifiers);
                Assert.True(select.IsDropDownOpen, $"{key} doesn't open the list");
                Press(PhysicalKey.Escape);
                Assert.False(select.IsDropDownOpen);
                Assert.True(select.IsFocused);
                Assert.Equal(0, select.SelectedIndex);
            }

            Press(PhysicalKey.Enter);
            Press(PhysicalKey.ArrowDown);
            Press(PhysicalKey.ArrowDown);
            Press(PhysicalKey.Enter);
            Assert.Equal((2, false), (select.SelectedIndex, select.IsDropDownOpen));

            void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None) => window.KeyPressQwerty(key, modifiers);
        });
    }

    [AvaloniaFact]
    public void A_click_opens_the_list_and_picks_a_row()
    {
        WithSelect(Select(), (select, window) =>
        {
            Click(select);
            Assert.True(select.IsDropDownOpen);
            Click(Rows(select)[1]);
            Assert.Equal(("develop", false), (select.SelectedItem, select.IsDropDownOpen));

            void Click(Control control)
            {
                window.UpdateLayout();
                var at = control.TranslatePoint(new Point(20, 10), window)!.Value;
                window.MouseDown(at, MouseButton.Left);
                window.MouseUp(at, MouseButton.Left);
            }
        });
    }

    [AvaloniaFact]
    public void Typing_finds_an_item_and_a_long_list_builds_only_the_rows_in_view()
    {
        var select = new ComboBox { ItemsSource = Enumerable.Range(1, 5000).Select(item => $"Item {item}").ToList(), SelectedIndex = 0 };
        WithSelect(select, (_, window) =>
        {
            select.Focus(NavigationMethod.Tab);
            window.KeyTextInput("Item 42");
            Assert.Equal("Item 42", select.SelectedItem);

            Open(select, window);
            Assert.Equal(Resource<double>("FieldListHeight"), Part<Border>(window, "PopupBorder").Bounds.Height);
            Assert.InRange(Rows(select).Count, 10, 40);
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            window.UpdateLayout();
            Assert.InRange(Rows(select).Count, 10, 40);
            Assert.Contains(Rows(select), row => Equals(row.Content, "Item 5000"));
        }, height: 500);
    }

    [AvaloniaTheory]
    [InlineData(VerticalAlignment.Top)]
    [InlineData(VerticalAlignment.Bottom)]
    public void The_list_keeps_its_gap_above_and_below(VerticalAlignment place)
    {
        var select = Select();
        select.VerticalAlignment = place;
        WithSelect(select, (_, window) =>
        {
            Open(select, window);
            var box = Area(select);
            var list = Area(Part<Border>(window, "PopupBorder"));
            var gap = place == VerticalAlignment.Top ? list.Top - box.Bottom : box.Top - list.Bottom;
            Assert.Equal(Resource<double>("Space1"), gap);
            Assert.Equal(box.Left, list.Left);

            Rect Area(Visual part) => new(part.TranslatePoint(default, window)!.Value, part.Bounds.Size);
        });
    }

    [AvaloniaFact]
    public void The_placeholder_shows_without_a_choice()
    {
        var select = new ComboBox { ItemsSource = new[] { "iterate" }, PlaceholderText = "Choose a workflow" };
        WithSelect(select, (_, _) =>
        {
            var placeholder = Part<TextBlock>(select, "PlaceholderTextBlock");
            Assert.True(placeholder.IsVisible);
            Assert.Equal(Resource<Color>("InkMuted"), ColourOf(placeholder.Foreground));
            select.SelectedIndex = 0;
            Assert.False(placeholder.IsVisible);
        });
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void An_editable_select_takes_text_and_has_one_ring_round_all_of_it(string variant)
    {
        var select = Select();
        select.IsEditable = true;
        var after = new Button { Content = "Next" };
        var field = new StackPanel { Classes = { "field" }, Children = { new Label { Content = "Workflow" }, select } };
        WithSelect(select, (_, window) =>
        {
            var text = Part<TextBox>(select, "PART_EditableTextBox");
            Assert.Equal("Workflow", ControlAutomationPeer.CreatePeerForElement(text).GetName());
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(text.IsFocused);
            Assert.True(Part<Border>(select, "Ring").IsVisible);
            Assert.False(Part<Border>(text, "Ring").IsVisible);
            Assert.Equal(Resource<Color>("Indigo", variant), ColourOf(Part<Border>(select, "PART_BorderElement").BorderBrush));
            Assert.Equal(Resource<double>("ControlM"), select.Bounds.Height);

            text.SelectAll();
            window.KeyTextInput("develop");
            Assert.Equal("develop", select.Text);
            Assert.Equal(1, select.SelectedIndex);
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.True(after.IsFocused);
            Assert.False(Part<Border>(select, "Ring").IsVisible);
        }, variant, content: new StackPanel { Children = { field, after } });
    }

    [AvaloniaFact]
    public void An_error_shows_below_the_select()
    {
        var select = Select();
        DataValidationErrors.SetError(select, new DataValidationException("Pick another"));
        WithSelect(select, (_, window) =>
        {
            var error = select.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Pick another");
            var box = Part<Panel>(select, "Box");
            Assert.Equal(Resource<double>("ControlM"), box.Bounds.Height);
            Assert.Equal(box.Bounds.Height + Resource<double>("Space1"), error.TranslatePoint(default, box)!.Value.Y);
        });
    }

    [AvaloniaTheory]
    [InlineData(HorizontalAlignment.Left)]
    [InlineData(HorizontalAlignment.Center)]
    [InlineData(HorizontalAlignment.Right)]
    public void The_text_stands_where_the_alignment_says(HorizontalAlignment alignment)
    {
        var select = new ComboBox { ItemsSource = new[] { "a" }, SelectedIndex = 0, Width = 200, HorizontalContentAlignment = alignment };
        WithSelect(select, (_, window) =>
        {
            var chosen = Place(select.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "a"));
            var (left, right) = (1 + select.Padding.Left, 199 - select.Padding.Right);
            var expected = alignment switch { HorizontalAlignment.Left => left, HorizontalAlignment.Right => right, _ => (left + right) / 2 };
            Assert.Equal(expected, alignment switch { HorizontalAlignment.Left => chosen.Left, HorizontalAlignment.Right => chosen.Right, _ => chosen.Center.X }, 1d);

            // Of the letters, because the TextBlock round them can be wider.
            Rect Place(TextBlock text) => new(text.TranslatePoint(default, select)!.Value, new Size(text.TextLayout.Width, text.Bounds.Height));
        });
    }

    /// <summary>Opens the list. It gets its place with the frames after that.</summary>
    private static void Open(ComboBox select, Window window)
    {
        select.IsDropDownOpen = true;
        window.CaptureRenderedFrame()?.Dispose();
        window.CaptureRenderedFrame()?.Dispose();
    }

    private static ComboBox Select() => new() { ItemsSource = new[] { "iterate", "develop", "review" }, SelectedIndex = 0, VerticalAlignment = VerticalAlignment.Top };

    /// <summary>A part of the control's own template, not of a control in it. In a window, any part.</summary>
    private static T Part<T>(Visual parent, string name) where T : Control =>
        parent.GetVisualDescendants().OfType<T>().First(part => part.Name == name && (parent is Window || part.TemplatedParent == parent));

    private static List<ComboBoxItem> Rows(ComboBox select) => [.. select.GetRealizedContainers().Cast<ComboBoxItem>()];

    private static void WithSelect(ComboBox select, Action<ComboBox, Window> check, string variant = "Light", double height = 300, Control? content = null)
    {
        var window = Show(new Border { Padding = new Thickness(24), Child = content ?? select }, variant, 300, height);
        try
        {
            check(select, window);
        }
        finally
        {
            window.Close();
        }
    }
}
