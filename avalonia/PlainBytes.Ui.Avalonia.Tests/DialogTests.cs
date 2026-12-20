using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.Floating;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class DialogTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_panel_uses_the_tokens_and_its_shadow_is_not_cut(string variant)
    {
        using var scene = new Scene(variant: variant);
        scene.Open();
        var box = scene.Panel.GetVisualDescendants().OfType<Border>().First();
        Assert.Equal(Resource<Color>("SurfaceRaised", variant), ColourOf(box.Background));
        Assert.Equal(Resource<Color>("Line", variant), ColourOf(box.BorderBrush));
        Assert.Equal(Resource<CornerRadius>("RadiusL"), box.CornerRadius);
        Assert.Equal(Resource<BoxShadows>("ShadowOverlay", variant), box.BoxShadow);
        Assert.Equal((WindowDecorations.None, false, false), (scene.Dialog.WindowDecorations, scene.Dialog.CanResize, scene.Dialog.ShowInTaskbar));
        using var frame = scene.Dialog.CaptureRenderedFrame()!;
        var place = PlaceOf(scene.Panel, scene.Dialog);
        Assert.Equal(new Rect(scene.Dialog.Bounds.Size).Deflate(new Thickness(20, 28)), place);
        // The owner shows through round the panel.
        Assert.Equal(0, Pixel(frame, 0, 0).A);
        Assert.InRange(Pixel(frame, new Point(place.Center.X, place.Bottom + 8)).A, 1, 254);
        Assert.Contains(scene.Panel.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Delete this run?" && text.FontSize == 16);
    }

    [AvaloniaFact]
    public void It_is_in_the_middle_of_its_owner_and_as_wide_as_its_resource()
    {
        using var scene = new Scene();
        scene.Open();
        Assert.Equal(480, scene.Panel.Bounds.Width);
        AssertCentred(scene);

        using var wide = new Scene();
        wide.Dialog.Resources["DialogWidth"] = 640d;
        wide.Open();
        Assert.Equal(640, wide.Panel.Bounds.Width);
        AssertCentred(wide);

        static void AssertCentred(Scene scene)
        {
            var (panel, owner) = (PlaceOf(scene.Panel, scene.Owner).Center, new Rect(scene.Owner.Bounds.Size).Center);
            Assert.Equal(owner.X, panel.X, 1d);
            Assert.Equal(owner.Y, panel.Y, 1d);
        }
    }

    [AvaloniaFact]
    public void A_scrim_covers_the_owner_while_it_is_open()
    {
        using var scene = new Scene();
        scene.Open();
        var scrim = Assert.IsType<Border>(Assert.Single(scene.Scrims));
        Assert.Equal(Resource<Color>("Scrim"), ColourOf(scrim.Background));
        Assert.Equal(new Rect(scene.Owner.Bounds.Size), PlaceOf(scrim, scene.Owner));
        scene.Owner.Width = 1000;
        Settle(scene.Owner);
        Assert.Equal(1000, scrim.Bounds.Width);
        scene.Dialog.Close();
        Settle(scene.Owner);
        Assert.Empty(scene.Scrims);
    }

    [AvaloniaFact]
    public void A_dialog_over_a_dialog_covers_only_the_panel()
    {
        using var scene = new Scene();
        scene.Open();
        var second = new Window { Classes = { "dialog" }, Title = "Sure?", Content = new Button { Content = "Yes" } };
        _ = second.ShowDialog(scene.Dialog);
        Settle(scene.Dialog);
        var scrim = Assert.IsType<Border>(Assert.Single(OverlayLayer.GetOverlayLayer(scene.Dialog)!.Children));
        Assert.Equal(PlaceOf(scene.Panel, scene.Dialog), PlaceOf(scrim, scene.Dialog));
        Assert.Equal(scene.Panel.CornerRadius, scrim.CornerRadius);
        second.Close();
        Settle(scene.Dialog);
        Assert.Empty(OverlayLayer.GetOverlayLayer(scene.Dialog)!.Children);
    }

    [AvaloniaFact]
    public void Hidden_it_takes_its_scrim_along_and_it_can_be_shown_again()
    {
        using var scene = new Scene();
        scene.Open();
        scene.Dialog.Hide();
        Settle(scene.Owner);
        Assert.Empty(scene.Scrims);
        scene.Open();
        Assert.Single(scene.Scrims);
        Assert.Same(scene.Keep, scene.Focused);
    }

    [AvaloniaFact]
    public void The_gallery_opens_a_dialog_in_its_theme()
    {
        var gallery = new Gallery.MainWindow { RequestedThemeVariant = ThemeVariant.Dark };
        gallery.Show();
        Settle(gallery);
        var button = gallery.GetVisualDescendants().OfType<Button>().Single(button => button.Content is "Open a dialog");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle(gallery);
        var dialog = Assert.Single(gallery.OwnedWindows);
        Assert.Contains("dialog", dialog.Classes);
        Assert.Equal(ThemeVariant.Dark, dialog.ActualThemeVariant);
        Press(dialog, PhysicalKey.Escape);
        Assert.Empty(gallery.OwnedWindows);
        gallery.Close();
    }

    [AvaloniaFact]
    public void A_window_that_is_not_modal_has_no_scrim()
    {
        using var scene = new Scene();
        scene.Dialog.Show(scene.Owner);
        Settle(scene.Dialog);
        Assert.Empty(scene.Scrims);
    }

    [AvaloniaFact]
    public void A_long_body_scrolls_with_the_actions_in_view()
    {
        using var scene = new Scene();
        var text = new TextBlock { Text = string.Join(' ', Enumerable.Repeat("All of these runs will be removed.", 2000)) };
        var viewer = new ScrollViewer { Content = text };
        var actions = new StackPanel { Classes = { "actions" }, Children = { new Button { Content = "Close", IsCancel = true } }, [Grid.RowProperty] = 1 };
        scene.Dialog.Content = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { viewer, actions } };
        scene.Open();
        var screen = scene.Owner.Screens.ScreenFromWindow(scene.Owner)!;
        Assert.True(scene.Dialog.Bounds.Height <= screen.WorkingArea.Height / screen.Scaling, $"{scene.Dialog.Bounds} on {screen.WorkingArea}");
        Assert.True(viewer.Extent.Height > viewer.Viewport.Height);
        Assert.Equal(PlaceOf(scene.Panel, scene.Dialog).Bottom - 25, PlaceOf(actions, scene.Dialog).Bottom);
    }

    [AvaloniaFact]
    public void The_focus_starts_on_the_safe_button_the_first_field_or_the_default_button()
    {
        using (var scene = new Scene(new TextBox()))
        {
            scene.Open();
            Assert.Same(scene.Keep, scene.Focused);
        }
        var field = new TextBox();
        using (var scene = new Scene(field))
        {
            scene.Delete.Classes.Remove("danger-fill");
            scene.Open();
            Assert.Same(field, scene.Focused);
        }
        using (var scene = new Scene())
        {
            scene.Delete.Classes.Remove("danger-fill");
            scene.Delete.IsDefault = true;
            scene.Open();
            Assert.Same(scene.Delete, scene.Focused);
        }
        using (var scene = new Scene())
        {
            scene.Dialog.Opened += (_, _) => scene.Delete.Focus();
            scene.Open();
            Assert.Same(scene.Delete, scene.Focused);
        }
    }

    [AvaloniaTheory]
    [InlineData(NavigationMethod.Tab, true)]
    [InlineData(NavigationMethod.Pointer, false)]
    public void The_first_focus_has_a_ring_only_after_a_key(NavigationMethod method, bool hasRing)
    {
        using var scene = new Scene();
        scene.Opener.Focus(method);
        scene.Open();
        Assert.Equal(hasRing, scene.Keep.Classes.Contains(":focus-visible"));
    }

    [AvaloniaFact]
    public async Task The_keys_stay_inside_and_Escape_cancels()
    {
        using var scene = new Scene();
        scene.Opener.Focus(NavigationMethod.Tab);
        scene.Open();
        Press(scene.Dialog, PhysicalKey.Tab);
        Assert.Same(scene.Delete, scene.Focused);
        Press(scene.Dialog, PhysicalKey.Tab);
        Assert.Same(scene.Keep, scene.Focused);
        ToolTip.SetTip(scene.Delete, "Removes it");
        Press(scene.Dialog, PhysicalKey.Tab);
        Assert.True(ToolTip.GetIsOpen(scene.Delete));
        // The tooltip first.
        Press(scene.Dialog, PhysicalKey.Escape);
        Assert.Equal((false, true), (ToolTip.GetIsOpen(scene.Delete), scene.Dialog.IsVisible));
        Press(scene.Dialog, PhysicalKey.Escape);
        Assert.False(scene.Dialog.IsVisible);
        Assert.False(await scene.Result!);
        Settle(scene.Owner);
        Assert.Same(scene.Opener, scene.Owner.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task Enter_presses_the_default_button_also_from_a_field()
    {
        using var scene = new Scene(new TextBox());
        scene.Delete.Classes.Remove("danger-fill");
        scene.Delete.IsDefault = true;
        scene.Open();
        Press(scene.Dialog, PhysicalKey.Enter);
        Assert.False(scene.Dialog.IsVisible);
        Assert.True(await scene.Result!);
    }

    [AvaloniaFact]
    public void Dragging_the_title_moves_the_window_and_the_body_does_not()
    {
        using var scene = new Scene();
        scene.Open();
        var panel = PlaceOf(scene.Panel, scene.Dialog);
        Assert.True(IsHandle(panel.TopLeft + new Point(60, 30)));
        Assert.False(IsHandle(PlaceOf(scene.Body, scene.Dialog).Center));
        Assert.False(IsHandle(new Point(4, 4)));

        bool IsHandle(Point point) => DialogWindow.IsTitleAt(scene.Dialog, point);
    }

    [AvaloniaFact]
    public async Task Closed_in_another_way_the_result_is_false()
    {
        using var scene = new Scene();
        scene.Open();
        scene.Dialog.Close();
        Assert.False(await scene.Result!);
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_the_title_and_the_body()
    {
        using var scene = new Scene(new StackPanel { Classes = { "field" }, Children = { new Label { Content = "Name" }, new TextBox(), new TextBlock { Classes = { "hint" }, Text = "Type it" } } });
        ((TextBlock)scene.Body.Children[0]).Inlines!.AddRange([new Run("The branch "), new Run("checkout") { FontWeight = FontWeight.Bold }, new Run(" goes.")]);
        scene.Open();
        var peer = ControlAutomationPeer.CreatePeerForElement(scene.Dialog);
        Assert.Equal(("Delete this run?", "The branch checkout goes."), (peer.GetName(), peer.GetHelpText()));

        using var own = new Scene();
        AutomationProperties.SetHelpText(own.Dialog, "My own");
        own.Open();
        Assert.Equal("My own", AutomationProperties.GetHelpText(own.Dialog));
    }

    [AvaloniaFact]
    public void Without_transparency_it_fills_its_window_with_square_corners()
    {
        using var scene = new Scene();
        scene.Open();
        // What a platform without it reports. The headless one always has it.
        typeof(TopLevel).GetProperty(nameof(TopLevel.ActualTransparencyLevel))!.SetValue(scene.Dialog, WindowTransparencyLevel.None);
        Settle(scene.Dialog);
        Assert.Equal(new Rect(scene.Dialog.Bounds.Size), PlaceOf(scene.Panel, scene.Dialog));
        Assert.Equal(default, scene.Panel.CornerRadius);
    }

    [AvaloniaFact]
    public void A_plain_text_wraps_and_right_to_left_puts_the_actions_at_the_left()
    {
        using var scene = new Scene();
        var text = (TextBlock)scene.Body.Children[0];
        text.Text = string.Join(' ', Enumerable.Repeat("It can't be undone.", 10));
        scene.Dialog.FlowDirection = FlowDirection.RightToLeft;
        scene.Open();
        Assert.Equal(480 - 50, text.Bounds.Width);
        Assert.Equal(0, text.Bounds.Height % 20);
        Assert.True(text.Bounds.Height >= 40);
        var (panel, delete, keep) = (PlaceOf(scene.Panel, scene.Dialog), PlaceOf(scene.Delete, scene.Dialog), PlaceOf(scene.Keep, scene.Dialog));
        Assert.Equal(panel.Left + 25, delete.Left);
        Assert.Equal(delete.Right + 8, keep.Left);
    }

    [AvaloniaFact]
    public void A_closed_dialog_can_be_collected_while_its_owner_stays()
    {
        using var popups = new PopupWindows(false);
        var owner = Show(new Button { Content = "Open" }, "Light", 900, 600);
        Assert.Empty(StillAlive(OpenAndClose(owner)));
        owner.Close();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] OpenAndClose(Window owner)
        {
            var dialog = new Window { Classes = { "dialog" }, Title = "Sure?", Content = new Button { Content = "Yes" } };
            _ = dialog.ShowDialog(owner);
            Settle(dialog);
            var scrim = OverlayLayer.GetOverlayLayer(owner)!.Children.Single();
            dialog.Close();
            Settle(owner);
            return [new(dialog), new(scrim), new(dialog.Content)];
        }
    }

    private sealed class Scene : IDisposable
    {
        public Scene(Control? more = null, string variant = "Light")
        {
            Owner = Show(Opener, variant, 900, 600);
            // Its activation is queued, and would take the focus from a dialog that opens before it.
            Settle(Owner);
            Body = new StackPanel { Children = { new TextBlock { Text = "It can't be undone." } } };
            if (more is not null) Body.Children.Add(more);
            Body.Children.Add(new StackPanel { Classes = { "actions" }, Children = { Keep, Delete } });
            Dialog = new Window { Classes = { "dialog" }, Title = "Delete this run?", Content = Body, RequestedThemeVariant = Variant(variant) };
            Keep.Click += (_, _) => Dialog.Close(false);
            Delete.Click += (_, _) => Dialog.Close(true);
        }

        public Button Opener { get; } = new() { Content = "Open", HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        public Button Keep { get; } = new() { Content = "Keep run", IsCancel = true };
        public Button Delete { get; } = new() { Content = "Delete run", Classes = { "danger-fill" } };
        public StackPanel Body { get; }
        public Window Owner { get; }
        public Window Dialog { get; }
        public Task<bool>? Result { get; private set; }

        public object? Focused => Dialog.FocusManager!.GetFocusedElement();
        public IReadOnlyList<Control> Scrims => OverlayLayer.GetOverlayLayer(Owner)!.Children;
        public HeaderedContentControl Panel => Dialog.GetVisualDescendants().OfType<HeaderedContentControl>().Single(panel => panel.TemplatedParent == Dialog);

        public void Open()
        {
            Result = Dialog.ShowDialog<bool>(Owner);
            Settle(Dialog);
            Settle(Owner);
        }

        public void Dispose()
        {
            Dialog.Close();
            Owner.Close();
        }
    }
}
