using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.LogicalTree;

namespace PlainBytes.Ui;

/// <summary>
/// Connects the parts of a field, for the field class on a StackPanel. The label names the control and passes its
/// clicks and access key to it, and the hint or the error is its help text. An error marks the panel and the control
/// with :error. What the app sets on the control itself wins. With the radios class, the panel itself is the control:
/// the label names the group. Any change in a field works out all of this again, and what leaves it loses what it got.
/// </summary>
internal static class FieldParts
{
    public static readonly AttachedProperty<bool> IsWiredProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, bool>("IsWired", typeof(FieldParts));

    /// <summary>The nearest field. It is inherited, so it changes when a part comes or goes.</summary>
    private static readonly AttachedProperty<StackPanel?> FieldProperty =
        AvaloniaProperty.RegisterAttached<Control, StackPanel?>("Field", typeof(FieldParts), inherits: true);

    private static readonly AttachedProperty<Link?> LinkProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, Link?>("Link", typeof(FieldParts));

    static FieldParts()
    {
        IsWiredProperty.Changed.AddClassHandler<StackPanel>((panel, e) =>
        {
            if (e.NewValue is true) panel.SetValue(FieldProperty, panel);
            else panel.ClearValue(FieldProperty);
            Update(panel);
        });
        FieldProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (!IsPart(control, e.GetNewValue<StackPanel?>() ?? e.GetOldValue<StackPanel?>())) return;
            Update(e.GetOldValue<StackPanel?>());
            Update(e.GetNewValue<StackPanel?>());
        });
        Control.LoadedEvent.AddClassHandler<Control>((control, _) =>
        {
            if (IsPart(control, control.GetValue(FieldProperty))) UpdateAround(control);
        });
        DataValidationErrors.HasErrorsProperty.Changed.AddClassHandler<Control>((control, _) => UpdateAround(control));
        DataValidationErrors.ErrorsProperty.Changed.AddClassHandler<Control>((control, _) => UpdateAround(control));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>(OnTextChanged);
        Visual.IsVisibleProperty.Changed.AddClassHandler<TextBlock>(OnTextChanged);
    }

    public static bool GetIsWired(StackPanel panel) => panel.GetValue(IsWiredProperty);

    public static void SetIsWired(StackPanel panel, bool value) => panel.SetValue(IsWiredProperty, value);

    private static void OnTextChanged(TextBlock text, AvaloniaPropertyChangedEventArgs e)
    {
        if (IsPart(text, text.GetValue(FieldProperty))) UpdateAround(text);
    }

    /// <summary>Whether a control can be the label, the control or a text of a field. The parts of a control's own template aren't.</summary>
    private static bool IsPart(Control control, StackPanel? field) => field is not null && control.TemplatedParent == field.TemplatedParent && control switch
    {
        Label => true,
        TextBlock => control.Classes.Contains("error") || control.Classes.Contains("hint"),
        _ => control is TemplatedControl { Focusable: true },
    };

    private static void UpdateAround(Control control) => Update(control.GetValue(FieldProperty));

    private static void Update(StackPanel? panel)
    {
        if (panel is null) return;
        var isWired = GetIsWired(panel);
        var control = isWired ? ControlOf(panel) : null;
        var label = isWired ? panel.Children.OfType<Label>().FirstOrDefault() : null;
        var link = panel.GetValue(LinkProperty);
        if (link is null || link.Control != control || link.Label != label)
        {
            link?.Undo();
            link = control is null ? null : new Link(control, label);
            panel.SetValue(LinkProperty, link);
        }

        var error = isWired ? TextOf(panel, "error") : null;
        var invalid = control is not null && DataValidationErrors.GetHasErrors(control);
        ((IPseudoClasses)panel.Classes).Set(":error", error is not null || invalid);
        link?.Give(error is not null || invalid, error ?? (invalid ? Messages(control!) : TextOf(panel, "hint")));
    }

    /// <summary>The group of radio buttons, or the first control that takes focus, also in a panel beside a button. A button only when there is nothing else.</summary>
    private static Control? ControlOf(StackPanel panel)
    {
        if (panel.Classes.Contains("radios")) return panel;
        var controls = Controls(panel).ToList();
        return controls.Find(control => control is not Button) ?? controls.FirstOrDefault();

        static IEnumerable<Control> Controls(ILogical parent) => parent.LogicalChildren.SelectMany(child => child switch
        {
            Label => [],
            // It has its own field.
            StackPanel inner when GetIsWired(inner) => [],
            TemplatedControl { Focusable: true } control => [control],
            _ => Controls(child),
        });
    }

    private static string? TextOf(StackPanel panel, string name)
    {
        var text = panel.Children.OfType<TextBlock>().FirstOrDefault(text => text.Classes.Contains(name) && (name == "hint" || text.IsVisible));
        var words = string.IsNullOrEmpty(text?.Text) ? text?.Inlines?.Text : text.Text;
        return string.IsNullOrEmpty(words) ? null : words;
    }

    private static string Messages(Control control) =>
        string.Join(Environment.NewLine, DataValidationErrors.GetErrors(control)!.Select(ErrorText.Of));

    /// <summary>What a field gave its control and label, to take back only that. Anything else is the app's own.</summary>
    private sealed class Link(Control control, Label? label)
    {
        private bool targetGiven;
        private bool nameGiven;
        private string? help;

        public Control Control => control;

        public Label? Label => label;

        public void Give(bool isError, string? text)
        {
            ((IPseudoClasses)control.Classes).Set(":error", isError);
            // A group isn't a target: it takes no focus itself.
            if (label is { Target: null } && control is not StackPanel)
            {
                label.SetCurrentValue(Label.TargetProperty, control);
                targetGiven = true;
            }
            if (label is not null && AutomationProperties.GetLabeledBy(control) is null)
            {
                control.SetCurrentValue(AutomationProperties.LabeledByProperty, label);
                nameGiven = true;
            }
            GiveHelp(text);
        }

        public void Undo()
        {
            ((IPseudoClasses)control.Classes).Set(":error", DataValidationErrors.GetHasErrors(control));
            if (targetGiven && label!.Target == control) label.SetCurrentValue(Label.TargetProperty, null);
            if (nameGiven && AutomationProperties.GetLabeledBy(control) == label) control.SetCurrentValue(AutomationProperties.LabeledByProperty, null!);
            GiveHelp(null);
        }

        private void GiveHelp(string? text)
        {
            var current = AutomationProperties.GetHelpText(control);
            if (!string.IsNullOrEmpty(current) && current != help) return;
            help = text;
            control.SetCurrentValue(AutomationProperties.HelpTextProperty, text);
        }
    }
}

/// <summary>The message of a validation error. An exception gives its message, without the name of its type.</summary>
internal sealed class ErrorText : IValueConverter
{
    public static ErrorText Message { get; } = new();

    public static string? Of(object? error) => error is Exception exception ? exception.Message : error?.ToString();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Of(value);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
