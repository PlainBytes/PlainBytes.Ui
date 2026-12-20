using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace PlainBytes.Ui;

/// <summary>
/// Has a button copy a text, and says whether that worked: <c>:copied</c> for a moment, or <c>:failed</c> until the next
/// try. The theme gives each a word, and screen readers say it. A button that leaves the window, or gets another text,
/// is as it was at first.
/// </summary>
internal sealed class CopyButton
{
    private const string Copied = ":copied";
    private const string Failed = ":failed";

    // As long as on the web.
    private static readonly TimeSpan Shown = TimeSpan.FromMilliseconds(1400);

    public static readonly AttachedProperty<string?> TextProperty =
        AvaloniaProperty.RegisterAttached<CopyButton, Button, string?>("Text");

    private static readonly AttachedProperty<CopyButton?> CurrentProperty =
        AvaloniaProperty.RegisterAttached<CopyButton, Button, CopyButton?>("Current");

    private readonly Button _button;
    private IDisposable? _timer;
    private int _try;

    static CopyButton() => TextProperty.Changed.AddClassHandler<Button>((button, _) =>
    {
        if (button.GetValue(CurrentProperty) is { } current) current.Reset();
        else button.SetValue(CurrentProperty, new CopyButton(button));
    });

    private CopyButton(Button button)
    {
        _button = button;
        button.Click += OnClick;
        button.DetachedFromVisualTree += (_, _) => Reset();
    }

    public static string? GetText(Button button) => button.GetValue(TextProperty);

    public static void SetText(Button button, string? value) => button.SetValue(TextProperty, value);

    private async void OnClick(object? sender, RoutedEventArgs e)
    {
        if (GetText(_button) is not { Length: > 0 } text) return;
        _timer?.Dispose();
        var current = ++_try;
        var worked = await Copy(_button, text);
        // Clicked again, gone or with another text since.
        if (current != _try) return;
        Show(worked ? Copied : Failed);
        if (worked) _timer = DispatcherTimer.RunOnce(() => Show(null), Shown);
    }

    /// <summary>Puts a text on the clipboard of the window a control is in. False where that isn't possible.</summary>
    public static async Task<bool> Copy(Visual from, string text)
    {
        try
        {
            if (TopLevel.GetTopLevel(from)?.Clipboard is not { } clipboard) return false;
            await clipboard.SetTextAsync(text);
            return true;
        }
        catch (Exception)
        {
            // Another app can hold the clipboard, and each platform reports that in its own way. The caller says so.
            return false;
        }
    }

    private void Reset()
    {
        _try++;
        _timer?.Dispose();
        Show(null);
    }

    private void Show(string? state)
    {
        var classes = (IPseudoClasses)_button.Classes;
        var peer = state is null ? null : ControlAutomationPeer.CreatePeerForElement(_button);
        var before = peer?.GetName();
        classes.Set(Copied, state == Copied);
        classes.Set(Failed, state == Failed);
        if (peer is not null) Announcer.Tell(peer, before, peer.GetName());
    }
}
