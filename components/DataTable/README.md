# Data table

Rows of like things: runs, workflows, files. No outer box, no zebra. Heads in `app-label` `ink-muted` over a `line-strong` rule; rows split by `line` hairlines.

- Hover `surface-hover`; selected (`aria-selected="true"`) `surface-selected`. Cells keep square corners; `pb-list` rows take `radius-m`.
- Times, durations, ids and versions in mono (`num` or `mono` cell class), right next to their words, never wrapped.
- Status in its own column as a `StatusBadge`. Dates as `26 Nov 2026`; times today as `14:12`.
- Simple lists (files, artifacts) use `pb-list` rows: icon, name, 32px.

Consumer provides: columns, rows, the selected one.
Don't: centre cell text, put actions in every row (use a menu), use cards for list items.
