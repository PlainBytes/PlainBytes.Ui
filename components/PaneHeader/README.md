# Pane header

The one header for every pane and detail view: 40px, a hairline under it, the same order everywhere.

1. **What it shows.** For a file: a 16px file icon, the folder path relative to the workspace in muted mono, then the file name in mono 500. When space runs out the folder path is cut from the left (`pb-panehead__dir`, an RTL box around a `<bdi dir="ltr">`); the name never is. For a list pane: a 13px/600 title (`pb-panehead__title`), such as "Files".
2. **Facts** (`pb-panehead__meta`): size, line count, a count of items, or `+7 −2` in `signal-ok` and `signal-fail`. Muted mono 12px. It gives way before the name does.
3. **Actions** (`pb-panehead__actions`), pushed right: a segmented switch when the content has views (Rendered/Source, Unified/Side by side), a toolbar separator, icon buttons (copy path, open in editor, refresh), then at most one labelled action (Edit).

The full absolute path lives in the "Copy path" action and the tooltip, not in the header. Live states (following a log) sit before the icons as a `StatusBadge`. On phones the header starts with a "← Files" ghost button and keeps the switch; icon actions move into a More menu.

**Segmented switch** (`pb-seg`): a `surface-sunken` track with a 1px `line-strong` edge and `radius-m` corners, 24px options in 12px/600 with `radius-s` corners; the selected option is `surface-raised` with a `line-strong` edge and `ink` text. Two or three options, never more. The switch is one Tab stop, at the selected option, and the left and right arrow keys select the option beside it.

Consumer provides: the path or title, facts, views and actions. For the switch: `role="tablist"`, `role="tab"` with `aria-selected`, `tabindex="-1"` on every option but the selected one, and the arrow keys.
Don't: show an absolute path, put Refresh or a view toggle above or below the header, use underline tabs for view switching inside a pane.
