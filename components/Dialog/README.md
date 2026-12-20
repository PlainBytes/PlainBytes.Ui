# Dialog

A modal question. `surface-raised` panel, 1px `line` edge, `radius-l` corners, `shadow-overlay`, 480px wide. The backdrop is `scrim`: translucent `ink` by day, black by night, never a blur.

- Title in `app-heading`. It states the question or the action ("Delete this run?"). Body says what happens, with the real names.
- Actions sit bottom right: the safe action first, the committing action last. A destructive dialog is the one place a filled danger button appears.
- Esc and the safe action close it; focus starts on the safe action for destructive dialogs, on the first field otherwise.

Consumer provides: title, body, two actions (three at most).
Don't: centre the text, add an icon above the title, put a close X when there is a Cancel button.

## Avalonia

A `Window` with the class `dialog`, opened with `ShowDialog`, draws the same panel round its `Title` and content and lays the scrim over its owner. In the page, a `HeaderedContentControl` with the class `dialog` inside a `Border` with the class `scrim` is the same panel.
