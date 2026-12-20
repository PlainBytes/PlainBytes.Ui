using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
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
        scene.Press(PhysicalKey.Tab);
        Assert.Single(Rows(list), row => row.IsFocused);
        scene.Press(PhysicalKey.Tab);
        Assert.True(after.IsFocused);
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

        public async Task<string?> Copied()
        {
            Settle();
            return await Window.Clipboard!.TryGetTextAsync();
        }

        public void Dispose() => Window.Close();
    }
}
