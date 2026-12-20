using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.Floating;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class TooltipTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_tooltip_uses_the_tokens_and_does_not_fade(string variant)
    {
        var (button, tip) = WithTip("Run again");
        var window = Open(button, variant);
        var box = tip.GetVisualDescendants().OfType<Border>().First();
        Assert.Equal(Resource<Color>("Ink", variant), ColourOf(box.Background));
        Assert.Equal(Resource<Color>("Surface", variant), ColourOf(tip.Foreground));
        Assert.Equal(Resource<CornerRadius>("RadiusS"), box.CornerRadius);
        Assert.Equal(Resource<BoxShadows>("ShadowOverlay", variant), box.BoxShadow);
        Assert.Equal(1, tip.Opacity);
        Assert.Empty(tip.Transitions ?? []);
        window.Close();
    }

    [AvaloniaFact]
    public void It_opens_on_keyboard_focus_below_its_control_and_closes_when_the_focus_leaves()
    {
        var (button, tip) = WithTip("Run again");
        var other = new Button { Content = "Other" };
        var window = Open(new StackPanel { Children = { button, other } });
        Assert.True(ToolTip.GetIsOpen(button));
        Assert.Equal(PlaceOf(button, window).Bottom + 8, PlaceOf(tip, window).Top);
        Assert.Equal(PlaceOf(button, window).Center.X, PlaceOf(tip, window).Center.X, 1d);
        Press(window, PhysicalKey.Tab);
        Assert.Same(other, window.FocusManager!.GetFocusedElement());
        Assert.False(ToolTip.GetIsOpen(button));
        Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.True(ToolTip.GetIsOpen(button));
        window.Close();
    }

    [AvaloniaFact]
    public void In_a_window_of_its_own_it_has_the_same_place()
    {
        // Opened from code, because the headless platform gives a popup's window the focus. A desktop doesn't.
        using var popups = new PopupWindows(true);
        var (button, tip) = WithTip("Run again");
        var window = Show(Place(button), "Light", 800, 400);
        ToolTip.SetIsOpen(button, true);
        Settle(window);
        Assert.IsType<PopupRoot>(TopLevel.GetTopLevel(tip));
        Assert.Equal(PlaceOf(button, window).Bottom + 8, PlaceOf(tip, window).Top);
        Assert.Equal(PlaceOf(button, window).Center.X, PlaceOf(tip, window).Center.X, 1d);
        Assert.Equal(new Thickness(20, 8, 20, 28), tip.Margin);
        window.Close();
    }

    [AvaloniaFact]
    public void A_click_and_focus_from_code_do_not_open_it()
    {
        var (button, _) = WithTip("Run again");
        var window = Show(Place(button), "Light", 800, 400);
        button.Focus();
        Assert.False(ToolTip.GetIsOpen(button));
        button.Focus(NavigationMethod.Pointer);
        Assert.False(ToolTip.GetIsOpen(button));
        window.Close();
    }

    [AvaloniaFact]
    public void The_apps_own_placement_wins()
    {
        var (button, tip) = WithTip("Merges the worktree");
        ToolTip.SetPlacement(button, PlacementMode.Top);
        var window = Open(button);
        Assert.Equal(PlaceOf(button, window).Top - 8, PlaceOf(tip, window).Bottom);
        window.Close();

        (button, _) = WithTip("Merges the worktree");
        ToolTip.SetPlacement(button, PlacementMode.Pointer);
        window = Open(button);
        // Avalonia's own offset, which is for the pointer.
        Assert.Equal((PlacementMode.Pointer, 20d), (ToolTip.GetPlacement(button), ToolTip.GetVerticalOffset(button)));
        window.Close();
    }

    [AvaloniaFact]
    public void A_long_text_wraps_at_the_widest()
    {
        var (button, tip) = WithTip(string.Join(' ', Enumerable.Repeat("/home/runs/worktree", 12)));
        var window = Open(button);
        Assert.InRange(tip.Bounds.Width, 200, 320);
        Assert.True(tip.Bounds.Height > 40, $"{tip.Bounds.Height}");
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_a_tip_opened_by_focus_first_and_the_dialog_next()
    {
        var (button, _) = WithTip("Run again");
        var (cancel, cancels) = Cancel();
        var window = Open(new StackPanel { Children = { button, cancel } });
        Assert.True(ToolTip.GetIsOpen(button));
        Press(window, PhysicalKey.Escape);
        Assert.Equal((false, 0), (ToolTip.GetIsOpen(button), cancels.Count));
        Press(window, PhysicalKey.Escape);
        Assert.Single(cancels);
        window.Close();
    }

    [AvaloniaFact]
    public void Escape_closes_a_hovered_tip_with_the_focus_elsewhere()
    {
        var (button, _) = WithTip("Run again");
        ToolTip.SetShowDelay(button, 0);
        var box = new TextBox();
        var (cancel, cancels) = Cancel();
        var window = Show(Place(new StackPanel { Children = { button, box, cancel } }), "Light", 800, 400);
        box.Focus();
        var middle = PlaceOf(button, window).Center;
        Hover(middle);
        Assert.True(ToolTip.GetIsOpen(button));
        Press(window, PhysicalKey.Escape);
        Assert.Equal((false, 0), (ToolTip.GetIsOpen(button), cancels.Count));
        Assert.Same(box, window.FocusManager!.GetFocusedElement());
        // It stays closed under the pointer, and opens when the pointer comes back.
        Hover(middle + new Vector(1, 0));
        Assert.False(ToolTip.GetIsOpen(button));
        Hover(new Point(790, 390));
        Hover(middle);
        Assert.True(ToolTip.GetIsOpen(button));
        window.Close();

        void Hover(Point at)
        {
            window.MouseMove(at);
            Settle(window);
        }
    }

    [AvaloniaFact]
    public void In_a_drawer_Escape_closes_the_tip_first_and_the_drawer_next()
    {
        var item = new RadioButton { Classes = { "nav" }, IsChecked = true, Content = new DockPanel { Children = { new PathIcon(), new TextBlock { Text = "Runs" } } } };
        ToolTip.SetTip(item, "Runs");
        var toggle = new ToggleButton { Classes = { "icon", "sidebar-toggle" }, Content = new PathIcon() };
        var shell = new SplitView { Classes = { "app-shell" }, Pane = new StackPanel { Children = { item } }, Content = new StackPanel { Children = { toggle } } };
        toggle.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(SplitView.IsPaneOpen)) { Source = shell, Mode = BindingMode.TwoWay });
        var window = Show(shell, "Light", 500, 300);
        Settle(window);
        toggle.Focus(NavigationMethod.Tab);
        Press(window, PhysicalKey.Space);
        Assert.Same(item, window.FocusManager!.GetFocusedElement());
        Assert.True(ToolTip.GetIsOpen(item));
        Press(window, PhysicalKey.Escape);
        Assert.Equal((false, true), (ToolTip.GetIsOpen(item), shell.IsPaneOpen));
        Press(window, PhysicalKey.Escape);
        Assert.False(shell.IsPaneOpen);
        window.Close();
    }

    [AvaloniaFact]
    public void One_that_the_app_opens_itself_is_left_alone()
    {
        var (button, _) = WithTip("Run again");
        ToolTip.SetServiceEnabled(button, false);
        var window = Open(button);
        Assert.False(ToolTip.GetIsOpen(button));
        ToolTip.SetIsOpen(button, true);
        Press(window, PhysicalKey.Escape);
        Assert.True(ToolTip.GetIsOpen(button));
        window.Close();
    }

    [AvaloniaFact]
    public void It_works_round_a_focused_part_and_in_a_data_template()
    {
        var number = new NumericUpDown { Width = 120 };
        ToolTip.SetTip(number, "Runs at once");
        var window = Open(number);
        Assert.IsType<TextBox>(window.FocusManager!.GetFocusedElement());
        Assert.True(ToolTip.GetIsOpen(number));
        window.Close();

        Button? inner = null;
        window = Open(new ItemsControl { ItemsSource = new[] { "a" }, ItemTemplate = new FuncDataTemplate<string>((_, _) => inner = WithTip("Run again").Button) });
        Assert.True(ToolTip.GetIsOpen(inner!));
        window.Close();
    }

    [AvaloniaFact]
    public void Taking_the_control_out_closes_the_tip_and_it_works_again_after()
    {
        var (button, tip) = WithTip("Run again");
        var panel = new StackPanel { Children = { button, new Button { Content = "Other" } } };
        var window = Open(panel);
        Assert.True(ToolTip.GetIsOpen(button));
        panel.Children.Remove(button);
        Settle(window);
        Assert.False(ToolTip.GetIsOpen(button));
        panel.Children.Insert(0, button);
        Settle(window);
        button.Focus(NavigationMethod.Tab);
        Settle(window);
        Assert.Equal(PlaceOf(button, window).Bottom + 8, PlaceOf(tip, window).Top);
        window.Close();
    }

    [AvaloniaFact]
    public void A_closed_window_with_an_open_tip_can_be_collected()
    {
        Assert.Empty(StillAlive(OpenAndClose()));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] OpenAndClose()
        {
            var (button, tip) = WithTip("Run again");
            var window = Open(button);
            Assert.True(ToolTip.GetIsOpen(button));
            window.Close();
            return [new(window), new(button), new(tip)];
        }
    }

    /// <summary>A button with a ToolTip of its own, which Avalonia shows as it is, so a test can look at it.</summary>
    private static (Button Button, ToolTip Tip) WithTip(string text)
    {
        var (button, tip) = (new Button { Content = "Run" }, new ToolTip { Content = text });
        ToolTip.SetTip(button, tip);
        return (button, tip);
    }

    private static (Button, List<object?>) Cancel()
    {
        var clicks = new List<object?>();
        var button = new Button { Content = "Cancel", IsCancel = true };
        button.Click += (sender, _) => clicks.Add(sender);
        return (button, clicks);
    }

    private static Border Place(Control control)
    {
        control.HorizontalAlignment = HorizontalAlignment.Left;
        control.VerticalAlignment = VerticalAlignment.Top;
        return new Border { Padding = new Thickness(300, 100, 0, 0), Child = control };
    }

    /// <summary>Shows a control and goes to the first part that takes the focus with the Tab key.</summary>
    private static Window Open(Control control, string variant = "Light")
    {
        var window = Show(Place(control), variant, 800, 400);
        Press(window, PhysicalKey.Tab);
        return window;
    }
}
