using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using static PlainBytes.Ui.Tests.TestUi;

namespace PlainBytes.Ui.Tests;

public class FieldTests
{
    public static TheoryData<string> Variants => ["Light", "Dark"];

    [AvaloniaFact]
    public void The_label_names_the_control_and_the_hint_is_its_help_text()
    {
        var input = new TextBox();
        WithWindow(Field("_Run name", input, Hint("Optional.")), window =>
        {
            Assert.Equal("Run name", Peer(input).GetName());
            Assert.Equal("Optional.", Peer(input).GetHelpText());
            window.KeyPressQwerty(PhysicalKey.R, RawInputModifiers.Alt);
            Assert.True(input.IsFocused);
        });
    }

    [AvaloniaFact]
    public void A_click_on_the_label_focuses_the_control()
    {
        var input = new TextBox();
        var field = Field("Run name", input);
        WithWindow(field, window =>
        {
            var at = field.Children[0].TranslatePoint(new Point(4, 4), window)!.Value;
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Assert.True(input.IsFocused);
        });
    }

    [AvaloniaFact]
    public void The_control_is_found_beside_a_button()
    {
        var input = new TextBox();
        var browse = new Button { Content = "Browse" };
        DockPanel.SetDock(browse, Dock.Right);
        WithWindow(Field("Folder", new DockPanel { Children = { browse, input } }), _ =>
        {
            Assert.Equal("Folder", Peer(input).GetName());
            Assert.Equal("Browse", Peer(browse).GetName());
        });
    }

    [AvaloniaFact]
    public void A_control_that_is_added_or_replaced_later_is_connected()
    {
        var (first, second) = (new TextBox(), new TextBox());
        var field = Field("Run name", first);
        WithWindow(field, _ =>
        {
            field.Children[1] = second;
            Assert.Equal("Run name", Peer(second).GetName());
            Assert.Same(second, ((Label)field.Children[0]).Target);
        });
    }

    [AvaloniaFact]
    public void What_the_app_sets_itself_wins()
    {
        var other = new TextBox();
        var input = new TextBox();
        AutomationProperties.SetName(input, "Own name");
        AutomationProperties.SetHelpText(input, "Own help");
        var field = Field("Run name", input, Hint("Optional."));
        ((Label)field.Children[0]).Target = other;
        WithWindow(new StackPanel { Children = { field, other } }, _ =>
        {
            Assert.Equal("Own name", Peer(input).GetName());
            Assert.Equal("Own help", Peer(input).GetHelpText());
            Assert.Same(other, ((Label)field.Children[0]).Target);
        });
    }

    [AvaloniaFact]
    public void Without_the_class_nothing_is_connected()
    {
        var input = new TextBox();
        var field = Field("Run name", input);
        field.Classes.Clear();
        WithWindow(field, _ =>
        {
            Assert.Null(((Label)field.Children[0]).Target);
            field.Classes.Add("field");
            Assert.Same(input, ((Label)field.Children[0]).Target);
        });
    }

    [AvaloniaFact]
    public void A_control_that_arrives_later_is_connected()
    {
        var input = new TextBox();
        var made = new TextBox();
        var grid = new Grid();
        var content = new ContentControl { ContentTemplate = new FuncDataTemplate<string>((_, _) => made) };
        var fields = new[] { Field("Run name", grid, Hint("Optional.")), Field("Run name", content, Hint("Optional.")) };
        WithWindow(new StackPanel { Children = { fields[0], fields[1] } }, window =>
        {
            grid.Children.Add(input);
            content.Content = "shop";
            window.CaptureRenderedFrame()?.Dispose();
            foreach (var (field, control) in new[] { (fields[0], input), (fields[1], made) })
            {
                Assert.Same(control, ((Label)field.Children[0]).Target);
                Assert.Equal(("Run name", "Optional."), (Peer(control).GetName(), Peer(control).GetHelpText()));
                DataValidationErrors.SetError(control, new DataValidationException("Too long"));
                Assert.Contains(":error", field.Classes);
            }
        });
    }

