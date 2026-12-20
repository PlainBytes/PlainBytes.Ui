using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class RadioTests
{
    private readonly Button _before = new() { Content = "Before" };

    private readonly Button _after = new() { Content = "After" };

    [AvaloniaFact]
    public void Tab_stops_once_at_the_chosen_option()
    {
        var options = Options(3);
        options[1].IsChecked = true;
        WithWindow(Group(options), window =>
        {
            _before.Focus();
            Assert.Equal([options[1], _after], Tab(window, 2));
            Assert.Equal([options[1], _before], Tab(window, 2, RawInputModifiers.Shift));
        });
    }

    [AvaloniaFact]
    public void Without_a_choice_tab_stops_at_the_first_option_that_is_on()
    {
        var options = Options(3);
        options[0].IsEnabled = false;
        WithWindow(Group(options), window =>
        {
            _before.Focus();
            Assert.Equal([options[1], _after], Tab(window, 2));
            Assert.All(options, option => Assert.False(option.IsChecked));

            options[1].IsVisible = false;
            _before.Focus();
            Assert.Equal([options[2], _after], Tab(window, 2));
            options[0].IsEnabled = true;
            _before.Focus();
            Assert.Equal([options[0], _after], Tab(window, 2));
        });
    }

    [AvaloniaFact]
    public void An_option_that_is_disabled_as_the_focus_moves_to_it_is_not_chosen()
    {
        var options = Options(2);
        options[0].IsChecked = true;
        options[0].LostFocus += (_, _) => options[1].IsEnabled = false;
        WithWindow(Group(options), window =>
        {
            options[0].Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.True(options[0].IsChecked);
            Assert.False(options[1].IsChecked);
        });
    }

    [AvaloniaFact]
    public void The_arrows_choose_the_next_option_and_pass_one_that_is_off()
    {
        var options = Options(4);
        options[0].IsChecked = true;
        options[1].IsEnabled = false;
        WithWindow(Group(options), window =>
        {
            options[0].Focus(NavigationMethod.Tab);
            foreach (var (key, expected) in new[]
                     {
                         (PhysicalKey.ArrowDown, 2), (PhysicalKey.ArrowRight, 3), (PhysicalKey.ArrowDown, 0),
                         (PhysicalKey.ArrowUp, 3), (PhysicalKey.ArrowLeft, 2), (PhysicalKey.ArrowUp, 0),
                     })
            {
                window.KeyPressQwerty(key, RawInputModifiers.None);
                Assert.Same(options[expected], options.Single(option => option.IsChecked == true));
                Assert.True(options[expected].IsFocused);
                Assert.True(Part(options[expected], "Ring").IsVisible);
            }
        });
    }

    [AvaloniaFact]
    public void A_field_between_the_options_keeps_its_stop_and_its_arrows()
    {
        var options = Options(2);
        options[0].IsChecked = true;
        var input = new TextBox { Text = "shop" };
        WithWindow(Group([options[0], input, options[1]]), window =>
        {
            _before.Focus();
            Assert.Equal([options[0], input, _after], Tab(window, 3));
            input.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.True(options[0].IsChecked);
            Assert.True(input.IsFocused);

            options[1].IsChecked = true;
            _before.Focus();
            Assert.Equal([input, options[1], _after], Tab(window, 3));
        });
    }

    [AvaloniaFact]
    public void Options_in_a_panel_of_their_own_belong_to_the_group()
    {
        var options = Options(3);
        foreach (var option in options) option.GroupName = "after";
        var inner = new StackPanel { Children = { options[0], options[1] } };
        WithWindow(Group([inner, options[2]]), window =>
        {
            _before.Focus();
            Assert.Equal([options[0], _after], Tab(window, 2));
            options[1].Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.True(options[2].IsChecked);

            var late = new RadioButton { Content = "Late", GroupName = "after", IsChecked = true };
            inner.Children.Add(late);
            window.CaptureRenderedFrame()?.Dispose();
            _before.Focus();
            Assert.Equal([late, _after], Tab(window, 2));
        });
    }

    [AvaloniaFact]
    public void A_choice_made_by_a_binding_moves_the_stop()
    {
        var options = Options(2);
        options[0].IsChecked = true;
        var source = new CheckBox();
        options[1].Bind(Avalonia.Controls.Primitives.ToggleButton.IsCheckedProperty, source.GetObservable(Avalonia.Controls.Primitives.ToggleButton.IsCheckedProperty));
        WithWindow(Group(options), window =>
        {
            source.IsChecked = true;
            Assert.False(options[0].IsChecked);
            _before.Focus();
            Assert.Equal([options[1], _after], Tab(window, 2));
        });
    }

    [AvaloniaFact]
    public void An_option_that_leaves_gives_its_stop_back_and_the_group_gets_a_new_one()
    {
        var options = Options(3);
        options[0].IsChecked = true;
        var group = Group(options);
        var elsewhere = new StackPanel();
        WithWindow(group, window =>
        {
            ((StackPanel)group.Parent!).Children.Add(elsewhere);
            group.Children.Remove(options[0]);
            _before.Focus();
            Assert.Equal([options[1], _after], Tab(window, 2));

            group.Children.Remove(options[2]);
            elsewhere.Children.Add(options[2]);
            window.CaptureRenderedFrame()?.Dispose();
            _before.Focus();
            Assert.Equal([options[1], _after, options[2]], Tab(window, 3));
        });
    }

    [AvaloniaFact]
    public void Options_made_from_items_keep_one_stop_when_items_come_and_go()
    {
        var items = new ObservableCollection<string> { "A", "B", "C" };
        var list = new ItemsControl { ItemsSource = items, ItemTemplate = new FuncDataTemplate<string>((text, _) => new RadioButton { Content = text, GroupName = "after" }) };
        WithWindow(Group([list]), window =>
        {
            Expect("A");
            items.RemoveAt(0);
            Expect("B");
            items.Insert(0, "D");
            window.CaptureRenderedFrame()?.Dispose();
            Expect("D");

            void Expect(string first)
            {
                _before.Focus();
                var stops = Tab(window, 2);
                Assert.Equal(first, Assert.IsType<RadioButton>(stops[0]).Content);
                Assert.Same(_after, stops[1]);
            }
        });
    }

    [AvaloniaFact]
    public void The_arrows_click_an_option_once_as_space_does()
    {
        var options = Options(2);
        options[0].IsChecked = true;
        var (commands, clicks) = (0, 0);
        options[1].Command = new Command(() => commands++);
        options[1].Click += (_, _) => clicks++;
        WithWindow(Group(options), window =>
        {
            options[0].Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.Equal((true, 1, 1), (options[1].IsChecked, commands, clicks));

            options[0].IsChecked = true;
            options[1].Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.Equal((true, 2, 2), (options[1].IsChecked, commands, clicks));
        });
    }

    [AvaloniaFact]
    public void Options_in_a_hidden_panel_do_not_count_until_it_shows()
    {
        var options = Options(4);
        foreach (var option in options) option.GroupName = "after";
        options[0].IsChecked = true;
        var inner = new StackPanel { Children = { options[0], options[1] }, IsVisible = false };
        WithWindow(Group([inner, options[2], options[3]]), window =>
        {
            _before.Focus();
            Assert.Equal([options[2], _after], Tab(window, 2));
            inner.IsVisible = true;
            window.UpdateLayout();
            _before.Focus();
            Assert.Equal([options[0], _after], Tab(window, 2));
            inner.IsVisible = false;
            _before.Focus();
            Assert.Equal([options[2], _after], Tab(window, 2));

            options[3].Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.True(options[2].IsChecked);
            Assert.True(options[2].IsFocused);
        });
    }

    [AvaloniaFact]
    public void A_group_inside_another_one_works_on_its_own()
    {
        var (outer, inner) = (Options(2), Options(2));
        outer[0].IsChecked = inner[0].IsChecked = true;
        WithWindow(Group([outer[0], Group(inner), outer[1]]), window =>
        {
            _before.Focus();
            Assert.Equal([outer[0], inner[0], _after], Tab(window, 3));
            outer[1].IsChecked = true;
            _before.Focus();
            Assert.Equal([inner[0], outer[1], _after], Tab(window, 3));

            foreach (var (from, to) in new[] { (outer[1], outer[0]), (outer[0], outer[1]), (inner[0], inner[1]), (inner[1], inner[0]) })
            {
                from.Focus();
                window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
                Assert.True(to.IsFocused);
                Assert.Equal((true, false), (to.IsChecked, from.IsChecked));
            }
            Assert.Equal((true, true), (outer[1].IsChecked, inner[0].IsChecked));
        });
    }

    [AvaloniaFact]
    public void Two_group_names_in_one_panel_are_two_groups()
    {
        var options = Options(4);
        foreach (var (option, i) in options.Select((option, i) => (option, i))) option.GroupName = i < 2 ? "after" : "reviewer";
        options[1].IsChecked = true;
        WithWindow(Group(options), window =>
        {
            _before.Focus();
            Assert.Equal([options[1], options[2], _after], Tab(window, 3));
            options[1].Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Assert.True(options[0].IsFocused);
            Assert.All(options.Skip(2), option => Assert.False(option.IsChecked));

            options[2].GroupName = "after";
            _before.Focus();
            Assert.Equal([options[0], options[3], _after], Tab(window, 3));
        });
    }

    [AvaloniaFact]
    public void The_label_names_the_group()
    {
        var group = Group(Options(2));
        group.Children.Add(new TextBlock { Classes = { "hint" }, Text = "You can change it later." });
        WithWindow(group, _ =>
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(group);
            Assert.Equal((AutomationControlType.Group, "After the run", true), (peer.GetAutomationControlType(), peer.GetName(), peer.IsControlElement()));
            Assert.Equal("You can change it later.", peer.GetHelpText());
        });
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void An_error_turns_every_edge_red_but_those_that_are_off(string variant)
    {
        var options = Options(3);
        options[0].IsChecked = true;
        options[2].IsEnabled = false;
        var error = new TextBlock { Classes = { "error" } };
        var group = Group([.. options, error]);
        WithWindow(group, _ =>
        {
            Assert.Equal(["Indigo", "LineStrong", "Line"], Edges());
            error.Text = "Pick another";
            Assert.Equal(["SignalFail", "SignalFail", "Line"], Edges());
            Assert.Equal("Pick another", ControlAutomationPeer.CreatePeerForElement(group).GetHelpText());
            error.Text = null;
            Assert.Equal(["Indigo", "LineStrong", "Line"], Edges());

            IEnumerable<string> Edges() => options.Select(option => new[] { "Indigo", "LineStrong", "Line", "SignalFail" }
                .Single(token => Resource<Color>(token, variant) == ColourOf(Part(option, "Box").BorderBrush)));
        }, variant);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void An_option_uses_the_tokens_in_every_state(string variant)
    {
        var options = Options(2);
        options[0].IsChecked = true;
        WithWindow(Group(options), window =>
        {
            Expect(options[0], "Surface", "Indigo", "Indigo", "Ink");
            Expect(options[1], "Surface", "LineStrong", null, "Ink");
            window.MouseMove(options[1].TranslatePoint(new Point(30, 8), window)!.Value);
            Expect(options[1], "Surface", "InkMuted", null, "Ink");
            window.MouseMove(options[0].TranslatePoint(new Point(30, 8), window)!.Value);
            Expect(options[0], "Surface", "Indigo", "Indigo", "Ink");
            foreach (var option in options) option.IsEnabled = false;
            Expect(options[0], "SurfaceSunken", "Line", "InkMuted", "InkMuted");
            Expect(options[1], "SurfaceSunken", "Line", null, "InkMuted");
        }, variant);

        void Expect(RadioButton option, string fill, string edge, string? mark, string text)
        {
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(Part(option, "Box").Background));
            Assert.Equal(Resource<Color>(edge, variant), ColourOf(Part(option, "Box").BorderBrush));
            if (mark is null) Assert.Null(Part(option, "Mark").Background);
            else Assert.Equal(Resource<Color>(mark, variant), ColourOf(Part(option, "Mark").Background));
            Assert.Equal(Resource<Color>(text, variant), ColourOf(option.Foreground));
        }
    }

    [AvaloniaFact]
    public void Without_the_class_the_stops_are_avalonias()
    {
        var options = Options(2);
        var group = Group(options);
        WithWindow(group, _ =>
        {
            Assert.False(options[1].IsTabStop);
            group.Classes.Clear();
            Assert.All(options, option => Assert.True(option.IsTabStop));
        });
    }

    private sealed class Command(Action run) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => run();
    }

    private static List<RadioButton> Options(int count) => [.. Enumerable.Range(1, count).Select(i => new RadioButton { Content = $"Option {i}" })];

    private static StackPanel Group(IEnumerable<Control> parts)
    {
        var group = new StackPanel { Classes = { "radios" }, Children = { new Label { Content = "After the run" } } };
        group.Children.AddRange(parts);
        return group;
    }

    private static Border Part(RadioButton option, string name) => option.GetVisualDescendants().OfType<Border>().Single(part => part.Name == name);

    /// <summary>What has the focus after each press of Tab.</summary>
    private static List<IInputElement?> Tab(Window window, int times, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        var focused = new List<IInputElement?>();
        for (var i = 0; i < times; i++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, modifiers);
            focused.Add(window.FocusManager!.GetFocusedElement());
        }
        return focused;
    }

    private void WithWindow(StackPanel group, Action<Window> check, string variant = "Light")
    {
        var window = Show(new StackPanel { Children = { _before, group, _after } }, variant, 300, 300);
        try
        {
            check(window);
        }
        finally
        {
            window.Close();
        }
    }
}
