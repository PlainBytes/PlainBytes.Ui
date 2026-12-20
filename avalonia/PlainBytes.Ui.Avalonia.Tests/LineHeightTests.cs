using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

/// <summary>A line height is for the text of a component, in step with its size, and not for what an app puts in it.</summary>
public class LineHeightTests
{
    private const double Large = 32;

    [AvaloniaFact]
    public void Large_text_in_the_content_of_an_app_is_not_cut()
    {
        var texts = new List<TextBlock>();
        Check(texts, new Expander { Header = Deep(), Content = Deep(), IsExpanded = true });
        Check(texts, new HeaderedContentControl { Classes = { "loop" }, Header = Deep(), Content = new WrapPanel() });
        Check(texts, new HeaderedContentControl { Classes = { "install-line" }, Header = Deep(), Content = "npm ci" });
        Check(texts, new Button { Classes = { "step" }, Content = new Grid { Children = { Deep() } } });
        Check(texts, new ListBox { Classes = { "terminal" }, Items = { new ListBoxItem { Content = Deep() } } });
        Check(texts, new TreeView { Items = { new TreeViewItem { Header = Deep() } } });
        Check(texts, new CheckBox { Content = Deep() });
        Check(texts, new ToggleSwitch { Content = Deep() });
        Check(texts, new RadioButton { Content = Deep() });
        Check(texts, new ToolTip { Content = Deep() });
        Check(texts, new ContentControl { Classes = { "status" }, Content = Deep() });
        Check(texts, new HeaderedContentControl { Classes = { "message", "ok" }, Header = Deep(), Content = Deep() });
        Check(texts, new HeaderedContentControl { Classes = { "dialog" }, Header = "Title", Content = Deep() });
        Check(texts, new StackPanel { Classes = { "field" }, Children = { new Label { Content = Deep() }, new TextBox() } });

        Control Deep()
        {
            var text = new TextBlock { Text = "Large", FontSize = Large };
            texts.Add(text);
            return new Border { Child = new StackPanel { Children = { text, new Button { Content = "x", FontSize = Large } } } };
        }
    }

    [AvaloniaFact]
    public void Large_text_that_is_the_title_or_the_content_is_not_cut()
    {
        var texts = new List<TextBlock>();
        Check(texts, new Expander { Header = Text(), Content = Text(), IsExpanded = true });
        Check(texts, new Expander { Header = new Grid { Children = { Text(), Text("facts") } } });
        Check(texts, new HeaderedContentControl { Classes = { "loop" }, Header = Text(), Content = new WrapPanel() });
        Check(texts, new HeaderedContentControl { Classes = { "install-line" }, Header = Text(), Content = "npm ci" });
        Check(texts, new Button { Classes = { "step" }, Content = new Grid { Children = { Text(), Text("facts") } } });
        Check(texts, new ListBox { Classes = { "terminal" }, Items = { new ListBoxItem { Content = Text() }, new ListBoxItem { Content = new StackPanel { Children = { Text() } } } } });
        Check(texts, new ScrollViewer { Classes = { "terminal" }, Content = Text(new SelectableTextBlock()) });
        Check(texts, new CheckBox { Content = Text() });
        Check(texts, new ToggleSwitch { Content = Text() });
        Check(texts, new RadioButton { Content = Text() });
        Check(texts, new StackPanel { Children = { new ToolTip { Content = Text() } } });
        Check(texts, new StackPanel { Children = { new ToolTip { Content = new StackPanel { Children = { Text(), Text("key") } } } } });
        Check(texts, new ContentControl { Classes = { "status" }, Content = Text() });
        Check(texts, new HeaderedContentControl { Classes = { "message", "ok" }, Header = Text(), Content = new WrapPanel { Children = { Text() } } });
        Check(texts, new HeaderedContentControl { Classes = { "dialog" }, Header = "Title", Content = new StackPanel { Children = { Text() } } });
        Check(texts, new StackPanel { Classes = { "field" }, Children = { new Label { Content = Text() }, new TextBox(), Text("hint") } });

        TextBlock Text(object? kind = null)
        {
            var text = kind as TextBlock ?? new TextBlock();
            if (kind is string name) text.Classes.Add(name);
            (text.Text, text.FontSize) = ("Large", Large);
            texts.Add(text);
            return text;
        }
    }

