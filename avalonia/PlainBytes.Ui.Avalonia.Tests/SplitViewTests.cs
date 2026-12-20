using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public partial class SplitViewTests
{
    private const double Start = 280, Least = 180, LeastRest = 280, Whole = 801;

    public static TheoryData<bool> Directions => [false, true];

    [AvaloniaTheory]
    [MemberData(nameof(Directions))]
    public void The_grab_area_is_9px_on_1px_of_layout(bool stacked)
    {
        using var split = new Split(stacked);
        Assert.Equal(1, split.Along(split.Second.Bounds.Position) - Start);
        Assert.Equal(9, split.Along(split.Divider.Bounds.BottomRight) - split.Along(split.Divider.Bounds.TopLeft));
        foreach (var (offset, isDivider) in new[] { (-5, false), (-4, true), (0, true), (4, true), (5, false) })
        {
            split.Window.MouseMove(split.At(Start + offset + 0.5));
            Assert.Equal(isDivider, split.Divider.IsPointerOver);
        }
    }

    [AvaloniaTheory]
    [InlineData(false, "Light")]
    [InlineData(false, "Dark")]
    [InlineData(true, "Light")]
    [InlineData(true, "Dark")]
    public void The_line_turns_indigo_at_hover_drag_and_focus(bool stacked, string variant)
    {
        using var split = new Split(stacked, variant);
        AssertLine(1, "Line");
        split.Window.MouseMove(split.At(Start));
        AssertLine(2, "Indigo");
        split.Window.MouseDown(split.At(Start), MouseButton.Left);
        split.Window.MouseMove(split.At(Start + 40));
        AssertLine(2, "Indigo");
        split.Window.MouseUp(split.At(Start + 40), MouseButton.Left);
        split.Window.MouseMove(split.At(20));
        split.Window.FocusManager!.Focus(null);
        AssertLine(1, "Line");
        split.Divider.Focus(NavigationMethod.Tab);
        AssertLine(2, "Indigo");

        void AssertLine(double thickness, string colour)
        {
            split.Window.UpdateLayout();
            var line = split.Divider.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Line");
            Assert.Equal(stacked ? new Size(100, thickness) : new Size(thickness, 100), line.Bounds.Size);
            Assert.Equal(Resource<Color>(colour, variant), ColourOf(line.Background));
        }
    }

    [AvaloniaFact]
    public void The_focus_ring_is_round_the_grip_only()
    {
        using var split = new Split(stacked: false);
        split.Divider.Focus(NavigationMethod.Tab);
        split.Window.UpdateLayout();
        Assert.Empty(AdornerLayer.GetAdornerLayer(split.Divider)!.Children);
        var ring = split.Divider.GetVisualDescendants().OfType<Panel>().Single(panel => panel.Name == "Ring");
        Assert.True(ring.IsEffectivelyVisible);
        Assert.Equal(new Size(5 + 2 * 4, 24 + 2 * 4), ring.Children[0].Bounds.Size);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Directions))]
    public void A_drag_moves_the_divider_to_its_limits(bool stacked)
    {
        using var split = new Split(stacked);
        Assert.Equal(Start + 50, Drag(Start, Start + 50));
        Assert.Equal(Least, Drag(Start + 50, 10));
        Assert.Equal(Whole - 1 - LeastRest, Drag(Least, Whole - 10));

        double Drag(double from, double to)
        {
            split.Window.MouseDown(split.At(from), MouseButton.Left);
            split.Window.MouseMove(split.At(to));
            split.Window.MouseUp(split.At(to), MouseButton.Left);
            return split.Size;
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Directions))]
    public void Every_key_moves_the_divider(bool stacked)
    {
        using var split = new Split(stacked);
        var (less, more) = stacked ? (PhysicalKey.ArrowUp, PhysicalKey.ArrowDown) : (PhysicalKey.ArrowLeft, PhysicalKey.ArrowRight);
        split.Divider.Focus(NavigationMethod.Tab);

        Assert.Equal(Start + 16, split.Press(more));
        Assert.Equal(Start, split.Press(less));
        Assert.Equal(Start + 64, split.Press(more, RawInputModifiers.Shift));
        Assert.Equal(Start, split.Press(less, RawInputModifiers.Shift));
        Assert.Equal(Least, split.Press(PhysicalKey.Home));
        Assert.Equal(Least, split.Press(less));
        Assert.Equal(Least, split.Press(less, RawInputModifiers.Shift));
        Assert.Equal(Whole - 1 - LeastRest, split.Press(PhysicalKey.End));
        Assert.Equal(Whole - 1 - LeastRest, split.Press(more, RawInputModifiers.Shift));
        Assert.Equal(Start, split.Press(PhysicalKey.Enter));
        // Keys across the divider do nothing, and it keeps the focus.
        var (across, back) = stacked ? (PhysicalKey.ArrowLeft, PhysicalKey.ArrowRight) : (PhysicalKey.ArrowUp, PhysicalKey.ArrowDown);
        Assert.Equal(Start, split.Press(across, RawInputModifiers.Shift));
        Assert.Equal(Start, split.Press(back));
        Assert.True(split.Divider.IsFocused);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Directions))]
    public void A_double_click_puts_the_divider_back(bool stacked)
    {
        using var split = new Split(stacked);
        split.Divider.Focus(NavigationMethod.Tab);
        split.Press(PhysicalKey.Home);
        for (var i = 0; i < 2; i++)
        {
            split.Window.MouseDown(split.At(Least), MouseButton.Left);
            split.Window.MouseUp(split.At(Least), MouseButton.Left);
        }
        Assert.Equal(Start, split.Size);
    }

    [AvaloniaFact]
    public void A_size_set_later_is_not_where_enter_goes()
    {
        using var split = new Split(stacked: false);
        split.Grid.ColumnDefinitions[0].Width = new GridLength(400);
        split.Divider.Focus(NavigationMethod.Tab);
        Assert.Equal(416, split.Press(PhysicalKey.ArrowRight));
        Assert.Equal(Start, split.Press(PhysicalKey.Enter));
    }

    [AvaloniaFact]
    public void Enter_resets_only_what_its_own_divider_moves()
    {
        var (first, second) = (new GridSplitter(), new GridSplitter());
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("200,1,*,1,200"), Children = { first, second } };
        Grid.SetColumn(first, 1);
        Grid.SetColumn(second, 3);
        InWindow(grid, window =>
        {
            first.Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            second.Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Shift);
            window.UpdateLayout();
            Assert.Equal([216, 1, 319, 1, 264], grid.ColumnDefinitions.Select(column => column.ActualWidth));
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.UpdateLayout();
            Assert.Equal([216, 1, 383, 1, 200], grid.ColumnDefinitions.Select(column => column.ActualWidth));
        });
    }

    [AvaloniaFact]
    public void Enter_puts_shares_of_the_space_back_as_shares()
    {
        var divider = new GridSplitter();
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,3*"), Children = { divider } };
        Grid.SetColumn(divider, 1);
        InWindow(grid, window =>
        {
            divider.Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.Shift);
            window.UpdateLayout();
            Assert.Equal(264, grid.ColumnDefinitions[0].ActualWidth);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.Equal([new GridLength(1, GridUnitType.Star), GridLength.Auto, new GridLength(3, GridUnitType.Star)], grid.ColumnDefinitions.Select(column => column.Width));
        });
    }

    [AvaloniaFact]
    public void The_panes_are_cut_along_the_inside_of_the_frame()
    {
        var grid = new Grid();
        var frame = new Border { Classes = { "split" }, Child = grid };
        InWindow(frame, window =>
        {
            AssertCut();
            frame.Width = 300;
            window.UpdateLayout();
            AssertCut();
        });

        void AssertCut()
        {
            var clip = Assert.IsType<RectangleGeometry>(grid.Clip);
            Assert.Equal(new Rect(frame.Bounds.Size).Deflate(1).Size, clip.Rect.Size);
            Assert.Equal((7, 7), (clip.RadiusX, clip.RadiusY));
        }
    }

    [AvaloniaFact]
    public void Content_taken_out_of_the_frame_is_whole_again()
    {
        var grid = new Grid();
        var (frame, plain) = (new Border { Classes = { "split" }, Width = 200, Child = grid }, new Border { Width = 600 });
        InWindow(new StackPanel { Children = { frame, plain } }, window =>
        {
            Assert.NotNull(grid.Clip);
            frame.Child = null;
            plain.Child = grid;
            window.UpdateLayout();
            Assert.Null(grid.Clip);

            plain.Child = null;
            frame.Child = grid;
            window.UpdateLayout();
            Assert.NotNull(grid.Clip);
            frame.Classes.Remove("split");
            window.UpdateLayout();
            Assert.Null(grid.Clip);
        });
    }

    [AvaloniaFact]
    public void A_clip_that_the_app_set_is_left_alone()
    {
        var clips = new[] { new RectangleGeometry(new Rect(0, 0, 10, 10)), new RectangleGeometry(new Rect(0, 0, 20, 20)) };
        var grid = new Grid { Clip = clips[0] };
        var frame = new Border { Classes = { "split" }, Child = grid };
        InWindow(frame, window =>
        {
            Assert.Same(clips[0], grid.Clip);
            grid.Clip = null;
            frame.Width = 300;
            window.UpdateLayout();
            Assert.NotNull(grid.Clip);
            grid.Clip = clips[1];
            frame.Width = 400;
            window.UpdateLayout();
            Assert.Same(clips[1], grid.Clip);
            frame.Child = null;
            Assert.Same(clips[1], grid.Clip);
        });
    }

    /// <summary>Builds the two snippets of the README as they are, as the view of an app.</summary>
    [Fact]
    public async Task The_snippets_of_the_readme_compile()
    {
        var readme = await File.ReadAllTextAsync(Path.Combine(HardCodedValuesTests.AvaloniaFolder(), "PlainBytes.Ui.Avalonia", "README.md"), TestContext.Current.CancellationToken);
        var section = Assert.Single(readme.Split("\n## "), part => part.StartsWith("Split views", StringComparison.Ordinal));
        string Snippet(string language) => Assert.Single(Snippets().Matches(section), match => match.Groups[1].Value == language).Groups[2].Value;
        var version = typeof(Control).Assembly.GetName().Version!.ToString(3);

        var folder = Directory.CreateTempSubdirectory("plainbytes-ui-readme-").FullName;
        try
        {
            Dictionary<string, string> files = new()
            {
                ["View.csproj"] = $"""
                    <Project Sdk="Microsoft.NET.Sdk">
                        <PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
                        <ItemGroup><PackageReference Include="Avalonia" Version="{version}" /></ItemGroup>
                    </Project>
                    """,
                ["View.axaml"] = $"""
                    <UserControl xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="App.View">
                    {Snippet("xml")}
                    </UserControl>
                    """,
                ["View.axaml.cs"] = $$"""
                    using Avalonia.Controls;
                    namespace App;
                    public record Settings(double SideWidth);
                    public partial class View : UserControl
                    {
                        public View(Settings settings)
                        {
                            InitializeComponent();
                            {{Snippet("csharp")}}
                        }
                    }
                    """,
            };
            foreach (var (name, text) in files) await File.WriteAllTextAsync(Path.Combine(folder, name), text, TestContext.Current.CancellationToken);

            var start = new ProcessStartInfo("dotnet", ["build", folder, "-nodeReuse:false"]) { RedirectStandardOutput = true };
            // What the dotnet test around this sets would point the inner one at the wrong MSBuild.
            foreach (var name in start.Environment.Keys.Where(name => name.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList()) start.Environment.Remove(name);
            using var build = Process.Start(start)!;
            var output = await build.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            await build.WaitForExitAsync(TestContext.Current.CancellationToken);
            Assert.True(build.ExitCode == 0, output);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [GeneratedRegex(@"```(\w+)\n(.*?)```", RegexOptions.Singleline)]
    private static partial Regex Snippets();

    private static void InWindow(Control content, Action<Window> check)
    {
        var window = Show(content, "Light", Whole);
        try
        {
            window.UpdateLayout();
            check(window);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Two panes, side by side or stacked, with a divider after the first.</summary>
    private sealed class Split : IDisposable
    {
        private readonly bool stacked;

        public Split(bool stacked, string variant = "Light")
        {
            this.stacked = stacked;
            Grid = new Grid();
            if (stacked)
            {
                Divider.ResizeDirection = GridResizeDirection.Rows;
                Grid.RowDefinitions = [new(Start, GridUnitType.Pixel) { MinHeight = Least }, new(GridLength.Auto), new(GridLength.Star) { MinHeight = LeastRest }];
            }
            else
            {
                Grid.ColumnDefinitions = [new(Start, GridUnitType.Pixel) { MinWidth = Least }, new(GridLength.Auto), new(GridLength.Star) { MinWidth = LeastRest }];
            }
            Grid.Children.AddRange([new DockPanel { Classes = { "pane", "side" } }, Divider, Second]);
            foreach (var (child, i) in Grid.Children.Select((child, i) => (child, i))) child.SetValue(stacked ? Grid.RowProperty : Grid.ColumnProperty, i);
            Window = Show(Grid, variant, stacked ? 100 : Whole, stacked ? Whole : 100);
            Window.UpdateLayout();
        }

        public Window Window { get; }
        public Grid Grid { get; }
        public GridSplitter Divider { get; } = new();
        public DockPanel Second { get; } = new() { Classes = { "pane" } };

        public double Size
        {
            get
            {
                Window.UpdateLayout();
                return stacked ? Grid.RowDefinitions[0].ActualHeight : Grid.ColumnDefinitions[0].ActualWidth;
            }
        }

        public double Along(Point point) => stacked ? point.Y : point.X;

        /// <summary>A point beside the grip.</summary>
        public Point At(double along) => stacked ? new Point(10, along) : new Point(along, 10);

        public double Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            return Size;
        }

        public void Dispose() => Window.Close();
    }
}