    [AvaloniaFact]
    public void A_control_that_leaves_loses_what_the_field_gave_it_and_gets_the_new_fields()
    {
        var (input, next) = (new TextBox(), new TextBox());
        var first = Field("Run name", new Grid { Children = { input } }, new TextBlock { Classes = { "error" }, Text = "Too long" });
        var second = Field("Branch", Hint("Optional."));
        WithWindow(new StackPanel { Children = { first, second } }, _ =>
        {
            Assert.Contains(":error", input.Classes);
            ((Grid)first.Children[1]).Children.Remove(input);
            Expect(first, null);
            Assert.DoesNotContain(":error", input.Classes);
            Assert.True(string.IsNullOrEmpty(Peer(input).GetName()));
            Assert.True(string.IsNullOrEmpty(Peer(input).GetHelpText()));

            second.Children.Add(input);
            Expect(second, input);
            Assert.Equal(("Branch", "Optional."), (Peer(input).GetName(), Peer(input).GetHelpText()));

            first.Children.Add(next);
            Expect(first, next);
            second.Classes.Clear();
            Expect(second, null);
            Assert.True(string.IsNullOrEmpty(Peer(input).GetName()));
        });

        static void Expect(StackPanel field, Control? target) => Assert.Same(target, field.Children.OfType<Label>().Single().Target);
    }

    [AvaloniaFact]
    public void A_label_that_leaves_lets_go_of_the_control()
    {
        var input = new TextBox();
        var field = Field("Run name", input);
        var label = (Label)field.Children[0];
        WithWindow(field, _ =>
        {
            field.Children.Remove(label);
            Assert.Null(label.Target);
            Assert.Null(AutomationProperties.GetLabeledBy(input));
            field.Children.Insert(0, new Label { Content = "Branch" });
            Assert.Equal("Branch", Peer(input).GetName());
        });
    }

