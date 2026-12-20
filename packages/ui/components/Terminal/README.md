# Terminal

Embedded terminals (xterm.js), logs and TUIs use the 16 `ansi-*` tokens on `surface-sunken`, in both themes. Bright colours are for emphasis, not for a second palette.

xterm.js theme: `background` = `surface-sunken`, `foreground` = `ink`, `cursor` = `indigo`, `selectionBackground` = `indigo-tint`, and `black` … `brightWhite` from `ansi-black` … `ansi-bright-white`. Rebuild the theme when the system theme changes.

Log lines: time and step in `ansi-bright-black`, success `ansi-green` with ✓, failure `ansi-red` with ✗, waiting `ansi-yellow` bold with the words, loops and links `ansi-blue`.

Output that only shows is one `pb-term` element with `tabindex="0"`, `role="log"` and an `aria-label`, so the keyboard can scroll it and a screen reader has a name for it.

Use signs that JetBrains Mono has, such as ✓, ✗ and →. A sign such as ↻ can take another width and move the rest of its line. The web fonts of this package leave these signs out, so there they come from the next mono font.

On Avalonia a short output is one selectable text, and a long log is a list that copies whole lines.

Consumer provides: ANSI output; the app maps it.
Don't: use the terminal's default palette, show a window frame around a terminal screenshot.
