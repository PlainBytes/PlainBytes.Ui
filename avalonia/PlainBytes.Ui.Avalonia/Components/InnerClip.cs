using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PlainBytes.Ui;

/// <summary>
/// Cuts the content of a <see cref="Border"/> along the inside of its line. A Border cuts along the outside only, so
/// content with a fill of its own would cover the line at the rounded corners. The theme turns it on.
/// </summary>
internal sealed class InnerClip : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<InnerClip, Border, bool>("IsEnabled");

    /// <summary>The clip that was set here, on the content. One that the app set is never changed.</summary>
    private static readonly AttachedProperty<RectangleGeometry?> OwnProperty =
        AvaloniaProperty.RegisterAttached<InnerClip, Control, RectangleGeometry?>("Own");

    static InnerClip() => IsEnabledProperty.Changed.AddClassHandler<Border>((border, change) =>
    {
        border.LayoutUpdated -= OnLayoutUpdated;
        border.PropertyChanged -= OnPropertyChanged;
        if (change.NewValue is true)
        {
            border.LayoutUpdated += OnLayoutUpdated;
            border.PropertyChanged += OnPropertyChanged;
        }
        else
        {
            Release(border.Child);
        }
    });

    public static bool GetIsEnabled(Border border) => border.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Border border, bool value) => border.SetValue(IsEnabledProperty, value);

    private static void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Decorator.ChildProperty) Release(e.OldValue as Control);
    }

    private static void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (sender is not Border { Child: { } child } border) return;
        var own = child.GetValue(OwnProperty);
        if (child.Clip is not null && child.Clip != own) return;
        var radius = Math.Max(0, border.CornerRadius.TopLeft - border.BorderThickness.Left);
        var inside = new Rect(border.Bounds.Size).Deflate(border.BorderThickness).Translate(-child.Bounds.Position);
        if (child.Clip is not null && own!.Rect == inside && own.RadiusX == radius) return;
        own = new RectangleGeometry(inside, radius, radius);
        child.SetValue(OwnProperty, own);
        child.Clip = own;
    }

    private static void Release(Control? child)
    {
        if (child?.GetValue(OwnProperty) is not { } own) return;
        if (child.Clip == own) child.ClearValue(Visual.ClipProperty);
        child.ClearValue(OwnProperty);
    }
}
