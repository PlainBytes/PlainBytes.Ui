using System.Collections.Specialized;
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
/// the label names the group.
/// </summary>
internal static class FieldParts
{
    public static readonly AttachedProperty<bool> IsWiredProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, bool>("IsWired", typeof(FieldParts));

    /// <summary>The control that the panel is connected to.</summary>
    private static readonly AttachedProperty<Control?> ControlProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, Control?>("Control", typeof(FieldParts));

    /// <summary>The help text that a field gave the control, to tell it from the app's own.</summary>
    private static readonly AttachedProperty<string?> GivenHelpProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("GivenHelp", typeof(FieldParts));

    private static readonly AttachedProperty<NotifyCollectionChangedEventHandler?> ChildrenHandlerProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, NotifyCollectionChangedEventHandler?>("ChildrenHandler", typeof(FieldParts));

    static FieldParts()
    {
        IsWiredProperty.Changed.AddClassHandler<StackPanel>(OnIsWiredChanged);
        DataValidationErrors.HasErrorsProperty.Changed.AddClassHandler<Control>((control, _) => UpdateAround(control));
        DataValidationErrors.ErrorsProperty.Changed.AddClassHandler<Control>((control, _) => UpdateAround(control));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>(OnTextChanged);
        Visual.IsVisibleProperty.Changed.AddClassHandler<TextBlock>(OnTextChanged);
    }

    public static bool GetIsWired(StackPanel panel) => panel.GetValue(IsWiredProperty);

    public static void SetIsWired(StackPanel panel, bool value) => panel.SetValue(IsWiredProperty, value);

    private static void OnIsWiredChanged(StackPanel panel, AvaloniaPropertyChangedEventArgs e)
    {
        panel.AttachedToLogicalTree -= OnAttached;
        panel.Children.CollectionChanged -= panel.GetValue(ChildrenHandlerProperty);
        panel.ClearValue(ChildrenHandlerProperty);
        if (e.NewValue is not true) return;

        // The collection doesn't say whose children it has.
        NotifyCollectionChangedEventHandler onChildrenChanged = (_, _) => Update(panel);
        panel.SetValue(ChildrenHandlerProperty, onChildrenChanged);
        panel.AttachedToLogicalTree += OnAttached;
        panel.Children.CollectionChanged += onChildrenChanged;
        Update(panel);
    }

    private static void OnAttached(object? sender, LogicalTreeAttachmentEventArgs e) => Update((StackPanel)sender!);

    private static void OnTextChanged(TextBlock text, AvaloniaPropertyChangedEventArgs e)
    {
        if (text.Classes.Contains("error") || text.Classes.Contains("hint")) UpdateAround(text);
    }

    private static void UpdateAround(Control control)
    {
        for (var at = ((ILogical)control).LogicalParent; at is not null; at = at.LogicalParent)
        {
            if (at is not StackPanel panel || !GetIsWired(panel)) continue;
            Update(panel);
            return;
        }
    }

    private static void Update(StackPanel panel)
    {
        var control = ControlOf(panel);
        var before = panel.GetValue(ControlProperty);
        panel.SetValue(ControlProperty, control);

        var label = panel.Children.OfType<Label>().FirstOrDefault();
        var error = TextOf(panel, "error");
        var invalid = control is not null && DataValidationErrors.GetHasErrors(control);
        var isError = error is not null || invalid;
        ((IPseudoClasses)panel.Classes).Set(":error", isError);
        if (control is null) return;

        ((IPseudoClasses)control.Classes).Set(":error", isError);
        if (label is not null)
        {
            if (control != panel && (label.Target is null || label.Target == before)) label.SetCurrentValue(Label.TargetProperty, control);
            if (AutomationProperties.GetLabeledBy(control) is null) control.SetCurrentValue(AutomationProperties.LabeledByProperty, label);
        }

        var help = error ?? (invalid ? Messages(control) : TextOf(panel, "hint"));
        var current = AutomationProperties.GetHelpText(control);
        if (!string.IsNullOrEmpty(current) && current != control.GetValue(GivenHelpProperty)) return;
        control.SetValue(GivenHelpProperty, help);
        control.SetCurrentValue(AutomationProperties.HelpTextProperty, help);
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
}

/// <summary>The message of a validation error. An exception gives its message, without the name of its type.</summary>
internal sealed class ErrorText : IValueConverter
{
    public static ErrorText Message { get; } = new();

    public static string? Of(object? error) => error is Exception exception ? exception.Message : error?.ToString();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Of(value);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