    [AvaloniaFact]
    public void What_the_app_set_stays_when_a_control_leaves()
    {
        var input = new TextBox();
        var own = new Label { Content = "Own name" };
        AutomationProperties.SetLabeledBy(input, own);
        AutomationProperties.SetHelpText(input, "Own help");
        DataValidationErrors.SetError(input, new DataValidationException("Too long"));
        var field = Field("Run name", input, Hint("Optional."));
        ((Label)field.Children[0]).Target = input;
        WithWindow(field, _ =>
        {
            field.Children.Remove(input);
            Assert.Same(input, ((Label)field.Children[0]).Target);
            Assert.Same(own, AutomationProperties.GetLabeledBy(input));
            Assert.Equal("Own help", AutomationProperties.GetHelpText(input));
            Assert.Contains(":error", input.Classes);
        });
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void An_error_from_validation_shows_below_the_control_and_clears_again(string variant)
    {
        var model = new Model { Name = "shop" };
        var (input, hint) = (new TextBox(), Hint("Optional."));
        Bind(input, TextBox.TextProperty, nameof(Model.Name));
        var field = Field("Name", input, hint);
        field.DataContext = model;
        WithWindow(field, window =>
        {
            Assert.Empty(Errors(input));
            var height = field.Bounds.Height;
            foreach (var _ in new[] { 1, 2 })
            {
                input.Text = "";
                window.UpdateLayout();
                var message = Assert.Single(Errors(input));
                Assert.Equal("Give it a name", message.Text);
                Assert.Equal(Resource<Color>("SignalFail", variant), ColourOf(message.Foreground));
                Assert.Equal(Resource<double>("TypeAppCaptionSize"), message.FontSize);
                Assert.Equal(Resource<FontWeight>("TypeAppLabelWeight"), message.FontWeight);
                Assert.Equal(Resource<double>("Space1"), Top(message, window) - Top(Box(input), window) - Box(input).Bounds.Height);
                Assert.Equal(Resource<Color>("SignalFail", variant), ColourOf(Box(input).BorderBrush));
                Assert.False(hint.IsVisible);
                Assert.Equal("Give it a name", Peer(input).GetHelpText());

                input.Text = "shop";
                window.UpdateLayout();
                Assert.Empty(Errors(input));
                Assert.Equal(Resource<Color>("LineStrong", variant), ColourOf(Box(input).BorderBrush));
                Assert.True(hint.IsVisible);
                Assert.Equal("Optional.", Peer(input).GetHelpText());
                Assert.Equal(height, field.Bounds.Height);
            }
        }, variant);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void An_error_text_in_the_field_marks_the_control_and_clears_again(string variant)
    {
        var model = new Model();
        var (input, hint) = (new TextBox(), Hint("Optional."));
        var error = new TextBlock { Classes = { "error" } };
        Bind(error, TextBlock.TextProperty, nameof(Model.Problem));
        var field = Field("Name", input, hint, error);
        field.DataContext = model;
        WithWindow(field, window =>
        {
            var height = field.Bounds.Height;
            Assert.False(error.IsVisible);
            foreach (var none in new[] { null, "" })
            {
                model.Problem = "Too long";
                window.UpdateLayout();
                Assert.Equal((true, false), (error.IsVisible, hint.IsVisible));
                Assert.Equal(Resource<Color>("SignalFail", variant), ColourOf(error.Foreground));
                Assert.Equal(Resource<Color>("SignalFail", variant), ColourOf(Box(input).BorderBrush));
                Assert.Equal("Too long", Peer(input).GetHelpText());
                Assert.Equal(height, field.Bounds.Height);

                model.Problem = none;
                window.UpdateLayout();
                Assert.Equal((false, true), (error.IsVisible, hint.IsVisible));
                Assert.Equal(Resource<Color>("LineStrong", variant), ColourOf(Box(input).BorderBrush));
                Assert.Equal("Optional.", Peer(input).GetHelpText());
            }
        }, variant);
    }

    [AvaloniaFact]
    public void One_kind_of_error_stays_when_the_other_clears()
    {
        var model = new Model { Name = "shop", Problem = "Too long" };
        var input = new TextBox();
        Bind(input, TextBox.TextProperty, nameof(Model.Name));
        var error = new TextBlock { Classes = { "error" } };
        Bind(error, TextBlock.TextProperty, nameof(Model.Problem));
        var field = Field("Name", input, error);
        field.DataContext = model;
        WithWindow(field, _ =>
        {
            input.Text = "";
            input.Text = "shop";
            Assert.Contains(":error", input.Classes);
            input.Text = "";
            model.Problem = null;
            Assert.Contains(":error", input.Classes);
            Assert.Equal("Give it a name", Peer(input).GetHelpText());
        });
    }

    [AvaloniaFact]
    public void An_exception_shows_its_message_without_its_type()
    {
        var input = new TextBox();
        DataValidationErrors.SetError(input, new FormatException("Use digits only"));
        // Also without a field around it.
        WithWindow(input, _ => Assert.Equal("Use digits only", Assert.Single(Errors(input)).Text));
        var other = new TextBox();
        DataValidationErrors.SetError(other, new FormatException("Use digits only"));
        WithWindow(Field("Port", other), _ => Assert.Equal("Use digits only", Peer(other).GetHelpText()));
    }

    [AvaloniaFact]
    public void An_error_text_made_of_inlines_shows()
    {
        var error = new TextBlock { Classes = { "error" }, Inlines = [new Avalonia.Controls.Documents.Run("Too long")] };
        var input = new TextBox();
        WithWindow(Field("Name", input, error), _ =>
        {
            Assert.True(error.IsVisible);
            Assert.Equal("Too long", Peer(input).GetHelpText());
        });
    }

    [AvaloniaTheory]
    [InlineData("hint", "InkMuted", "TypeAppCaption", "TypeAppCaptionWeight")]
    [InlineData("error", "SignalFail", "TypeAppCaption", "TypeAppLabelWeight")]
    [InlineData("mono", null, "TypeAppMono", "TypeAppMonoWeight")]
    public void The_text_classes_work_outside_a_field(string name, string? colour, string type, string weight)
    {
        var text = new TextBlock { Text = "shop", Classes = { name } };
        WithWindow(text, _ =>
        {
            if (colour is not null) Assert.Equal(Resource<Color>(colour), ColourOf(text.Foreground));
            Assert.Equal(Resource<double>($"{type}Size"), text.FontSize);
            Assert.Equal(Resource<FontFamily>($"{type}Family"), text.FontFamily);
            Assert.Equal(Resource<FontWeight>(weight), text.FontWeight);
        });
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void A_text_input_uses_the_tokens_in_every_state(string variant)
    {
        var input = new TextBox { Text = "shop" };
        WithWindow(input, window =>
        {
            Assert.Equal(Resource<double>("ControlM"), input.Bounds.Height);
            Expect("Surface", "LineStrong", "Ink");
            window.MouseMove(input.TranslatePoint(new Point(20, 10), window)!.Value);
            Expect("Surface", "InkMuted", "Ink");
            input.Focus();
            Expect("Surface", "Indigo", "Ink");
            window.MouseMove(default);
            input.IsEnabled = false;
            Expect("SurfaceSunken", "Line", "InkMuted");
        }, variant);

        void Expect(string fill, string edge, string text)
        {
            Assert.Equal(Resource<Color>(fill, variant), ColourOf(Box(input).Background));
            Assert.Equal(Resource<Color>(edge, variant), ColourOf(Box(input).BorderBrush));
            Assert.Equal(Resource<Color>(text, variant), ColourOf(input.Foreground));
        }
    }

    [AvaloniaFact]
    public void Mono_uses_the_code_font()
    {
        var input = new TextBox { Text = "/home", Classes = { "mono" } };
        WithWindow(input, _ =>
        {
            Assert.Equal(Resource<FontFamily>("FontMono"), Presenter(input).FontFamily);
            Assert.Equal(Resource<double>("TypeAppMonoSize"), Presenter(input).FontSize);
            Assert.Equal(Resource<double>("ControlM"), input.Bounds.Height);
        });
    }

    [AvaloniaTheory]
    [InlineData("", "TypeAppBodyLineHeight")]
    [InlineData("mono", "TypeAppMonoLineHeight")]
    public void A_text_area_wraps_and_grows_with_its_text(string name, string lineHeight)
    {
        var input = new TextBox { AcceptsReturn = true, Width = 200, VerticalAlignment = VerticalAlignment.Top };
        if (name != "") input.Classes.Add(name);
        WithWindow(input, window =>
        {
            Assert.Equal(Resource<double>("FieldAreaHeight"), input.Bounds.Height);
            Assert.Equal(Resource<double>(lineHeight), input.LineHeight);
            input.Text = string.Join(' ', Enumerable.Repeat("token refresh", 20));
            window.UpdateLayout();
            Assert.Equal(200, input.Bounds.Width);
            var grown = input.Bounds.Height;
            Assert.True(grown > Resource<double>("FieldAreaHeight"));
            input.MaxHeight = 100;
            window.UpdateLayout();
            Assert.Equal(100, input.Bounds.Height);
            Assert.True(input.GetVisualDescendants().OfType<ScrollViewer>().Single() is { } scroller && scroller.Extent.Height > scroller.Viewport.Height);
        }, height: 600);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_placeholder_shows_until_something_is_typed(string variant)
    {
        var input = new TextBox { PlaceholderText = "Such as fix-login" };
        WithWindow(input, window =>
        {
            var placeholder = input.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Such as fix-login");
            Assert.True(placeholder.IsVisible);
            Assert.Equal(Resource<Color>("InkMuted", variant), ColourOf(placeholder.Foreground));
            input.Focus();
            window.KeyTextInput("a");
            Assert.False(placeholder.IsVisible);
        }, variant);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_caret_and_the_selected_text_are_readable(string variant)
    {
        var input = new TextBox { Text = "HHHHHHHH" };
        WithWindow(input, window =>
        {
            input.Focus();
            input.SelectAll();
            var presenter = Presenter(input);
            Assert.Equal(Resource<Color>("Ink", variant), ColourOf(presenter.CaretBrush));
            Assert.Null(presenter.SelectionForegroundBrush);
            var selection = Resource<Color>("FieldSelection", variant);
            Assert.True(Contrast(Resource<Color>("Ink", variant), selection) >= 4.5);
            var place = new Rect(presenter.TranslatePoint(default, window)!.Value, new Size(40, presenter.Bounds.Height));
            Assert.Contains(selection, Colours(window, place));
        }, variant);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Variants))]
    public void The_ring_hugs_the_edge_on_any_focus(string variant)
    {
        foreach (var way in new[] { NavigationMethod.Tab, NavigationMethod.Pointer })
        {
            var input = new TextBox { Text = "shop", Width = 100, HorizontalAlignment = HorizontalAlignment.Center };
            DataValidationErrors.SetError(input, new DataValidationException("Too short"));
            WithWindow(input, window =>
            {
                var (surface, indigo) = (Resource<Color>("Surface", variant), Resource<Color>("Indigo", variant));
                window.Background = new SolidColorBrush(surface);
                var box = new Rect(Box(input).TranslatePoint(default, window)!.Value, Box(input).Bounds.Size);
                Point[] outside = [new(box.Center.X, box.Top - 1), new(box.Center.X, box.Top - 2), new(box.Center.X, box.Bottom + 1), new(box.Left - 1, box.Center.Y), new(box.Right + 1, box.Center.Y)];
                using (var before = Frame(window)) Assert.All(outside, at => Assert.Equal(surface, Pixel(before, at)));
                input.Focus(way);
                using var after = Frame(window);
                Assert.All(outside, at => Assert.Equal(indigo, Pixel(after, at)));
                Assert.Equal(surface, Pixel(after, new Point(box.Center.X, box.Top - 3)));
                // The ring's outer corner is round, and the error below stays outside it.
                Assert.NotEqual(indigo, Pixel(after, new Point(box.Left - 2, box.Top - 2)));
                Assert.Equal(surface, Pixel(after, new Point(box.Right - 1, box.Bottom + 3)));
            }, variant);
        }
    }

    [AvaloniaFact]
    public void The_clear_button_shows_while_typing_and_empties_the_input()
    {
        var input = new TextBox { Text = "shop", Classes = { "clearButton" } };
        WithWindow(input, window =>
        {
            Assert.Empty(Buttons(input));
            input.Focus();
            window.UpdateLayout();
            var button = Assert.Single(Buttons(input));
            AssertSmallIconButton(button, "Clear");
            Click(button, window);
            Assert.True(string.IsNullOrEmpty(input.Text));
            Assert.True(input.IsFocused);
            window.UpdateLayout();
            Assert.Empty(Buttons(input));
            input.Text = "shop";
            input.IsReadOnly = true;
            window.UpdateLayout();
            Assert.Empty(Buttons(input));
        });
    }

    [AvaloniaFact]
    public void The_reveal_button_shows_and_hides_the_password()
    {
        var input = new TextBox { Text = "secret", PasswordChar = '*', Classes = { "revealPasswordButton" } };
        WithWindow(input, window =>
        {
            var button = Assert.Single(Buttons(input));
            AssertSmallIconButton(button, "Show password");
            foreach (var shown in new[] { true, false })
            {
                Click(button, window);
                Assert.Equal(shown, input.RevealPassword);
                Assert.Equal(shown, ((ToggleButton)button).IsChecked);
            }
        });
    }

    [AvaloniaFact]
    public void An_app_can_translate_the_buttons()
    {
        var input = new TextBox { Text = "secret", PasswordChar = '*', Classes = { "revealPasswordButton" } };
        var panel = new StackPanel { Resources = { ["FieldShowPasswordText"] = "Passwort anzeigen" }, Children = { input } };
        WithWindow(panel, _ => Assert.Equal("Passwort anzeigen", Peer(Assert.Single(Buttons(input))).GetName()));
    }

    [AvaloniaFact]
    public void Content_fits_inside_the_input()
    {
        var (left, right) = (new TextBlock { Text = "$" }, new TextBlock { Text = "USD" });
        var input = new TextBox { Text = "40", InnerLeftContent = left, InnerRightContent = right };
        WithWindow(input, window =>
        {
            var edge = input.TranslatePoint(default, window)!.Value.X;
            double X(Visual part) => part.TranslatePoint(default, window)!.Value.X - edge;
            Assert.True(X(left) < X(Presenter(input)) && X(Presenter(input)) < X(right) && X(right) + right.Bounds.Width < input.Bounds.Width);
            Assert.Equal(Resource<double>("ControlM"), input.Bounds.Height);
        });
    }

    [AvaloniaFact]
    public void The_context_menu_opens_and_copies()
    {
        var input = new TextBox { Text = "shop" };
        WithWindow(input, window =>
        {
            input.Focus();
            input.SelectAll();
            var menu = Assert.IsType<MenuFlyout>(input.ContextFlyout);
            menu.ShowAt(input);
            Assert.True(menu.IsOpen);
            Assert.Equal(3, menu.Items.Count);
            Assert.All(menu.Items.OfType<MenuItem>(), item => Assert.False(string.IsNullOrEmpty(item.Header as string)));
            menu.Hide();
        });
    }

    public static TheoryData<string, string> Others()
    {
        var data = new TheoryData<string, string>();
        foreach (var variant in new[] { "Light", "Dark" })
        foreach (var name in new[] { nameof(AutoCompleteBox), nameof(CalendarDatePicker), nameof(DatePicker), nameof(TimePicker) })
            data.Add(name, variant);
        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Others))]
    public void Inputs_with_a_fluent_theme_have_our_fill_and_edge(string name, string variant)
    {
        TemplatedControl control = name switch
        {
            nameof(AutoCompleteBox) => new AutoCompleteBox(),
            nameof(CalendarDatePicker) => new CalendarDatePicker(),
            nameof(DatePicker) => new DatePicker(),
            _ => new TimePicker(),
        };
        WithWindow(control, window =>
        {
            window.Background = new SolidColorBrush(Resource<Color>("SurfaceSunken", variant));
            window.UpdateLayout();
            Assert.Equal(("Surface", "LineStrong"), Look());
            control.IsEnabled = false;
            Assert.Equal(("SurfaceSunken", "Line"), Look());
            control.IsEnabled = true;
            DataValidationErrors.SetError(control, new DataValidationException("Pick another"));
            Assert.Equal(("Surface", "SignalFail"), Look());
            DataValidationErrors.ClearErrors(control);

            if (control.GetVisualDescendants().OfType<TextBox>().SingleOrDefault() is not { } inner) return;
            inner.Focus();
            Assert.Equal(("Surface", "Indigo"), Look());
            // An AutoCompleteBox is drawn by the TextBox in it, and has its ring. A picker draws its own edge around it.
            Assert.Equal(name == nameof(AutoCompleteBox), Ring(inner).IsVisible);

            // Reads the pixels in the middle of the left side: the edge and, a few pixels further, the fill.
            (string Fill, string Edge) Look()
            {
                using var frame = Frame(window);
                var part = (Visual?)control.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "PART_FlyoutButton")
                           ?? control.GetVisualDescendants().OfType<Border>().First(border => border.Name is "PART_BorderElement" or "Background");
                var at = part.TranslatePoint(new Point(0, part.Bounds.Height / 2), window)!.Value;
                return (Name(Pixel(frame, at + new Point(3, 0)), "Surface", "SurfaceSunken"), Name(Pixel(frame, at), "LineStrong", "Line", "SignalFail", "Indigo"));
            }
        }, variant);

        string Name(Color colour, params string[] tokens) => tokens.FirstOrDefault(token => Resource<Color>(token, variant) == colour) ?? colour.ToString();
    }

