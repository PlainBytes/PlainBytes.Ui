using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class PaneHeaderTests
{
    [AvaloniaFact]
    public void The_facts_are_cut_first_and_then_the_folder()
    {
        var header = new FileHeader();
        InWindow(header.Control, 900, window =>
        {
            Assert.False(IsCut(header.Facts) || IsCut(header.Folder) || IsCut(header.Name));
            var (action, name) = (header.Action.Bounds.Width, header.Name.Bounds.Width);
            var (factsCut, folderCut) = (0d, 0d);
            for (var width = 900; width >= 260; width -= 10)
            {
                header.Control.Width = width;
                window.UpdateLayout();
                if (factsCut == 0 && IsCut(header.Facts)) factsCut = width;
                if (folderCut == 0 && IsCut(header.Folder)) folderCut = width;
                Assert.False(IsCut(header.Name));
                Assert.Equal(name, header.Name.Bounds.Width);
                Assert.Equal(action, header.Action.Bounds.Width);
                // The actions stay at the right edge, with nothing under them.
                Assert.Equal(Right(header.Control, window) - 8, Right(header.Action, window));
                Assert.True(Right(header.Name, window) <= header.Action.TranslatePoint(default, window)!.Value.X);
            }
            Assert.True(factsCut > folderCut && folderCut > 0, $"The facts are cut at {factsCut} and the folder at {folderCut}");
            // From the left, so its end is what stays.
            Assert.StartsWith("…", Shown(header.Folder), StringComparison.Ordinal);
            Assert.EndsWith("path/", Shown(header.Folder), StringComparison.Ordinal);
        });
    }

    [AvaloniaFact]
    public void The_name_follows_the_folder_when_there_is_room()
    {
        // Also without facts, when the path is all there is.
        var header = new FileHeader { HasFacts = false };
        InWindow(header.Control, 900, window =>
            Assert.Equal(Resource<double>("PaneHeaderFileGap"), header.Name.TranslatePoint(default, window)!.Value.X - Right(header.Folder, window), 1d));
    }

    [AvaloniaFact]
    public void A_title_alone_is_cut_at_the_actions()
    {
        var control = new HeaderedContentControl { Classes = { "pane-header" }, VerticalAlignment = VerticalAlignment.Top, Header = "Files that were changed in this run", Content = new StackPanel { Children = { new Button { Content = "Filter" } } } };
        InWindow(control, 200, _ =>
        {
            var title = control.GetVisualDescendants().OfType<TextBlock>().First();
            Assert.True(IsCut(title));
            Assert.Equal(Resource<double>("TypeAppLabelSize"), title.FontSize);
            Assert.Equal(40, control.Bounds.Height);
        });
    }

    [AvaloniaFact]
    public void Tab_goes_through_the_header_before_the_actions()
    {
        var (back, edit) = (new Button { Content = "Files" }, new Button { Content = "Edit" });
        var views = Switch();
        var control = new HeaderedContentControl { Classes = { "pane-header" }, Header = new DockPanel { Children = { back } }, Content = new StackPanel { Children = { views, edit } } };
        InWindow(control, 400, window =>
        {
            views.SelectedIndex = 1;
            foreach (var expected in new[] { back, views.ContainerFromIndex(1)!, edit, back })
            {
                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                Assert.Same(expected, window.FocusManager!.GetFocusedElement());
            }
        });
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_arrow_keys_change_the_view(string variant)
    {
        var views = Switch();
        InWindow(views, 400, window =>
        {
            AssertSelected(0);
            views.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            AssertSelected(1);
            Assert.True(views.ContainerFromIndex(1)!.IsFocused);
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
            AssertSelected(0);
        }, variant);

        void AssertSelected(int index)
        {
            Assert.Equal(index, views.SelectedIndex);
            for (var i = 0; i < 2; i++)
            {
                var option = (TemplatedControl)views.ContainerFromIndex(i)!;
                Assert.Equal(Resource<Avalonia.Media.Color>(i == index ? "Ink" : "InkMuted", variant), ColourOf(option.Foreground));
                Assert.Equal(i == index ? Resource<Avalonia.Media.Color>("SurfaceRaised", variant) : Avalonia.Media.Colors.Transparent, ColourOf(option.Background));
            }
        }
    }

    private static TabStrip Switch() => new() { Classes = { "segmented" }, ItemsSource = new[] { "Rendered", "Source" } };

    private static double Right(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;

    private static bool IsCut(TextBlock text) => text.TextLayout.TextLines[0].HasCollapsed;

    private static string Shown(TextBlock text) => string.Concat(text.TextLayout.TextLines[0].TextRuns.OfType<ShapedTextRun>().Select(run => run.Text.ToString()));

    private static void InWindow(Control content, double width, Action<Window> check, string variant = "Light")
    {
        var window = Show(content, variant, width);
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

    private sealed class FileHeader
    {
        public FileHeader()
        {
            DockPanel.SetDock(Name, Dock.Right);
            Control = new HeaderedContentControl
            {
                Classes = { "pane-header" },
                Header = new DockPanel { Children = { new DockPanel { Classes = { "path" }, Children = { new PathIcon(), Name, Folder } }, Facts } },
                Content = new StackPanel { Children = { Action } },
            };
        }

        public HeaderedContentControl Control { get; }
        public TextBlock Name { get; } = new() { Classes = { "name" }, Text = "plan.md" };
        public TextBlock Folder { get; } = new() { Text = ".whiphand/runs/20260312-130000-ff85/with/a/long/path/" };
        public TextBlock Facts { get; } = new() { Classes = { "facts" }, Text = "2.1 KB, 14 lines" };
        public Button Action { get; } = new() { Content = "Edit" };
        public bool HasFacts { init { if (!value) ((DockPanel)Control.Header!).Children.Remove(Facts); } }
    }
}
