using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Metadata;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// Draws a spinner in the colour of the text around it: the shapes and the timing of <c>spinner.css</c>. Style
/// animations drive it, because Avalonia pauses those while a control is hidden.
/// </summary>
[PseudoClasses(Still)]
internal sealed class SpinnerDrawing : Control
{
    public static readonly StyledProperty<bool> IsRhombiProperty =
        AvaloniaProperty.Register<SpinnerDrawing, bool>(nameof(IsRhombi));

    public static readonly StyledProperty<bool?> ReduceMotionProperty =
        AvaloniaProperty.Register<SpinnerDrawing, bool?>(nameof(ReduceMotion));

    public static readonly StyledProperty<double> TurnProperty =
        AvaloniaProperty.Register<SpinnerDrawing, double>(nameof(Turn));

    private const string Still = ":still";

    // On the 24px grid of the web's SVG.
    private const double Grid = 24, Stroke = 2.4, Pale = 0.22, Dash = 0.28;
    private static readonly TimeSpan Round = TimeSpan.FromSeconds(1.2);

    private static readonly Geometry Hexagon = Geometry.Parse("M12 2 20.66 7 20.66 17 12 22 3.34 17 3.34 7Z");

    // Round the hexagon, whose six sides are 10 long. A dash is measured in stroke widths.
    private const double Outline = 6 * 10 / Stroke;

    private static readonly Geometry[] Rhombi =
    [
        Geometry.Parse("M12 1.5 18 5 12 8.5 6 5Z"),
        Geometry.Parse("M12 8.5 18 12 12 15.5 6 12Z"),
        Geometry.Parse("M12 15.5 18 19 12 22.5 6 19Z"),
    ];

    private bool _isStill;

    static SpinnerDrawing() => AffectsRender<SpinnerDrawing>(IsRhombiProperty, TextElement.ForegroundProperty);

    public SpinnerDrawing() => Styles.Add(new Style(selector => selector.OfType<SpinnerDrawing>().Not(not => not.Class(Still)))
    {
        Animations =
        {
            new Animation { Duration = Round, IterationCount = IterationCount.Infinite, Children = { TurnAt(0), TurnAt(1) } },
        },
    });

    /// <summary>Three rhombi that light in turn, instead of the hexagon.</summary>
    public bool IsRhombi
    {
        get => GetValue(IsRhombiProperty);
        set => SetValue(IsRhombiProperty, value);
    }

    /// <summary>Whether to stand still. The system decides when it is null.</summary>
    public bool? ReduceMotion
    {
        get => GetValue(ReduceMotionProperty);
        set => SetValue(ReduceMotionProperty, value);
    }

    /// <summary>How much of a round is done, from 0 to 1.</summary>
    public double Turn
    {
        get => GetValue(TurnProperty);
        set => SetValue(TurnProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateStill();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        // The animation ends here. In a tab or a popup the styles stay applied, so only a change starts it again.
        PseudoClasses.Set(Still, true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ReduceMotionProperty) UpdateStill();
        // The rhombi change only three times in a round.
        else if (change.Property == TurnProperty && (!IsRhombi || Lit(change.GetOldValue<double>()) != Lit(change.GetNewValue<double>()))) InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var brush = TextElement.GetForeground(this);
        using var scale = context.PushTransform(Matrix.CreateScale(Bounds.Width / Grid, Bounds.Height / Grid));
        if (IsRhombi)
        {
            for (var i = 0; i < Rhombi.Length; i++)
            {
                using var opacity = context.PushOpacity(_isStill || i == Lit(Turn) ? 1 : Pale);
                context.DrawGeometry(brush, null, Rhombi[i]);
            }
            return;
        }

        if (_isStill)
        {
            context.DrawGeometry(null, new Pen(brush, Stroke), Hexagon);
            return;
        }
        using (context.PushOpacity(Pale)) context.DrawGeometry(null, new Pen(brush, Stroke), Hexagon);
        // A negative offset moves the dash along the path, which is clockwise.
        var dash = new DashStyle([Outline * Dash, Outline * (1 - Dash)], -Turn * Outline);
        context.DrawGeometry(null, new Pen(brush, Stroke, dash), Hexagon);
    }

    private static KeyFrame TurnAt(double turn) => new() { Cue = new Cue(turn), Setters = { new Setter(TurnProperty, turn) } };

    private static int Lit(double turn) => (int)(turn * Rhombi.Length) % Rhombi.Length;

    private void UpdateStill()
    {
        _isStill = ReduceMotion ?? SystemMotion.IsReduced;
        PseudoClasses.Set(Still, _isStill || !this.IsAttachedToVisualTree());
        InvalidateVisual();
    }
}
