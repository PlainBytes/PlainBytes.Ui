# Split view

Two panes side by side (or stacked) inside one hairline frame, with a divider you can always see and drag. Used for a file tree beside its preview, a list beside its detail, a diff file list beside the diff.

- **Frame** (`pb-split`): one 1px `line` border round the whole view.
- **Panes** (`pb-pane`): the side pane (`pb-pane--side`) is `surface-sunken`, like the app sidebar; the main pane (`pb-pane--main`) is `surface`. Each pane starts with a `PaneHeader` and scrolls only its body (`pb-pane__scroll`), so headers stay put. A pane body with nothing focusable inside gets `tabindex="0"`, so keyboard users can scroll it.
- **Divider** (`pb-split__handle`): a visible hairline with a 5×24 grip in the middle, a 9px hit area centred on the line, `col-resize` cursor. Hover, drag (`is-dragging`) and keyboard focus turn it 2px `indigo`, and the focus ring is round the grip. Stacked panes use `pb-split--vertical`, and the side pane then has a height of its own instead of a width.
- **Keyboard**: `role="separator"` with `aria-valuenow`, `aria-orientation` (`vertical` for a divider between columns, `horizontal` between rows), `tabindex="0"`. Arrow keys move 16px, Shift + arrow 64px, Home and End jump to the limits, Enter and double-click reset to the default.
- **Limits**: side pane 180px minimum, main pane 280px minimum; stacked panes keep at least their 40px header; remember the width per view.
- **Narrow** (under 600px): no split. The side pane fills the width; choosing an item replaces it with the main pane, whose header starts with "← Files".

Consumer provides: the two panes, a default width and a storage key.
Don't: hide the divider until hover, put a gap or a separately rounded panel between the panes, frame each pane separately.
