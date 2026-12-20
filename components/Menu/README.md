# Menu

A list of actions behind a "More" icon button or a right click. `surface-raised` panel with a 1px `line` edge, `radius-l` corners and `shadow-overlay`, 4px inset, 32px rows with `radius-s` corners.

- Row: 16–20px icon in `ink-muted`, label in 14px, shortcut right in mono.
- Hover and keyboard focus: `surface-hover` fill.
- Group with a hairline separator. Destructive items go last, in `signal-fail`, after a separator.
- Disabled: `ink-muted`, with the native `disabled`. The arrow keys skip it.
- Choice: `pb-menu__mark` before the label, in `ink`. A tick for one that is on or off, an 8px square for one out of several. The place stays empty when it's off, so the label doesn't move.
- Submenu: a chevron (`pb-menu__more`) at the right. The row keeps its fill while the submenu is open. The submenu starts at the right end of that row, over the edge of the menu, with its first row level with it.

Consumer provides: items with label, optional icon and shortcut, `role="menu"` with a name, `role="menuitem"` on the rows, `menuitemcheckbox` or `menuitemradio` with `aria-checked` on choices, `aria-haspopup="menu"` and `aria-expanded` on a row with a submenu, and the keys: arrows move and open and close a submenu, Enter chooses, Escape closes and gives the focus back.
Don't: nest more than one level, put a check icon and a radio square in the same menu.

## Avalonia

Stock `MenuFlyout`, `ContextMenu` and `Menu` have this look and these keys. `ToggleType` and `IsChecked` make a choice, and rows inside a `MenuItem` make a submenu.
