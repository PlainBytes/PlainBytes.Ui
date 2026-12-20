using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace PlainBytes.Ui;

/// <summary>
/// The keyboard use of a group of radio buttons, for the radios class on a StackPanel. Tab stops once, at the chosen
/// option or else the first, and the arrow keys move to the next one and choose it, as in a browser. Other controls in
/// the panel keep their own stop.
/// </summary>
internal static class RadioKeys
{
    public static readonly AttachedProperty<bool> IsWiredProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, bool>("IsWired", typeof(RadioKeys));

    static RadioKeys()
    {
        IsWiredProperty.Changed.AddClassHandler<StackPanel>(OnIsWiredChanged);
        ToggleButton.IsCheckedProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        InputElement.IsEffectivelyEnabledProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        Visual.IsVisibleProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        Control.LoadedEvent.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
    }

    public static bool GetIsWired(StackPanel panel) => panel.GetValue(IsWiredProperty);

    public static void SetIsWired(StackPanel panel, bool value) => panel.SetValue(IsWiredProperty, value);

    private static void OnIsWiredChanged(StackPanel panel, AvaloniaPropertyChangedEventArgs e)
    {
        panel.KeyDown -= OnKeyDown;
        panel.AttachedToLogicalTree -= OnAttached;
        if (e.NewValue is true)
        {
            panel.KeyDown += OnKeyDown;
            panel.AttachedToLogicalTree += OnAttached;
            Update(panel);
        }
        else
        {
            foreach (var radio in Options(panel)) radio.SetCurrentValue(InputElement.IsTabStopProperty, true);
        }
    }

    private static void OnAttached(object? sender, LogicalTreeAttachmentEventArgs e) => Update((StackPanel)sender!);

    private static void UpdateAround(RadioButton radio)
    {
        if (radio.GetLogicalAncestors().OfType<StackPanel>().FirstOrDefault(GetIsWired) is { } panel) Update(panel);
    }

    private static void Update(StackPanel panel)
    {
        var options = Options(panel);
        var stop = options.Find(radio => radio.IsChecked == true) ?? options.FirstOrDefault();
        foreach (var radio in options) radio.SetCurrentValue(InputElement.IsTabStopProperty, radio == stop);
    }

    /// <summary>The options that can be chosen.</summary>
    private static List<RadioButton> Options(StackPanel panel) =>
        [.. panel.GetLogicalDescendants().OfType<RadioButton>().Where(radio => radio.IsEffectivelyEnabled && radio.IsVisible)];

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Down or Key.Right => 1, Key.Up or Key.Left => -1, _ => 0 };
        if (step == 0 || e.KeyModifiers != KeyModifiers.None || e.Source is not RadioButton from) return;

        var options = Options((StackPanel)sender!);
        var at = options.IndexOf(from);
        if (at < 0) return;
        var next = options[(at + step + options.Count) % options.Count];
        next.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        next.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }
}
