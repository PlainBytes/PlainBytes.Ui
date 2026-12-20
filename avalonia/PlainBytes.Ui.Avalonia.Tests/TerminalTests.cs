using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class TerminalTests
{
    [AvaloniaFact]
    public async Task Short_output_is_one_named_tab_stop_whose_text_copies_with_its_lines()
    {
        var log = Samples.Load("Terminal").GetLogicalDescendants().OfType<ScrollViewer>().Single();
        ((Panel)log.Parent!).Children.Remove(log);
        using var scene = new Scene(log);
        Assert.Equal("Run log", ControlAutomationPeer.CreatePeerForElement(log).GetName());
        scene.Press(PhysicalKey.Tab);
        var text = log.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
        Assert.True(text.IsFocused);
        scene.Press(PhysicalKey.Tab);
        Assert.True(text.IsFocused);
        scene.Press(PhysicalKey.A, RawInputModifiers.Control);
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        var lines = (await scene.Copied())!.ReplaceLineEndings("\n").Split('\n');
        Assert.Equal(8, lines.Length);
        Assert.Equal("10:00:00 -          run started: workflow 'feature'", lines[0]);
        Assert.Equal("10:04:00 sign-off   waiting on you", lines[7]);
    }

    [AvaloniaFact]
    public void Every_sign_of_the_sample_is_in_the_mono_font()
    {
        var typeface = new Typeface(Resource<FontFamily>("TypeAppMonoFamily")).GlyphTypeface;
        Assert.Contains("JetBrains", typeface.FamilyName);
        Assert.All("✓✗→·'", sign => Assert.True(typeface.CharacterToGlyphMap.TryGetGlyph(sign, out var glyph) && glyph != 0, $"no {sign}"));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_high_output_keeps_its_ring_and_corners_round_the_part_in_view(string variant)
    {
        var text = new SelectableTextBlock { Text = string.Join('\n', Enumerable.Range(1, 60).Select(i => $"line {i} {new string('x', 90)}")) };
        var log = new ScrollViewer { Classes = { "terminal" }, Content = text, Height = 150, Margin = new Thickness(10) };
        using var scene = new Scene(log, variant);
        // The corner of the ground is round.
        var before = scene.Window.CaptureRenderedFrame()!;
        Assert.NotEqual(Resource<Color>("SurfaceSunken", variant), Pixel(before, log.Bounds.TopLeft));
        Assert.Equal(Resource<Color>("SurfaceSunken", variant), Pixel(before, log.Bounds.TopLeft + new Point(40, 4)));
        scene.Press(PhysicalKey.Tab);
        var ring = log.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "Ring");
        Assert.True(ring.IsVisible);
        var frame = scene.Window.CaptureRenderedFrame()!;
        var indigo = Resource<Color>("Indigo", variant);
        var middle = new Point(log.Bounds.Center.X, log.Bounds.Center.Y);
        foreach (var at in new[] { middle.WithX(log.Bounds.X - 3), middle.WithX(log.Bounds.Right + 2), middle.WithY(log.Bounds.Y - 3), middle.WithY(log.Bounds.Bottom + 2) })
            Assert.Equal(indigo, Pixel(frame, at));

        scene.Press(PhysicalKey.ArrowDown);
        Assert.True(log.Offset.Y > 0);
        scene.Press(PhysicalKey.End);
        Assert.Equal(log.ScrollBarMaximum.Y, log.Offset.Y);
        scene.Press(PhysicalKey.ArrowRight);
        Assert.True(log.Offset.X > 0);
        scene.Press(PhysicalKey.Home);
        Assert.Equal(0, log.Offset.Y);
        scene.Press(PhysicalKey.PageDown);
        Assert.True(log.Offset.Y > 50);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_long_log_looks_like_short_output(string variant)
    {
        var text = new SelectableTextBlock { Text = "10:01:10\nplan" };
        var log = new ScrollViewer { Classes = { "terminal" }, Content = text };
        var list = Log(new[] { "10:01:10", "plan", "" });
        using var scene = new Scene(new StackPanel { Children = { log, list } }, variant);
        var rows = Rows(list);
        var line = rows[0].GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.Equal(text.FontFamily, line.FontFamily);
        Assert.Equal((text.FontSize, text.FontWeight, text.LineHeight), (line.FontSize, line.FontWeight, line.LineHeight));
        Assert.Equal(19.5, line.LineHeight);
        Assert.Equal((ColourOf(text.Foreground), ColourOf(log.Background), log.CornerRadius), (ColourOf(line.Foreground), ColourOf(list.Background), list.CornerRadius));
        Assert.Equal(Resource<Color>("SurfaceSunken", variant), ColourOf(list.Background));
        // The text starts at the same place, and each line is as high, also without text.
        Assert.Equal(new Point(16, 12), line.TranslatePoint(default, list));
        Assert.Equal(new Thickness(16, 12), text.Padding);
        Assert.All(rows, row => Assert.Equal(19.5, row.Bounds.Height));
        Assert.Equal([0, 19.5, 39], rows.Select(row => row.Bounds.Y));
        list.SelectedIndex = 1;
        Assert.Equal(Resource<Color>("FieldSelection", variant), ColourOf(rows[1].Background));
    }

    [AvaloniaFact]
    public async Task Selected_lines_copy_from_top_to_bottom()
    {
        var list = Log(Enumerable.Range(0, 1000).Select(i => $"line {i}").ToList());
        using var scene = new Scene(list);
        foreach (var index in new[] { 700, 3, 4, 500 }) list.Selection.Select(index);
        scene.Settle();
        scene.Press(PhysicalKey.Tab);
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        Assert.Equal(new[] { "line 3", "line 4", "line 500", "line 700" }, (await scene.Copied())!.Split(Environment.NewLine));
    }

    [AvaloniaFact]
    public async Task Lines_that_are_controls_or_objects_copy_their_text()
    {
        var list = Log(null);
        foreach (object item in new object[] { new ListBoxItem { Content = "a" }, new TextBlock { Inlines = [new Run("b"), new Run("c")] }, new ListBoxItem { Content = new TextBlock { Text = "d" } }, new Version(1, 2) }) list.Items.Add(item);
        using var scene = new Scene(list);
        scene.Press(PhysicalKey.Tab);
        scene.Press(PhysicalKey.A, RawInputModifiers.Control);
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        Assert.Equal(new[] { "a", "bc", "d", "1.2" }, (await scene.Copied())!.Split(Environment.NewLine));
    }

    [AvaloniaFact]
    public async Task Copy_without_a_selection_leaves_the_clipboard_alone()
    {
        var list = Log(new[] { "a" });
        using var scene = new Scene(list);
        await scene.Window.Clipboard!.SetTextAsync("before");
        scene.Press(PhysicalKey.Tab);
        list.Selection.Clear();
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        Assert.Equal("before", await scene.Copied());
    }

    [AvaloniaFact]
    public void The_log_follows_the_end_only_from_the_end()
    {
        var lines = new ObservableCollection<string>();
        var list = Log(lines);
        using var scene = new Scene(list);
        var scroller = (ScrollViewer)list.Scroll!;
        Add(100);
        AtEnd();
        Add(1);
        AtEnd();

        // The reader scrolls up, and stays there.
        scroller.Offset = scroller.Offset.WithY(300);
        scene.Settle();
        Add(50);
        Assert.Equal(300, scroller.Offset.Y);

        // And goes back to the end.
        scroller.ScrollToEnd();
        scene.Settle();
        Add(50);
        AtEnd();

        // A smaller window keeps it at the end too.
        list.Height = 90;
        scene.Settle();
        AtEnd();

        lines.Clear();
        scene.Settle();
        Add(60);
        AtEnd();

        // Lines that come while the log doesn't show.
        scene.Window.Content = null;
        Add(60);
        scene.Window.Content = list;
        scene.Settle();
        scroller = (ScrollViewer)list.Scroll!;
        AtEnd();

        void Add(int count)
        {
            for (var i = 0; i < count; i++) lines.Add($"line {lines.Count}");
            scene.Settle();
        }

        void AtEnd()
        {
            Assert.Equal(scroller.ScrollBarMaximum.Y, scroller.Offset.Y, 0.5);
            Assert.Contains(Rows(list), row => Equals(row.Content, lines[^1]));
        }
    }

    // Both go down to the last line, and not past the space below it.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_log_follows_from_its_last_line_too(bool byKey)
    {
        var lines = Numbered(50);
        var list = Log(lines);
        list.Height = 160;
        using var scene = new Scene(list);
        var scroller = (ScrollViewer)list.Scroll!;
        if (byKey)
        {
            Rows(list)[0].Focus();
            scene.Press(PhysicalKey.End);
        }
        else list.ScrollIntoView(49);
        scene.Settle();
        for (var i = 0; i < 10; i++) lines.Add("more");
        scene.Settle();
        Assert.Equal(scroller.ScrollBarMaximum.Y, scroller.Offset.Y, 0.5);

        // A little up is away from the end.
        scroller.Offset = scroller.Offset.WithY(scroller.Offset.Y - 5);
        scene.Settle();
        var at = scroller.Offset.Y;
        lines.Add("more");
        scene.Settle();
        Assert.Equal(at, scroller.Offset.Y);
    }

    [AvaloniaFact]
    public void A_log_with_lines_starts_at_the_top()
    {
        var list = Log(new ObservableCollection<string>(Enumerable.Range(0, 100).Select(i => $"line {i}")));
        using var scene = new Scene(list);
        Assert.Equal(0, ((ScrollViewer)list.Scroll!).Offset.Y);
        ((ObservableCollection<string>)list.ItemsSource!).Add("last");
        scene.Settle();
        Assert.Equal(0, ((ScrollViewer)list.Scroll!).Offset.Y);
    }

    [AvaloniaFact]
    public void Only_the_lines_in_view_are_built()
    {
        var list = Log(Enumerable.Range(0, 50_000).Select(i => $"line {i}").ToList());
        using var scene = new Scene(list);
        Assert.InRange(Rows(list).Count, 5, 40);
        scene.Press(PhysicalKey.Tab);
        scene.Press(PhysicalKey.End);
        Assert.InRange(Rows(list).Count, 5, 40);
        Assert.Equal(49_999, list.SelectedIndex);
        Assert.True(list.ContainerFromIndex(49_999)!.IsFocused);
        scene.Press(PhysicalKey.Home);
        Assert.Equal(0, list.SelectedIndex);
        Assert.True(list.ContainerFromIndex(0)!.IsFocused);
        scene.Press(PhysicalKey.End, RawInputModifiers.Shift);
        Assert.Equal(50_000, list.Selection.Count);
        Assert.InRange(Rows(list).Count, 5, 40);
    }

    [AvaloniaFact]
    public void The_arrow_keys_move_by_line_and_scroll_sideways()
    {
        var list = Log(new[] { new string('x', 200), "b", "c" });
        using var scene = new Scene(list);
        var scroller = (ScrollViewer)list.Scroll!;
        scene.Press(PhysicalKey.Tab);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal(1, list.SelectedIndex);
        scene.Press(PhysicalKey.ArrowDown, RawInputModifiers.Shift);
        Assert.Equal([1, 2], list.Selection.SelectedIndexes);
        scene.Press(PhysicalKey.ArrowRight);
        Assert.True(scroller.Offset.X > 0);
        Assert.Equal([1, 2], list.Selection.SelectedIndexes);
        scene.Press(PhysicalKey.ArrowLeft);
        Assert.Equal(0, scroller.Offset.X);
        Assert.True(Rows(list)[2].IsFocused);
    }

    [AvaloniaFact]
    public void A_control_in_a_line_keeps_its_keys()
    {
        var box = new TextBox { Text = "abc" };
        var list = Log(null);
        list.Items.Add(new ListBoxItem { Content = box });
        list.Items.Add("b");
        using var scene = new Scene(list);
        box.Focus();
        box.CaretIndex = 1;
        scene.Press(PhysicalKey.End);
        Assert.True(box.IsFocused);
        Assert.Equal(3, box.CaretIndex);

    }

    [AvaloniaFact]
    public void The_log_is_one_tab_stop_also_when_its_oldest_lines_go()
    {
        var lines = new ObservableCollection<string>(Enumerable.Range(0, 100).Select(i => $"line {i}"));
        var (list, after) = (Log(lines), new Button());
        list.Height = 100;
        using var scene = new Scene(new StackPanel { Children = { list, after } });
        scene.Press(PhysicalKey.Tab);
        var line = Rows(list)[0];
        Assert.True(line.IsFocused);
        Assert.True(line.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Ring").IsVisible);
        for (var i = 0; i < 5; i++) lines.RemoveAt(0);
        scene.Settle();
        // The focus stays in the log, with its ring.
        var next = Assert.Single(Rows(list), row => row.IsFocused);
        Assert.True(next.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Ring").IsVisible);
        scene.Press(PhysicalKey.Tab);
        Assert.True(after.IsFocused);
    }

    [AvaloniaFact]
    public void A_log_that_drops_its_oldest_lines_still_follows_the_end()
    {
        var lines = new ObservableCollection<string>();
        var list = Log(lines);
        list.Height = 150;
        using var scene = new Scene(list);
        var scroller = (ScrollViewer)list.Scroll!;
        foreach (var line in Numbered(200)) lines.Add(line);
        scene.Settle();
        for (var i = 0; i < 60; i++)
        {
            Next(lines);
            if (i % 3 != 0) continue;
            scene.Settle();
            Assert.Equal(scroller.ScrollBarMaximum.Y, scroller.Offset.Y, 0.5);
            Assert.Contains(Rows(list), row => Equals(row.Content, lines[^1]));
        }
        scene.Settle();

        // The wheel gets away from the end, also between a new line and the layout.
        var at = list.TranslatePoint(new Point(50, 50), scene.Window)!.Value;
        Next(lines);
        scene.Window.MouseWheel(at, new Vector(0, 2));
        for (var i = 0; i < 20; i++)
        {
            Next(lines);
            scene.Settle();
        }
        Assert.True(scroller.Offset.Y < scroller.ScrollBarMaximum.Y - 1);
        Assert.DoesNotContain(Rows(list), row => Equals(row.Content, lines[^1]));
    }

    [AvaloniaFact]
    public void Other_lines_at_the_end_open_at_their_end()
    {
        var list = Log(Numbered(100));
        list.Height = 150;
        using var scene = new Scene(list);
        ((ScrollViewer)list.Scroll!).ScrollToEnd();
        scene.Settle();
        list.ItemsSource = Numbered(300);
        scene.Settle();
        Assert.Contains(Rows(list), row => Equals(row.Content, "line 299"));
    }

    [AvaloniaFact]
    public void A_selected_line_does_not_pull_the_reader_back()
    {
        var lines = Numbered(200);
        var list = Log(lines);
        list.Height = 150;
        using var scene = new Scene(list);
        list.SelectedIndex = 195;
        var scroller = (ScrollViewer)list.Scroll!;
        list.ScrollIntoView(50);
        scene.Settle();
        var first = First();
        Assert.InRange(first, 30, 50);
        for (var i = 0; i < 10; i++)
        {
            lines.RemoveAt(0);
            scene.Settle();
        }
        Assert.InRange(First(), first, first + 11);

        // The arrow keys still bring their line into view.
        list.ScrollIntoView(0);
        scene.Settle();
        Rows(list)[0].Focus(NavigationMethod.Tab);
        for (var i = 0; i < 30; i++) scene.Press(PhysicalKey.ArrowDown);
        var line = Assert.Single(Rows(list), row => row.IsFocused);
        Assert.Equal(list.SelectedIndex, list.IndexFromContainer(line));
        Assert.InRange(line.TranslatePoint(default, list)!.Value.Y, 0, 151 - line.Bounds.Height);

        int First() => int.Parse(((string)Rows(list).First(row => row.TranslatePoint(default, list)!.Value.Y >= 0).Content!)[5..]);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Copy_works_while_the_lines_before_the_selected_one_go(bool atEnd)
    {
        var lines = Numbered(200);
        var list = Log(lines);
        list.Height = 150;
        using var scene = new Scene(list);
        if (atEnd)
        {
            ((ScrollViewer)list.Scroll!).ScrollToEnd();
            scene.Settle();
        }
        var line = Rows(list)[3];
        var text = (string)line.Content!;
        var at = line.TranslatePoint(new Point(20, 5), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Window.MouseUp(at, MouseButton.Left);
        scene.Settle();
        Assert.True(line.IsFocused);
        // Up to the point where the selected line is the oldest.
        var count = lines.IndexOf(text);
        for (var i = 0; i < count; i++)
        {
            Next(lines);
            scene.Settle();
        }
        Assert.True(list.IsKeyboardFocusWithin);
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        Assert.Equal(text, await scene.Copied());

        // And in a later line, when the selected one is gone.
        for (var i = 0; i < 20; i++)
        {
            Next(lines);
            scene.Settle();
        }
        Assert.True(list.IsKeyboardFocusWithin);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal(1, list.Selection.Count);
    }

    [AvaloniaFact]
    public void The_log_takes_no_focus_that_it_did_not_lose_with_a_line()
    {
        var lines = Numbered(100);
        var (list, other) = (Log(lines), new Button());
        list.Height = 100;
        using var scene = new Scene(new StackPanel { Children = { list, other } });
        void Focus() { Rows(list)[0].Focus(); scene.Settle(); Assert.True(list.IsKeyboardFocusWithin); }
        void Drop() { for (var i = 0; i < 20; i++) lines.RemoveAt(0); }

        // The app moves it in the same turn.
        Focus();
        Drop();
        other.Focus();
        scene.Settle();
        Assert.True(other.IsFocused);

        // The app clears it.
        Focus();
        scene.Window.FocusManager!.Focus(null);
        scene.Settle();
        Assert.False(list.IsKeyboardFocusWithin);
        Drop();
        scene.Settle();
        Assert.False(list.IsKeyboardFocusWithin);

        // The log is hidden, or leaves the window.
        Focus();
        Drop();
        list.IsVisible = false;
        scene.Settle();
        list.IsVisible = true;
        scene.Settle();
        Assert.False(list.IsKeyboardFocusWithin);
        Focus();
        Drop();
        scene.Window.Content = null;
        scene.Settle();
        Assert.False(list.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void A_log_in_another_window_leaves_the_focus_alone()
    {
        var lines = Numbered(100);
        var list = Log(lines);
        list.Height = 100;
        using var scene = new Scene(list);
        Rows(list)[0].Focus();
        var button = new Button();
        var second = Show(button, "Light");
        second.Activate();
        button.Focus();
        for (var i = 0; i < 20; i++)
        {
            lines.RemoveAt(0);
            scene.Settle();
        }
        Assert.True(button.IsFocused);
        var pressed = 0;
        button.Click += (_, _) => pressed++;
        second.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(1, pressed);
        second.Close();
    }

    // Output that is higher than its place, or a command that is wider, in a page that is scrolled.
    [AvaloniaTheory]
    [InlineData("terminal")]
    [InlineData("install-line")]
    public void A_press_in_the_text_does_not_scroll_the_page(string kind)
    {
        var (page, control, text) = Page(kind);
        using var scene = new Scene(page);
        text = scene.Window.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
        page.Offset = new Vector(0, 200);
        scene.Settle();
        var inner = text.FindAncestorOfType<ScrollViewer>()!;
        var (before, scrolled) = (page.Offset, inner.Offset);
        var at = inner.TranslatePoint(new Point(60, kind == "terminal" ? 60 : 5), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Settle();
        Assert.True(text.IsFocused);
        Assert.Equal((before, scrolled), (page.Offset, inner.Offset));
        scene.Window.MouseMove(at + new Point(1, 0), RawInputModifiers.LeftMouseButton);
        scene.Window.MouseUp(at + new Point(1, 0), MouseButton.Left);
        Assert.DoesNotContain('\n', text.SelectedText);
        Assert.InRange(text.SelectedText.Length, 0, 1);
        Assert.NotNull(control);
    }

    [AvaloniaTheory]
    [InlineData("terminal")]
    [InlineData("install-line")]
    public void Tab_brings_the_part_that_shows_into_view(string kind)
    {
        var (page, control, _) = Page(kind);
        var before = new Button { Content = "before" };
        ((StackPanel)page.Content!).Children.Insert(0, before);
        using var scene = new Scene(page);
        before.Focus();
        scene.Press(PhysicalKey.Tab);
        Assert.True(page.Offset.Y > 0);
        var text = scene.Window.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
        Assert.True(text.IsFocused);
        var top = control.TranslatePoint(default, page)!.Value.Y;
        Assert.InRange(top, -0.5, page.Bounds.Height - text.FindAncestorOfType<ScrollViewer>()!.Bounds.Height + 0.5);
    }

    private static (ScrollViewer Page, Control Control, SelectableTextBlock Text) Page(string kind)
    {
        var text = new SelectableTextBlock { Text = string.Join('\n', Enumerable.Range(0, 100).Select(i => $"line {i} of the output")) };
        Control control = kind == "terminal"
            ? new ScrollViewer { Classes = { "terminal" }, MaxHeight = 150, Content = text }
            : new HeaderedContentControl { Classes = { "install-line" }, Width = 300, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Content = new string('x', 200) };
        return (new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new StackPanel { MinWidth = 600, Children = { new Border { Height = kind == "terminal" ? 220 : 280 }, control, new Border { Height = 1000 } } } }, control, text);
    }

    private static ObservableCollection<string> Numbered(int count) => new(Enumerable.Range(0, count).Select(i => $"line {i}"));

    // Lines of different widths, as only those have the scroller keep its place when the first one goes.
    private static void Next(ObservableCollection<string> lines)
    {
        var number = int.Parse(lines[^1][5..]) + 1;
        lines.Add($"line {number}".PadRight(10 + number % 5));
        lines.RemoveAt(0);
    }

    [AvaloniaFact]
    public void Output_reads_from_the_left_in_a_right_to_left_app()
    {
        var log = new ScrollViewer { Classes = { "terminal" }, Content = new SelectableTextBlock { Text = "a" } };
        var list = Log(new[] { "a" });
        using var scene = new Scene(new StackPanel { FlowDirection = FlowDirection.RightToLeft, Children = { log, list } });
        Assert.Equal((FlowDirection.LeftToRight, FlowDirection.LeftToRight), (((Control)log.Content).FlowDirection, Rows(list)[0].FlowDirection));
    }

    private static ListBox Log(System.Collections.IEnumerable? lines) => new() { Classes = { "terminal" }, SelectionMode = SelectionMode.Multiple, ItemsSource = lines };

    private static List<ListBoxItem> Rows(ListBox list) => [.. list.GetVisualDescendants().OfType<ListBoxItem>().Where(row => row.IsVisible).OrderBy(row => row.Bounds.Y)];

    private sealed class Scene : IDisposable
    {
        public Scene(Control content, string variant = "Light")
        {
            Window = Show(content, variant, 480, 240);
            Settle();
        }

        public Window Window { get; }

        public void Settle()
        {
            // More than once, as the scroller keeps its place by the lines in a layout of its own.
            for (var i = 0; i < 3; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Window.UpdateLayout();
            }
        }

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Settle();
        }

        public async Task<string?> Copied()
        {
            Settle();
            return await Window.Clipboard!.TryGetTextAsync();
        }

        public void Dispose() => Window.Close();
    }
}
