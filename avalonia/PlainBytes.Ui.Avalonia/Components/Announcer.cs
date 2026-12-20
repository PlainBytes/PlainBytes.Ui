using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace PlainBytes.Ui;

/// <summary>
/// Names a message bar after its word and its sentence, and has screen readers say it when the bar appears and when
/// its text changes. Avalonia only announces a control with a live setting when its name changes.
/// </summary>
internal sealed class Announcer
{
    public static readonly AttachedProperty<bool> IsOnProperty =
        AvaloniaProperty.RegisterAttached<Announcer, HeaderedContentControl, bool>("IsOn");

    private static readonly AttachedProperty<Announcer?> CurrentProperty =
        AvaloniaProperty.RegisterAttached<Announcer, HeaderedContentControl, Announcer?>("Current");

    private readonly HeaderedContentControl _bar;
    private readonly List<AvaloniaObject> _ancestors = [];
    private readonly List<AvaloniaObject> _parts = [];
    private readonly List<INotifyCollectionChanged> _lists = [];
    private IDisposable? _name;
    private string _text = "";
    private string? _said;
    private bool _isWaiting, _isOff;

    static Announcer() => IsOnProperty.Changed.AddClassHandler<HeaderedContentControl>((bar, change) =>
    {
        bar.GetValue(CurrentProperty)?.Stop();
        bar.SetValue(CurrentProperty, change.GetNewValue<bool>() ? new Announcer(bar) : null);
    });

    private Announcer(HeaderedContentControl bar)
    {
        _bar = bar;
        bar.AttachedToVisualTree += OnAttached;
        bar.DetachedFromVisualTree += OnDetached;
        bar.PropertyChanged += OnBarChanged;
        if (bar.IsAttachedToVisualTree()) WatchAncestors();
    }

    public static bool GetIsOn(HeaderedContentControl bar) => bar.GetValue(IsOnProperty);

    public static void SetIsOn(HeaderedContentControl bar, bool value) => bar.SetValue(IsOnProperty, value);

    private void Stop()
    {
        _isOff = true;
        _bar.AttachedToVisualTree -= OnAttached;
        _bar.DetachedFromVisualTree -= OnDetached;
        _bar.PropertyChanged -= OnBarChanged;
        ForgetAncestors();
        ForgetParts();
        _name?.Dispose();
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => WatchAncestors();

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        ForgetAncestors();
        ForgetParts();
        _said = null;
    }

    private void OnBarChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty || e.Property == AutomationProperties.NameProperty
            || e.Property == HeaderedContentControl.HeaderProperty || e.Property == ContentControl.ContentProperty) Update();
    }

    private void OnAncestorChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty) Update();
    }

    private void OnPartChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBlock.TextProperty || e.Property == Run.TextProperty || e.Property == Visual.IsVisibleProperty
            || e.Property == ContentPresenter.ChildProperty) Update();
    }

    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) => Update();

    /// <summary>Waits for the template and for changes that come together, such as a new word with a new sentence.</summary>
    private void Update()
    {
        if (_isWaiting) return;
        _isWaiting = true;
        Dispatcher.UIThread.Post(Say, DispatcherPriority.Background);
    }

    private void Say()
    {
        _isWaiting = false;
        if (_isOff) return;
        ForgetParts();
        if (!_bar.IsAttachedToVisualTree() || !_bar.IsEffectivelyVisible)
        {
            _said = null;
            return;
        }

        var text = string.Join(": ", new[] { Words(_bar.HeaderPresenter), Words(_bar.Presenter) }.Where(words => words.Length > 0));
        if (text != _text)
        {
            _text = text;
            _name?.Dispose();
            // Below the values an app sets, so its own name wins.
            _name = _bar.SetValue(AutomationProperties.NameProperty, text, BindingPriority.Template);
        }

        var peer = ControlAutomationPeer.CreatePeerForElement(_bar);
        var name = peer.GetName();
        if (name == _said || name.Length == 0) return;
        var before = _said;
        _said = name;
        peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, before, name);
    }

    /// <summary>The visible text of a part without its buttons. Watches what can change it.</summary>
    private string Words(object? part)
    {
        if (part is Button or null) return "";
        if (part is AvaloniaObject watched)
        {
            watched.PropertyChanged += OnPartChanged;
            _parts.Add(watched);
        }
        if (part is Visual { IsVisible: false }) return "";
        if (part is ContentPresenter presenter) return Words(presenter.Child);
        if (part is not ILogical logical) return "";

        logical.LogicalChildren.CollectionChanged += OnListChanged;
        _lists.Add(logical.LogicalChildren);
        var inside = logical.LogicalChildren.Select(Words).ToList();
        return part is TextBlock text ? text.Inlines?.Text ?? text.Text ?? "" : string.Join(" ", inside.Where(words => words.Length > 0));
    }

    private void WatchAncestors()
    {
        ForgetAncestors();
        foreach (var ancestor in _bar.GetVisualAncestors())
        {
            ancestor.PropertyChanged += OnAncestorChanged;
            _ancestors.Add(ancestor);
        }
        Update();
    }

    private void ForgetAncestors()
    {
        foreach (var ancestor in _ancestors) ancestor.PropertyChanged -= OnAncestorChanged;
        _ancestors.Clear();
    }

    private void ForgetParts()
    {
        foreach (var part in _parts) part.PropertyChanged -= OnPartChanged;
        foreach (var list in _lists) list.CollectionChanged -= OnListChanged;
        _parts.Clear();
        _lists.Clear();
    }
}
