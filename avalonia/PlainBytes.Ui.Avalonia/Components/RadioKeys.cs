using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// The keyboard use of radio buttons, for the radios class on a StackPanel. Tab stops once in a group, at the chosen
/// option or else the first, and the arrow keys move to the next one and click it, as in a browser. Other controls in
/// the panel keep their own stop. Any change in a panel works out all its stops again.
/// </summary>
internal static class RadioKeys
{
    public static readonly AttachedProperty<bool> IsWiredProperty =
        AvaloniaProperty.RegisterAttached<StackPanel, bool>("IsWired", typeof(RadioKeys));

    /// <summary>The nearest panel with the radios class. It is inherited, so it changes when an option comes or goes.</summary>
    private static readonly AttachedProperty<StackPanel?> PanelProperty =
        AvaloniaProperty.RegisterAttached<Control, StackPanel?>("Panel", typeof(RadioKeys), inherits: true);

    static RadioKeys()
    {
        IsWiredProperty.Changed.AddClassHandler<StackPanel>((panel, e) =>
        {
            if (e.NewValue is true) panel.SetValue(PanelProperty, panel);
            else panel.ClearValue(PanelProperty);
        });
        PanelProperty.Changed.AddClassHandler<RadioButton>((radio, e) =>
        {
            radio.SetCurrentValue(InputElement.IsTabStopProperty, true);
            Update(e.GetOldValue<StackPanel?>());
            Update(e.GetNewValue<StackPanel?>());
        });
        ToggleButton.IsCheckedProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        RadioButton.GroupNameProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        InputElement.IsEffectivelyEnabledProperty.Changed.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        Control.LoadedEvent.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        Control.UnloadedEvent.AddClassHandler<RadioButton>((radio, _) => UpdateAround(radio));
        // Of anything round the options too, but not the parts of an option, such as its ring.
        Visual.IsVisibleProperty.Changed.AddClassHandler<Control>((control, _) =>
        {
            if (control.TemplatedParent is not RadioButton) UpdateAround(control);
        });
        InputElement.KeyDownEvent.AddClassHandler<StackPanel>(OnKeyDown);
    }

    public static bool GetIsWired(StackPanel panel) => panel.GetValue(IsWiredProperty);

    public static void SetIsWired(StackPanel panel, bool value) => panel.SetValue(IsWiredProperty, value);

    private static void UpdateAround(Control control) => Update(control.GetValue(PanelProperty));

    private static void Update(StackPanel? panel)
    {
        if (panel is null) return;
        foreach (var group in Options(panel).GroupBy(GroupOf))
        {
            var stop = group.FirstOrDefault(radio => radio.IsChecked == true) ?? group.First();
            foreach (var radio in group) radio.SetCurrentValue(InputElement.IsTabStopProperty, radio == stop);
        }
    }

    /// <summary>What the options that exclude each other share: their name, or without one their parent, as in Avalonia.</summary>
    private static object? GroupOf(RadioButton radio) => string.IsNullOrEmpty(radio.GroupName) ? radio.Parent : radio.GroupName;

    /// <summary>The options of a panel that can be chosen, without those of another such panel in it.</summary>
    private static List<RadioButton> Options(StackPanel panel)
    {
        return [.. Shown(panel).Where(radio => radio.IsEffectivelyEnabled && radio.GetValue(PanelProperty) == panel)];

        static IEnumerable<RadioButton> Shown(Visual parent) =>
            parent.GetVisualChildren().Where(child => child.IsVisible).SelectMany(child => child is RadioButton radio ? [radio] : Shown(child));
    }

    private static void OnKeyDown(StackPanel panel, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Down or Key.Right => 1, Key.Up or Key.Left => -1, _ => 0 };
        if (step == 0 || !GetIsWired(panel) || e.KeyModifiers != KeyModifiers.None || e.Source is not RadioButton from) return;

        var options = Options(panel).FindAll(radio => Equals(GroupOf(radio), GroupOf(from)));
        var at = options.IndexOf(from);
        if (at < 0) return;
        var next = options[(at + step + options.Count) % options.Count];
        e.Handled = true;
        if (next == from && next.IsChecked == true) return;
        // The focus first, so that a click that opens something keeps the focus there.
        next.Focus(NavigationMethod.Directional);
        if (next.IsEffectivelyEnabled) ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(next)).Toggle();
    }
}