    // A string becomes a text in the component, which takes its size from the component.
    [AvaloniaFact]
    public void A_larger_component_has_higher_lines()
    {
        Control[] all =
        [
            new Expander { Header = "Title", Content = "Body", IsExpanded = true, FontSize = Large },
            new HeaderedContentControl { Classes = { "install-line" }, Header = "$", Content = "npm ci", FontSize = Large },
            new ListBox { Classes = { "terminal" }, ItemsSource = new[] { "line" }, FontSize = Large },
        ];
        foreach (var control in all)
        {
            var window = Open(control);
            var large = control.GetVisualDescendants().OfType<TextBlock>().Where(text => text.FontSize == Large).ToList();
            Assert.NotEmpty(large);
            Assert.All(large, text => Assert.True(text.Bounds.Height >= Large, $"{control.GetType().Name} '{text.Text}' is {text.Bounds.Height} high"));
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_text_of_a_component_has_the_line_height_of_its_style()
    {
        var expander = new Expander { Header = "Title", Content = "Body", IsExpanded = true };
        var log = new ListBox { Classes = { "terminal" }, ItemsSource = new[] { "line" }, ItemTemplate = new FuncDataTemplate<string>((line, _) => new TextBlock { Text = line }) };
        var window = Open(new StackPanel { Children = { expander, log } });
        double LineOf(string text) => window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text).LineHeight;
        Assert.Equal(Resource<double>("TypeAppLabelLineHeight"), LineOf("Title"));
        Assert.Equal(Resource<double>("TypeAppBodyLineHeight"), LineOf("Body"));
        Assert.Equal(Resource<double>("TypeAppMonoLineHeight"), LineOf("line"));
        // What an app sets wins.
        var body = window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == "Body");
        body.LineHeight = 50;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(50, body.LineHeight);
        window.Close();
    }

    [AvaloniaFact]
    public void Large_text_in_a_text_area_is_not_cut()
    {
        foreach (var classes in new[] { "", "mono" })
        {
            var area = new TextBox { AcceptsReturn = true, Text = "Large", FontSize = Large };
            if (classes != "") area.Classes.Add(classes);
            var window = Open(area);
            var text = area.GetVisualDescendants().OfType<TextPresenter>().Single();
            Assert.True(text.TextLayout.Height >= Large, $"'{classes}' is {text.TextLayout.Height} high");
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_dialog_window_keeps_the_lines_of_its_text_and_does_not_cut_large_text()
    {
        var (body, large) = (new TextBlock { Text = "Body" }, new TextBlock { Text = "Large", FontSize = Large });
        var dialog = new Window { Classes = { "dialog" }, Title = "Title", Content = new StackPanel { Children = { body, large } } };
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Resource<double>("DialogBodyLine"), body.LineHeight);
        Assert.True(large.Bounds.Height >= Large);
        Assert.Equal(Resource<double>("DialogTitleLine"), dialog.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Title").LineHeight);
        dialog.Close();
    }

    private static void Check(List<TextBlock> texts, Control control)
    {
        var window = Open(control);
        Assert.NotEmpty(texts);
        Assert.All(texts, text => Assert.True(text.Bounds.Height >= Large, $"{control.GetType().Name} {string.Join(' ', control.Classes)}: {text.Bounds.Height} high with a line of {text.LineHeight}"));
        Assert.All(control.GetLogicalDescendants().OfType<Button>().Where(button => button.FontSize == Large), button => Assert.True(button.Bounds.Height >= Large));
        texts.Clear();
        window.Close();
    }

    private static Window Open(Control control)
    {
        var window = Show(control, "Light", 400, 400);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return window;
    }
}
