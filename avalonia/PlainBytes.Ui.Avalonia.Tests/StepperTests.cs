using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PlainBytes.Ui.Gallery;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class StepperTests
{
    [AvaloniaTheory]
    [InlineData("", "Line", "InkMuted")]
    [InlineData("ok", "Line", "SignalOk")]
    [InlineData("wait", "SignalWait", "SignalWait")]
    [InlineData("fail", "SignalFail", "SignalFail")]
    [InlineData("pending", "Line", null)]
    [InlineData("running", "Indigo", null)]
    public void The_classes_set_the_state(string state, string edge, string? mark)
    {
        foreach (var variant in new[] { "Light", "Dark" })
        {
            var step = Step(state);
            InWindow(step, window =>
            {
                Assert.Equal(Resource<Color>(edge, variant), ColourOf(step.BorderBrush));
                var shown = MarkOf(step);
                Assert.Equal(state != "running", shown.IsVisible);
                Assert.Equal(state == "running", SpinnerOf(step).IsVisible);
                if (mark is not null) Assert.Equal(Resource<Color>(mark, variant), ColourOf(shown.Background));
                if (state != "pending") return;
                Assert.Equal(Resource<Color>("LineStrong", variant), ColourOf(shown.BorderBrush));
                Assert.Equal(Colors.Transparent, ColourOf(shown.Background));
                Assert.Equal(Resource<Color>("InkMuted", variant), ColourOf(NameOf(step).GetValue(TextElement.ForegroundProperty)));
            }, variant);
        }
    }

    [AvaloniaFact]
    public void A_step_that_changes_shows_the_right_mark_and_stays_in_place()
    {
        var (step, next) = (Step("pending"), Step("pending"));
        InWindow(new WrapPanel { Classes = { "steps" }, Children = { step, Link(), next } }, window =>
        {
            var before = next.Bounds;
            foreach (var (state, colour) in new[] { ("running", "Indigo"), ("ok", "SignalOk"), ("fail", "SignalFail"), ("wait", "SignalWait") })
            {
                step.Classes.Replace(["step", state]);
                window.UpdateLayout();
                Assert.Equal(state == "running", SpinnerOf(step).IsVisible);
                Assert.Equal(state != "running", MarkOf(step).IsVisible);
                if (state != "running") Assert.Equal(Resource<Color>(colour), ColourOf(MarkOf(step).Background));
                if (state != "running") Assert.Equal(before, next.Bounds);
            }
            step.Classes.Add("current");
            window.UpdateLayout();
            Assert.Equal(Resource<Color>("Indigo"), ColourOf(step.BorderBrush));
            Assert.Equal(new Thickness(2), step.BorderThickness);
            Assert.Equal(Resource<Color>("IndigoTint"), ColourOf(step.Background));
            Assert.Equal(before, next.Bounds);
        });
    }

    // The steps of a bound run are in an ItemsControl, whose items aren't in the WrapPanel's own logical tree.
    [AvaloniaFact]
    public void Steps_from_a_bound_list_are_added_and_removed()
    {
        var states = new ObservableCollection<string> { "ok", "running" };
        var list = new ItemsControl
        {
            ItemsSource = states,
            ItemsPanel = new FuncTemplate<Panel?>(() => new WrapPanel { Classes = { "steps" } }),
            // Without recycling, as a view locator does.
            ItemTemplate = new FuncDataTemplate<string>((state, _) => Step(state)),
        };
        InWindow(list, window =>
        {
            Check(window, "ok", "running");
            states.Add("pending");
            Check(window, "ok", "running", "pending");
            states[1] = "fail";
            states.RemoveAt(0);
            Check(window, "fail", "pending");
            window.Content = null;
            window.Content = list;
            Check(window, "fail", "pending");
        });

        void Check(Window window, params string[] expected)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var steps = list.GetVisualDescendants().OfType<Button>().ToList();
            Assert.Equal(expected, steps.Select(step => step.Classes.Single(name => name != "step" && !name.StartsWith(':'))));
            Assert.All(steps, step =>
            {
                Assert.Equal(step.Classes.Contains("running"), SpinnerOf(step).IsVisible);
                Assert.NotEqual(step.Classes.Contains("running"), MarkOf(step).IsVisible);
                Assert.Equal(46.4, step.Bounds.Height, 0.1);
            });
        }
    }

    [AvaloniaTheory]
    [InlineData(600)]
    [InlineData(300)]
    [InlineData(140)]
    public void A_narrow_row_wraps_and_loses_no_text(double width)
    {
        var loop = new HeaderedContentControl
        {
            Classes = { "loop" }, Header = "fix-cycle 2/3",
            Content = new WrapPanel { Children = { Step("ok"), Link(), Step("running"), Link(), Step("wait") } },
        };
        var steps = new WrapPanel { Classes = { "steps" }, Width = width, Children = { Step("ok"), Link(), loop, Link(), Step("pending") } };
        InWindow(steps, window =>
        {
            var texts = steps.GetVisualDescendants().OfType<TextBlock>().Where(text => text.TemplatedParent is null && text.IsEffectivelyVisible).ToList();
            Assert.Equal(15, texts.Count(text => text.FindAncestorOfType<Button>() is not null));
            Assert.All(texts, text =>
            {
                var area = new Rect(text.TranslatePoint(default, steps)!.Value, text.Bounds.Size);
                Assert.True(area.X >= 0 && area.Right <= width + 0.5, $"\"{text.Text}\" ends at {area.Right} of {width}");
                Assert.True(text.TextLayout.Height <= text.Bounds.Height + 0.5 && text.TextLayout.WidthIncludingTrailingWhitespace <= text.Bounds.Width + 0.5, $"\"{text.Text}\" is cut");
            });
            // Nothing lies over something else.
            var tiles = steps.GetVisualDescendants().OfType<Button>().Select(step => new Rect(step.TranslatePoint(default, steps)!.Value, step.Bounds.Size)).ToList();
            Assert.All(tiles, tile => Assert.DoesNotContain(tiles, other => other != tile && other.Intersect(tile) is { Width: > 0.5, Height: > 0.5 }));
        });
    }

    [AvaloniaFact]
    public void Steps_run_from_the_right_in_a_right_to_left_app()
    {
        var (first, second) = (Step("ok"), Step("pending"));
        InWindow(new WrapPanel { Classes = { "steps" }, FlowDirection = FlowDirection.RightToLeft, Children = { first, Link(), second } }, window =>
        {
            Assert.True(Left(first) > Left(second));
            Assert.True(MarkOf(first).TranslatePoint(default, window)!.Value.X > NameOf(first).TranslatePoint(default, window)!.Value.X - 1);

            double Left(Control step) => new Rect(step.Bounds.Size).TransformToAABB(step.TransformToVisual(window)!.Value).X;
        });
    }

    [AvaloniaFact]
    public void Every_step_is_a_tab_stop_that_says_what_it_shows()
    {
        var sample = Samples.Load("Stepper");
        InWindow(sample, window =>
        {
            var steps = sample.GetVisualDescendants().OfType<Button>().ToList();
            Assert.Equal(7, steps.Count);
            foreach (var step in steps)
            {
                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                Assert.True(step.IsFocused, $"{step.Name} isn't the next stop");
                var name = ControlAutomationPeer.CreatePeerForElement(step).GetName();
                Assert.All(step.GetVisualDescendants().OfType<TextBlock>(), text => Assert.Contains(text.Text!, name));
                string[] words = ["succeeded", "running", "failed", "waiting", "pending"];
                Assert.Contains(words, word => name.Contains(word, StringComparison.Ordinal));
                // The name says it.
                Assert.All(step.GetVisualDescendants().OfType<PathIcon>(), spinner => Assert.False(ControlAutomationPeer.CreatePeerForElement(spinner).IsContentElement()));
            }
        }, width: 1000);
    }

    [AvaloniaFact]
    public void Classes_of_the_stepper_leave_other_grids_alone()
    {
        var grid = new Grid { Children = { new TextBlock { Text = "a" } } };
        InWindow(new Button { Content = grid }, _ =>
        {
            Assert.Equal(0, grid.ColumnSpacing);
            Assert.Equal(0, Grid.GetColumn(grid.Children[0]));
        });
    }

    private static Button Step(string state)
    {
        var step = new Button
        {
            Classes = { "step" },
            Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto"),
                Children =
                {
                    new TextBlock { Classes = { "number" }, Text = "1" }, new Border { Classes = { "mark" } }, new PathIcon { Classes = { "spinner" } },
                    new TextBlock { Text = "implement" }, new TextBlock { Classes = { "facts" }, Text = "agent · 10m 55s" },
                },
            },
        };
        if (state.Length > 0) step.Classes.Add(state);
        return step;
    }

    private static Border Link() => new() { Classes = { "link" } };

    private static Border MarkOf(Button step) => step.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("mark"));

    private static PathIcon SpinnerOf(Button step) => step.GetVisualDescendants().OfType<PathIcon>().Single();

    private static TextBlock NameOf(Button step) => step.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Classes.Count == 0);

    private static void InWindow(Control content, Action<Window> act, string variant = "Light", double width = 640)
    {
        var window = Show(content, variant, width, 700);
        try
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            act(window);
        }
        finally
        {
            window.Close();
        }
    }
}
