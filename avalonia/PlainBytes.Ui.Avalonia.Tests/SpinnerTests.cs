using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class SpinnerTests
{
    private const string Key = "ReduceMotion";

    // The corners of the hexagon on the 24px grid, clockwise from the top.
    private static readonly Point[] Corners = [new(12, 2), new(20.66, 7), new(20.66, 17), new(12, 22), new(3.34, 17), new(3.34, 7)];

    [AvaloniaTheory]
    [InlineData("", 16)]
    [InlineData("m", 20)]
    [InlineData("l", 32)]
    [InlineData("rhombi", 16)]
    [InlineData("rhombi l", 32)]
    public void The_classes_set_the_size(string classes, double size)
    {
        using var scene = new Scene(classes);
        Assert.Equal(new Size(size, size), scene.Spinner.Bounds.Size);
        Assert.Equal(new Size(size, size), scene.Drawing.Bounds.Size);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task The_dash_runs_clockwise(string variant)
    {
        using var scene = new Scene("l", variant);
        var sides = new List<int>();
        double before = 0, travelled = 0;
        for (var i = 0; travelled < 1.2 && i < 500; i++)
        {
            using var frame = await scene.NextFrame();
            var turn = scene.Turn;
            travelled += (turn - before + 1) % 1;
            before = turn;

            // The dash starts at the turn and is 28% long. Its middle has the full colour, and the other side is pale.
            Assert.Equal(Resource<Color>("Indigo", variant), scene.At(frame, OnHexagon(turn + 0.14)));
            Assert.NotEqual(Resource<Color>("Indigo", variant), scene.At(frame, OnHexagon(turn + 0.64)));

            var full = Enumerable.Range(0, 6).Where(side => scene.At(frame, OnHexagon((side + 0.5) / 6)) == Resource<Color>("Indigo", variant)).ToList();
            if (full.Count == 1 && (sides.Count == 0 || sides[^1] != full[0])) sides.Add(full[0]);
        }

        Assert.True(sides.Count >= 6, $"Only saw sides {string.Join(", ", sides)}");
        Assert.All(sides.Zip(sides.Skip(1)), pair => Assert.Equal((pair.First + 1) % 6, pair.Second));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task The_rhombi_light_in_turn_from_the_top(string variant)
    {
        using var scene = new Scene("rhombi l", variant);
        var seen = new List<int>();
        double before = 0, travelled = 0;
        for (var i = 0; travelled < 1.5 && i < 500; i++)
        {
            using var frame = await scene.NextFrame();
            travelled += (scene.Turn - before + 1) % 1;
            before = scene.Turn;
            var lit = Assert.Single(Lit(scene, frame, variant));
            if (seen.Count == 0 || seen[^1] != lit) seen.Add(lit);
        }

        Assert.True(seen.Count >= 4, $"Only saw {string.Join(", ", seen)}");
        Assert.Equal(0, seen[0]);
        Assert.All(seen.Zip(seen.Skip(1)), pair => Assert.Equal((pair.First + 1) % 3, pair.Second));
    }

    // The turn is all that asks for a redraw while it runs.
    [AvaloniaTheory]
    [InlineData("", true)]
    [InlineData("", false)]
    [InlineData("rhombi", true)]
    [InlineData("rhombi", false)]
    public async Task A_hidden_spinner_stands_still(string classes, bool hideParent)
    {
        using var scene = new Scene(classes);
        Visual hidden = hideParent ? scene.Parent : scene.Spinner;
        Assert.True(await scene.Moves());

        hidden.IsVisible = false;
        await scene.Run(2);
        Assert.False(await scene.Moves());

        hidden.IsVisible = true;
        await scene.Run(2);
        Assert.True(await scene.Moves());
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("rhombi")]
    public async Task A_removed_spinner_stands_still(string classes)
    {
        using var scene = new Scene(classes);
        Assert.True(await scene.Moves());

        scene.Parent.Children.Clear();
        await scene.Run(2);
        Assert.False(await scene.Moves());

        scene.Parent.Children.Add(scene.Spinner);
        await scene.Run(2);
        Assert.True(await scene.Moves());
    }

    // Both keep their content in the logical tree, so its styles stay applied.
    [AvaloniaTheory]
    [InlineData("tab", false, false)]
    [InlineData("tab", true, false)]
    [InlineData("popup", false, false)]
    [InlineData("popup", true, false)]
    [InlineData("tab", false, true)]
    [InlineData("popup", false, true)]
    public async Task It_turns_each_time_a_tab_or_a_popup_shows_it(string place, bool isInStatus, bool changesWhileAway)
    {
        Control content = isInStatus ? new ContentControl { Content = "running", Classes = { "status", "running" } } : new PathIcon { Classes = { "spinner" } };
        var tabs = new TabControl { Items = { new TabItem { Header = "Run" }, new TabItem { Header = "Log", Content = "Log" } } };
        var popup = new Popup();
        if (place == "tab") ((TabItem)tabs.Items[0]!).Content = content;
        else popup.Child = content;
        var window = Show(new Panel { Children = { tabs, popup } }, "Light", 400, 300);
        try
        {
            for (var i = 0; i < 3; i++)
            {
                SetShown(true);
                await Scene.Frames(3);
                var drawing = content.GetVisualDescendants().OfType<Control>().Single(control => control.GetType().Name == "SpinnerDrawing");
                Assert.True(await Scene.Moves(drawing), $"It stands still the {i + 1}. time");

                SetShown(false);
                await Scene.Frames(2);
                Assert.False(await Scene.Moves(drawing));
                // A change of the setting while it is away doesn't start it too early.
                if (changesWhileAway) window.Resources[Key] = true;
                if (changesWhileAway) window.Resources[Key] = false;
                await Scene.Frames(2);
            }
        }
        finally
        {
            window.Close();
        }

        void SetShown(bool isShown)
        {
            if (place == "tab") tabs.SelectedIndex = isShown ? 0 : 1;
            else popup.IsOpen = isShown;
        }
    }

    [AvaloniaTheory]
    [InlineData("l")]
    [InlineData("rhombi l")]
    public async Task An_app_turns_motion_off_and_on_while_it_runs(string classes)
    {
        using var scene = new Scene(classes);
        Assert.True(await scene.Moves());

        scene.Window.Resources[Key] = true;
        await scene.Run(2);
        Assert.False(await scene.Moves());
        await AssertStillLook();

        scene.Window.Resources[Key] = false;
        await scene.Run(2);
        Assert.True(await scene.Moves());

        scene.Window.Resources[Key] = true;
        await scene.Run(2);
        Assert.False(await scene.Moves());
        // Without the key, the system decides again. Nothing asks for less motion on Linux, and CI runs there.
        scene.Window.Resources.Remove(Key);
        await scene.Run(2);
        if (OperatingSystem.IsLinux()) Assert.True(await scene.Moves());

        async Task AssertStillLook()
        {
            using var frame = await scene.NextFrame();
            if (classes.Contains("rhombi")) Assert.Equal([0, 1, 2], Lit(scene, frame, "Light"));
            else Assert.All(Enumerable.Range(0, 6), side => Assert.Equal(Resource<Color>("Indigo"), scene.At(frame, OnHexagon((side + 0.5) / 6))));
        }
    }

    [AvaloniaFact]
    public async Task It_takes_the_foreground_it_is_given()
    {
        using var scene = new Scene("rhombi l");
        scene.Window.Resources[Key] = true;
        scene.Spinner.Foreground = new SolidColorBrush(Resource<Color>("InkMuted"));
        await scene.Run(2);
        using var frame = await scene.NextFrame();
        Assert.Equal(Resource<Color>("InkMuted"), scene.At(frame, new Point(12, 12)));
    }

    [AvaloniaFact]
    public void A_screen_reader_gets_its_name()
    {
        using var scene = new Scene("");
        AutomationProperties.SetName(scene.Spinner, "Loading run");
        var peer = ControlAutomationPeer.CreatePeerForElement(scene.Spinner);
        Assert.Equal("Loading run", peer.GetName());
        Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
        Assert.True(peer.IsControlElement() && peer.IsContentElement());

        AutomationProperties.SetAccessibilityView(scene.Spinner, AccessibilityView.Raw);
        Assert.False(peer.IsControlElement() || peer.IsContentElement());
    }

    [AvaloniaFact]
    public void The_keyboard_skips_it()
    {
        using var scene = new Scene("");
        Assert.False(scene.Spinner.Focusable);
    }

    /// <summary>A point of the hexagon, as a part of the way round from the top, clockwise.</summary>
    private static Point OnHexagon(double part)
    {
        var at = part % 1 * Corners.Length;
        var (from, to) = (Corners[(int)at], Corners[((int)at + 1) % Corners.Length]);
        return from + (to - from) * (at - (int)at);
    }

    /// <summary>The rhombi that have the full colour, from the top.</summary>
    private static List<int> Lit(Scene scene, WriteableBitmap frame, string variant) =>
        [.. Enumerable.Range(0, 3).Where(i => scene.At(frame, new Point(12, 5 + 7 * i)) == Resource<Color>("Indigo", variant))];

    /// <summary>One spinner on the page's surface, in a panel that a test can hide.</summary>
    private sealed class Scene : IDisposable
    {
        public Scene(string classes, string variant = "Light")
        {
            Spinner.Classes.Add("spinner");
            Spinner.Classes.AddRange(classes.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            Parent.Children.Add(Spinner);
            Window = Show(Parent, variant);
            Window.Background = new SolidColorBrush(Resource<Color>("Surface", variant));
            Window.UpdateLayout();
            Drawing = Assert.Single(Spinner.GetVisualDescendants().OfType<Control>());
        }

        public Window Window { get; }

        public Panel Parent { get; } = new();

        public PathIcon Spinner { get; } = new();

        public Control Drawing { get; }

        // The drawing is internal to the package.
        public double Turn => TurnOf(Drawing);

        private static double TurnOf(Control drawing) => (double)drawing.GetValue(AvaloniaPropertyRegistry.Instance.FindRegistered(drawing, "Turn")!)!;

        public Task Run(int frames) => Frames(frames);

        public static async Task Frames(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                // The animations follow the real clock, and the dispatcher has to run between two of their frames.
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        public Task<bool> Moves() => Moves(Drawing);

        public static async Task<bool> Moves(Control drawing)
        {
            var turns = new HashSet<double>();
            for (var i = 0; i < 10; i++)
            {
                turns.Add(TurnOf(drawing));
                await Frames(1);
            }
            return turns.Count > 1;
        }

        public async Task<WriteableBitmap> NextFrame()
        {
            await Run(1);
            return Window.CaptureRenderedFrame()!;
        }

        /// <summary>The colour at a point of the 24px grid.</summary>
        public Color At(WriteableBitmap frame, Point point) => Pixel(frame, Drawing.TranslatePoint(point * (Drawing.Bounds.Width / 24), Window)!.Value);

        public void Dispose() => Window.Close();
    }
}
