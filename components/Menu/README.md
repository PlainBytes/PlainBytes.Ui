# Menu

A list of actions behind a "More" icon button or a right click. `surface` panel with a 1px `line` edge, 4px inset, 32px rows, no shadow, square.

- Row: 16–20px icon in `ink-muted`, label in 14px, shortcut right in mono.
- Hover and keyboard focus: `indigo-tint` fill.
- Group with a hairline separator. Destructive items go last, in `signal-fail`, after a separator.

Consumer provides: items with label, optional icon and shortcut.
Don't: nest more than one level, put a check icon and a radio dot in the same menu.
