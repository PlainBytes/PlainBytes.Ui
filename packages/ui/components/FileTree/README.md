# File tree

Folders and files as 28px rows, indented 16px per level (`--depth`), with a 16px twisty, a 16px single-stroke icon and the name in 13px Archivo. Lives in the side pane of a `SplitView`.

- Selected row: `surface-selected` with an `indigo` icon. Hover: `surface-hover`. Rows keep square corners.
- **Long names**: files longer than 16 characters are cut in the middle so the end and the extension stay (`pb-tree__name--split`: `pb-tree__head` ellipsis + the last 10 characters in `pb-tree__tail`). Folders end in an ellipsis. The full name is the row's `title`.
- Optional right-hand fact (`pb-tree__meta`): a change count, a size, `M`/`A`/`D` for a diff file list, in muted mono.
- Accessibility: `role="tree"`, rows `role="treeitem"` with `aria-level`, `aria-expanded` on folders and `aria-selected`. Exactly one row has `tabindex="0"` (the selected one, or the first), the rest `tabindex="-1"`, so the tree is one tab stop. Arrow keys move and open, as in any tree.
- The focus ring is drawn inside the row, because the pane cuts off what is outside.
- On Avalonia this is the look of every `TreeView`. Shutting a folder round the selected row selects the folder.
- Header: a `PaneHeader` titled "Files" with the count, filter and collapse-all.

Consumer provides: the nodes, which are open, the selected one.
Don't: scroll the tree sideways, show indent guides in colour, use folder icons in colour.