    private static StackPanel Field(string label, params Control[] parts)
    {
        var field = new StackPanel { Classes = { "field" }, Children = { new Label { Content = label } } };
        field.Children.AddRange(parts);
        return field;
    }

    private static TextBlock Hint(string text) => new() { Text = text, Classes = { "hint" } };

#pragma warning disable IL2026
    private static void Bind(Control control, AvaloniaProperty property, string path) =>
        control.Bind(property, new ReflectionBinding(path) { Mode = control is TextBlock ? BindingMode.OneWay : BindingMode.TwoWay });
#pragma warning restore IL2026

    private static void WithWindow(Control content, Action<Window> check, string variant = "Light", double height = 200)
    {
        var window = Show(new Border { Padding = new Thickness(24), Child = content }, variant, 360, height);
        try
        {
            check(window);
        }
        finally
        {
            window.Close();
        }
    }

    private static AutomationPeer Peer(Control control) => ControlAutomationPeer.CreatePeerForElement(control);

    private static double Top(Visual part, Window window) => part.TranslatePoint(default, window)!.Value.Y;

    private static Border Box(TextBox input) => input.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_BorderElement");

    private static Border Ring(TextBox input) => input.GetVisualDescendants().OfType<Border>().First(border => border.Name == "Ring");

    private static TextPresenter Presenter(TextBox input) => input.GetVisualDescendants().OfType<TextPresenter>().Single();

