# Terminal

Embedded terminals (xterm.js), logs and TUIs use the 16 `ansi-*` tokens on `surface-sunken`, in both themes. Bright colours are for emphasis, not for a second palette.

xterm.js theme: `background` = `surface-sunken`, `foreground` = `ink`, `cursor` = `indigo`, `selectionBackground` = `indigo-tint`, and `black` … `brightWhite` from `ansi-black` … `ansi-bright-white`. Rebuild the theme when the system theme changes.

Log lines: time and step in `ansi-bright-black`, success `ansi-green` with ✓, failure `ansi-red` with ✗, waiting `ansi-yellow` bold with the words, loops and links `ansi-blue`.

Consumer provides: ANSI output; the app maps it.
Don't: use the terminal's default palette, show a window frame around a terminal screenshot.
