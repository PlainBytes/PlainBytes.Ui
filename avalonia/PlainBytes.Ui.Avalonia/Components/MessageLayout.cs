using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace PlainBytes.Ui;

/// <summary>
/// Lays out a message bar as the web does: the word, the sentence and the actions on one line, and on lines of their
/// own when the sentence would get too narrow. Its children are the word and the presenter of the content. The actions
/// are in the content, in a WrapPanel, which breaks its line by the width that the sentence gets from here.
/// </summary>
internal sealed class MessageLayout : Panel
{
    public static readonly StyledProperty<double> ColumnSpacingProperty = AvaloniaProperty.Register<MessageLayout, double>(nameof(ColumnSpacing));

    public static readonly StyledProperty<double> RowSpacingProperty = AvaloniaProperty.Register<MessageLayout, double>(nameof(RowSpacing));

    public static readonly StyledProperty<double> TextWidthProperty = AvaloniaProperty.Register<MessageLayout, double>(nameof(TextWidth));

    public static readonly DirectProperty<MessageLayout, double> SentenceWidthProperty =
        AvaloniaProperty.RegisterDirect<MessageLayout, double>(nameof(SentenceWidth), layout => layout.SentenceWidth);

    private double _sentenceWidth = double.NaN;
    private bool _isStacked;
    private double _dropped;
    private Control? _actions;

    static MessageLayout() => AffectsMeasure<MessageLayout>(ColumnSpacingProperty, RowSpacingProperty, TextWidthProperty);

    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    /// <summary>The narrowest sentence beside something else.</summary>
    public double TextWidth
    {
        get => GetValue(TextWidthProperty);
        set => SetValue(TextWidthProperty, value);
    }

    /// <summary>The width of a sentence that has actions.</summary>
    public double SentenceWidth
    {
        get => _sentenceWidth;
        private set => SetAndRaise(SentenceWidthProperty, ref _sentenceWidth, value);
    }

    private Control Word => Children[0];

    private ContentPresenter Content => (ContentPresenter)Children[1];

    protected override Size MeasureOverride(Size availableSize)
    {
        // Not UpdateChild: it builds the content again each time when the template does not recycle.
        Content.ApplyTemplate();
        Watch((Content.Child as WrapPanel)?.Children.FirstOrDefault(child => child.Classes.Contains("actions")));
        _actions?.Measure(Size.Infinity);
        Word.Measure(Size.Infinity);
        var actions = _actions?.DesiredSize.Width ?? 0;
        var beside = Word.DesiredSize.Width + ColumnSpacing;

        // The actions need to fit as well, because they stay right of the word.
        _isStacked = beside + Math.Max(TextWidth, actions) > availableSize.Width;
        var width = _isStacked ? availableSize.Width : availableSize.Width - beside;
        var isDropped = actions > 0 && TextWidth + ColumnSpacing + actions > width;
        _dropped = isDropped ? RowSpacing + _actions!.DesiredSize.Height : 0;
        SentenceWidth = double.IsInfinity(width) ? double.NaN
            : actions > 0 && !isDropped ? width - ColumnSpacing - actions
            : width;

        if (_isStacked) Word.Measure(availableSize);
        Content.Measure(new Size(width, double.PositiveInfinity));
        var (word, content) = (Word.DesiredSize, Content.DesiredSize);
        return _isStacked
            ? new Size(Math.Max(word.Width, content.Width), word.Height + RowSpacing + content.Height)
            : new Size(beside + content.Width, Math.Max(word.Height, content.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var word = Word.DesiredSize;
        if (_isStacked)
        {
            var top = word.Height + RowSpacing;
            Word.Arrange(new Rect(0, 0, finalSize.Width, word.Height));
            Content.Arrange(new Rect(0, top, finalSize.Width, Math.Max(0, finalSize.Height - top)));
        }
        else
        {
            var left = word.Width + ColumnSpacing;
            // The word stays on the line of the sentence when the actions are below it.
            Word.Arrange(new Rect(0, 0, word.Width, Math.Max(word.Height, finalSize.Height - _dropped)));
            Content.Arrange(new Rect(left, 0, Math.Max(0, finalSize.Width - left), finalSize.Height));
        }
        return finalSize;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Watch(null);
        InvalidateMeasure();
    }

    // On a line of their own, actions that get narrower don't change the size of the content.
    private void Watch(Control? actions)
    {
        if (actions == _actions) return;
        if (_actions is not null) _actions.PropertyChanged -= OnActionsChanged;
        _actions = actions;
        if (actions is not null) actions.PropertyChanged += OnActionsChanged;
    }

    private void OnActionsChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == BoundsProperty && e.GetOldValue<Rect>().Width != e.GetNewValue<Rect>().Width) InvalidateMeasure();
    }
}