    private static List<TextBlock> Errors(Control input) =>
        [.. input.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Classes.Contains("error") && text.IsEffectivelyVisible)];

    private static List<Button> Buttons(TextBox input) => [.. input.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("icon"))];

    private static void AssertSmallIconButton(Button button, string name)
    {
        Assert.Equal(new Size(Resource<double>("ControlS"), Resource<double>("ControlS")), button.Bounds.Size);
        Assert.Equal(name, Peer(button).GetName());
        Assert.Equal(name, ToolTip.GetTip(button));
    }

    [AvaloniaFact]
    public void A_field_in_the_template_of_an_apps_own_control_follows_its_error()
    {
        var input = new TextBox();
        var hint = Hint("Optional.");
        var error = new TextBlock { Classes = { "error" } };
        var field = Field("Run name", input, hint, error);
        var host = new ContentControl { Template = new FuncControlTemplate((_, _) => field) };
        WithWindow(host, _ =>
        {
            Assert.Same(host, input.TemplatedParent);
            Assert.Equal("Run name", Peer(input).GetName());
            Assert.Equal("Optional.", Peer(input).GetHelpText());

            error.Text = "Taken";
            Assert.Contains(":error", input.Classes);
            Assert.Equal("Taken", Peer(input).GetHelpText());

            error.Text = null;
            Assert.DoesNotContain(":error", input.Classes);
            Assert.Equal("Optional.", Peer(input).GetHelpText());
        });
    }

    [AvaloniaFact]
    public void A_field_leaves_the_controls_of_a_field_inside_it_alone()
    {
        var (outer, inner) = (new TextBox(), new TextBox());
        var innerField = Field("Branch", inner, Hint("Optional."));
        var field = Field("Run name", innerField, outer);
        WithWindow(field, _ =>
        {
            Assert.Equal("Branch", Peer(inner).GetName());
            Assert.Equal("Optional.", Peer(inner).GetHelpText());
            Assert.Equal("Run name", Peer(outer).GetName());

            field.Children.Add(new TextBlock { Classes = { "error" }, Text = "Taken" });
            Assert.Contains(":error", outer.Classes);
            Assert.DoesNotContain(":error", inner.Classes);
        });
    }

    private static void Click(Control control, Window window)
    {
        var at = control.TranslatePoint(new Rect(control.Bounds.Size).Center, window)!.Value;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }

    /// <summary>The second frame, because a change of focus joins the scene one frame later.</summary>
    private static Avalonia.Media.Imaging.WriteableBitmap Frame(Window window)
    {
        window.CaptureRenderedFrame()?.Dispose();
        return window.CaptureRenderedFrame()!;
    }

    private static HashSet<Color> Colours(Window window, Rect area)
    {
        using var frame = Frame(window);
        return
        [
            .. from y in Enumerable.Range((int)area.Y, (int)area.Height)
               from x in Enumerable.Range((int)area.X, (int)area.Width)
               select Pixel(frame, x, y),
        ];
    }

    private sealed class Model : INotifyDataErrorInfo, INotifyPropertyChanged
    {
        private string _name = "";
        private string? _problem;

        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Name)));
            }
        }

        public string? Problem
        {
            get => _problem;
            set
            {
                _problem = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Problem)));
            }
        }

        public bool HasErrors => Name == "";

        public IEnumerable GetErrors(string? property) => property == nameof(Name) && Name == "" ? new[] { "Give it a name" } : Array.Empty<string>();
    }
}
