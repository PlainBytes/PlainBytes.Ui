# List

Things with a name and little else: files, artifacts, sessions. Rows are at least 32px high with 8px at the sides, an icon and a name 10px apart, and `radius-m` corners. No outer box and no lines between the rows.

- Hover `surface-hover`; selected (`aria-selected="true"`) `surface-selected`.
- For more than a name and a fact, use a `DataTable`. For folders, use a `FileTree`.
- Accessibility: `role="listbox"` with a name, rows `role="option"` with `aria-selected`. Exactly one row has `tabindex="0"` (the selected one, or the first), the rest `tabindex="-1"`, so the list is one tab stop. The arrow keys move the selection.
- The focus ring is drawn inside the row, because a list that scrolls cuts off what is outside.
- On Avalonia this is the look of every `ListBox`.

Consumer provides: the rows, the selected one.
Don't: put buttons in every row (use a menu), use cards for the rows.
