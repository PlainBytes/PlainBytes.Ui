# InstallLine

A single shell command on `surface-sunken`, `code` type, `radius-m` corners, with a Copy button.

- Use the command from the project's README, unchanged. A greyed `$` marks it as a shell line and is excluded from the copy.
- Longer code samples use the same block without the prompt and Copy, and scroll sideways instead of wrapping.
- The command text (`pb-code__text`) carries `tabindex="0"`: on a phone it scrolls sideways, and keyboard users need to reach it to scroll.
- Copy says "Copied" for 1.4 seconds. Where the clipboard is missing or refuses, it says "Select to copy" until the next try.
- On Avalonia the command is a tab stop too, and the arrow keys, Home and End scroll it.

Consumer provides: the command string.
