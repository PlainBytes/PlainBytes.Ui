using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class InstallLineTests
{
    private const string Command = "dotnet add package PlainBytes.System.Extensions";

    [AvaloniaFact]
    public async Task Copy_puts_the_command_on_the_clipboard_and_says_so_for_a_moment()
    {
        using var scene = new Scene(Line(Command));
        scene.Click();
        await scene.Until("Copied");
        Assert.Equal(Command, await scene.Window.Clipboard!.TryGetTextAsync());
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(scene.Copy));
        var shown = System.Diagnostics.Stopwatch.StartNew();
        await scene.Until("Copy");
        Assert.InRange(shown.ElapsedMilliseconds, 1200, 4000);
        // Going back to the first word isn't news.
        Assert.Equal(["Copied"], scene.Said);
        Assert.Equal(AutomationLiveSetting.Off, AutomationProperties.GetLiveSetting(scene.Copy));
    }

    [AvaloniaFact]
    public async Task A_second_copy_starts_the_moment_again()
    {
        using var scene = new Scene(Line(Command));
        scene.Click();
        await scene.Until("Copied");
        await Task.Delay(900);
        scene.Click();
        await Task.Delay(900);
        Assert.Equal("Copied", scene.Copy.Content);
        await scene.Until("Copy");
    }

    [AvaloniaFact]
    public async Task A_clipboard_that_fails_says_select_to_copy_until_one_works()
    {
        using var scene = new Scene(Line(Command));
        using (Clipboard(scene.Window, () => Task.FromException(new TimeoutException())))
        {
            scene.Click();
            await scene.Until("Select to copy");
        }
        using (Clipboard(scene.Window, () => throw new InvalidOperationException()))
        {
            scene.Click();
            await Settle();
            Assert.Equal("Select to copy", scene.Copy.Content);
        }
        scene.Click();
        await scene.Until("Copied");
        Assert.Contains("Select to copy", scene.Said);
        Assert.Equal("Copied", scene.Said[^1]);
    }

    [AvaloniaFact]
    public async Task A_missing_clipboard_says_select_to_copy()
    {
        using var scene = new Scene(Line(Command));
        using (NoClipboard(scene.Window))
        {
            Assert.Null(scene.Window.Clipboard);
            scene.Copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await scene.Until("Select to copy");
        }
        Assert.Equal(["Select to copy"], scene.Said);
    }

    [AvaloniaFact]
    public async Task A_line_that_goes_away_during_the_moment_comes_back_as_it_was()
    {
        using var scene = new Scene(Line(Command));
        scene.Click();
        await scene.Until("Copied");
        scene.Window.Content = null;
        Assert.DoesNotContain(":copied", scene.Copy.Classes);
        await Task.Delay(1600);
        scene.Window.Content = scene.Line;
        scene.Window.UpdateLayout();
        Assert.Equal("Copy", scene.Copy.Content);
        scene.Click();
        await scene.Until("Copied");
    }

    [AvaloniaFact]
    public async Task A_late_answer_of_the_clipboard_is_for_the_command_it_was_asked_for()
    {
        using var scene = new Scene(Line(Command));
        var answer = new TaskCompletionSource();
        using var clipboard = Clipboard(scene.Window, () => answer.Task);
        scene.Click();
        scene.Line.Content = "npm install @plainbytes/ui";
        answer.SetResult();
        await Settle();
        Assert.Equal("Copy", scene.Copy.Content);
        Assert.Empty(scene.Said);
    }

    [AvaloniaFact]
    public async Task Another_command_is_copied_and_takes_the_word_back()
    {
        using var scene = new Scene(Line(Command));
        scene.Click();
        await scene.Until("Copied");
        scene.Line.Content = "npm install @plainbytes/ui";
        Assert.Equal("Copy", scene.Copy.Content);
        scene.Click();
        await scene.Until("Copied");
        Assert.Equal("npm install @plainbytes/ui", await scene.Window.Clipboard!.TryGetTextAsync());
    }

    [AvaloniaFact]
    public void The_command_and_copy_are_the_two_tab_stops_with_a_ring_for_the_keyboard_only()
    {
        using var scene = new Scene(Line(Command));
        scene.Tab();
        Assert.True(scene.Text.IsFocused);
        Assert.True(scene.Ring.IsVisible);
        // Round the part that shows, 2px outside it and 2px wide.
        var ring = (Border)scene.Ring.GetVisualChildren().Single();
        Assert.Equal(new Rect(scene.Scroller.Bounds.Size).Inflate(4), new Rect(ring.TranslatePoint(default, scene.Scroller)!.Value, ring.Bounds.Size));
        scene.Tab();
        Assert.True(scene.Copy.IsFocused);
        Assert.False(scene.Ring.IsVisible);
        scene.Tab();
        Assert.True(scene.Text.IsFocused);

        scene.Copy.Focus();
        var at = scene.Text.TranslatePoint(new Point(20, 10), scene.Window)!.Value;
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Window.MouseUp(at, MouseButton.Left);
        Assert.True(scene.Text.IsFocused);
        Assert.False(scene.Ring.IsVisible);
    }

    [AvaloniaFact]
    public void The_ring_is_gone_after_the_line_left_the_window_with_the_focus()
    {
        using var scene = new Scene(Line(Command));
        scene.Tab();
        scene.Window.Content = null;
        scene.Window.Content = scene.Line;
        scene.Window.UpdateLayout();
        Assert.False(scene.Ring.IsVisible);
    }

    [AvaloniaTheory]
    [InlineData(FlowDirection.LeftToRight)]
    [InlineData(FlowDirection.RightToLeft)]
    public void A_long_command_scrolls_with_the_keyboard(FlowDirection direction)
    {
        using var scene = new Scene(Line(string.Join(" ", Enumerable.Repeat(Command, 4))), direction);
        var end = scene.Scroller.ScrollBarMaximum.X;
        Assert.True(end > 100);
        Assert.Equal(0, scene.Scroller.Offset.X);
        scene.Tab();
        scene.Press(PhysicalKey.ArrowRight);
        Assert.InRange(scene.Scroller.Offset.X, 1, end - 1);
        scene.Press(PhysicalKey.ArrowLeft);
        Assert.Equal(0, scene.Scroller.Offset.X);
        scene.Press(PhysicalKey.End);
        Assert.Equal(end, scene.Scroller.Offset.X, 0.5);
        scene.Press(PhysicalKey.Home);
        Assert.Equal(0, scene.Scroller.Offset.X);
        // The prompt, the command and the button stay in the line.
        Assert.True(scene.Copy.TranslatePoint(new Point(scene.Copy.Bounds.Width, 0), scene.Line)!.Value.X <= scene.Line.Bounds.Width);
        Assert.True(scene.Scroller.Bounds.Width > 50);
    }

    [AvaloniaFact]
    public void Arrow_keys_that_have_nothing_to_scroll_are_left_to_the_app()
    {
        using var scene = new Scene(Line("npm ci"));
        var left = 0;
        scene.Window.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key is Key.Right or Key.Down) left++; });
        scene.Tab();
        scene.Press(PhysicalKey.ArrowRight);
        scene.Press(PhysicalKey.ArrowDown);
        Assert.Equal(2, left);
    }

    [AvaloniaFact]
    public async Task Select_all_and_copy_in_the_text_leave_the_prompt_out()
    {
        using var scene = new Scene(Line(Command));
        scene.Tab();
        scene.Press(PhysicalKey.A, RawInputModifiers.Control);
        scene.Press(PhysicalKey.C, RawInputModifiers.Control);
        await Settle();
        Assert.Equal(Command, await scene.Window.Clipboard!.TryGetTextAsync());
    }

    [AvaloniaFact]
    public async Task Lines_of_a_bound_list_copy_their_own_command()
    {
        var list = new ItemsControl
        {
            ItemsSource = new[] { "npm ci", "npm test" },
            ItemTemplate = new FuncDataTemplate<string>((_, _) =>
            {
                var line = Line(null);
                line.Bind(ContentControl.ContentProperty, new Avalonia.Data.Binding());
                return line;
            }),
        };
        var window = Show(list, "Light", 400, 200);
        window.UpdateLayout();
        var buttons = list.GetVisualDescendants().OfType<HeaderedContentControl>().Select(CopyOf).ToList();
        foreach (var (button, command) in buttons.Zip(["npm ci", "npm test"]))
        {
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Settle();
            Assert.Equal(command, await window.Clipboard!.TryGetTextAsync());
        }
        Assert.Equal(["Copied", "Copied"], buttons.Select(button => button.Content));
        window.Close();
    }

    [AvaloniaFact]
    public async Task The_app_can_change_the_prompt_and_the_words()
    {
        var line = Line(Command);
        line.Header = ">";
        line.Resources["InstallLineCopyText"] = "Kopieren";
        line.Resources["InstallLineCopiedText"] = "Kopiert";
        using var scene = new Scene(line);
        Assert.Equal("Kopieren", scene.Copy.Content);
        Assert.Contains(line.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == ">");
        scene.Click();
        await scene.Until("Kopiert");
        Assert.Equal(Command, await scene.Window.Clipboard!.TryGetTextAsync());
    }

    [AvaloniaFact]
    public async Task A_line_that_was_removed_is_collected()
    {
        var window = Show(new Panel(), "Light", 400, 100);
        var line = Use(window);
        await Settle();
        for (var i = 0; i < 10 && line.IsAlive; i++)
        {
            window.UpdateLayout();
            await Settle();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Assert.False(line.IsAlive);
        window.Close();

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static WeakReference Use(Window window)
        {
            var line = Line(Command);
            window.Content = line;
            window.UpdateLayout();
            CopyOf(line).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.Content = new Panel();
            return new WeakReference(line);
        }
    }

    private static HeaderedContentControl Line(string? command) => new() { Classes = { "install-line" }, Content = command };

    // Not a button of a scroll bar.
    private static Button CopyOf(HeaderedContentControl line) => line.GetVisualDescendants().OfType<Button>().Single(button => button.TemplatedParent == line);

    private static async Task Settle()
    {
        await Task.Delay(50);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Has setting the headless clipboard do something else. Avalonia leaves its type out of what apps compile against.</summary>
    private static IDisposable Clipboard(Window window, Func<Task> set)
    {
        var clipboard = window.Clipboard!;
        var field = clipboard.GetType().GetField("_clipboardImpl", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var before = field.GetValue(clipboard);
        var other = DispatchProxy.Create(field.FieldType, typeof(Answer));
        ((Answer)other).Set = set;
        field.SetValue(clipboard, other);
        return new Undo(() => field.SetValue(clipboard, before));
    }

    /// <summary>Takes the clipboard away, as on a platform that has none. The rest of the window goes on.</summary>
    private static IDisposable NoClipboard(Window window)
    {
        var field = typeof(TopLevel).GetField("<PlatformImpl>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var before = field.GetValue(window)!;
        var other = DispatchProxy.Create(typeof(AvaloniaObject).Assembly.GetType("Avalonia.Platform.IWindowImpl") ?? typeof(Window).Assembly.GetType("Avalonia.Platform.IWindowImpl")!, typeof(WithoutClipboard));
        ((WithoutClipboard)other).Window = before;
        field.SetValue(window, other);
        return new Undo(() => field.SetValue(window, before));
    }

    private sealed class Undo(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }

    public class Answer : DispatchProxy
    {
        public Func<Task> Set { get; set; } = () => Task.CompletedTask;

        protected override object? Invoke(MethodInfo? method, object?[]? args) => Set();
    }

    public class WithoutClipboard : DispatchProxy
    {
        public object? Window { get; set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.Name == "TryGetFeature" && (Type)args![0]! == typeof(IClipboard) ? null : method.Invoke(Window, args);
    }

    private sealed class Scene : IDisposable
    {
        public Scene(HeaderedContentControl line, FlowDirection direction = FlowDirection.LeftToRight)
        {
            Line = line;
            Window = Show(line, "Light", 480, 120);
            Window.FlowDirection = direction;
            Window.UpdateLayout();
            ControlAutomationPeer.CreatePeerForElement(Copy).PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty && AutomationProperties.GetLiveSetting(Copy) != AutomationLiveSetting.Off) Said.Add((string)e.NewValue!);
            };
        }

        public HeaderedContentControl Line { get; }

        public Window Window { get; }

        public List<string> Said { get; } = [];

        public Button Copy => CopyOf(Line);

        public ScrollViewer Scroller => Line.GetVisualDescendants().OfType<ScrollViewer>().Single();

        public SelectableTextBlock Text => Line.GetVisualDescendants().OfType<SelectableTextBlock>().Single();

        public Panel Ring => Scroller.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "Ring");

        public void Click()
        {
            var at = Copy.TranslatePoint(new Point(Copy.Bounds.Width / 2, Copy.Bounds.Height / 2), Window)!.Value;
            Window.MouseDown(at, MouseButton.Left);
            Window.MouseUp(at, MouseButton.Left);
        }

        public void Tab() => Press(PhysicalKey.Tab);

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        public async Task Until(string word)
        {
            for (var i = 0; i < 500 && !Equals(Copy.Content, word); i++) await Task.Delay(10);
            Assert.Equal(word, Copy.Content);
            Window.UpdateLayout();
        }

        public void Dispose() => Window.Close();
    }
}
