# Diff view

A unified diff in the code view. Added lines on `diff-add` with a `signal-ok` plus; removed lines on `diff-del` with a `signal-fail` minus; hunk headers on `surface` between hairlines in `ink-muted`. Syntax colours stay on top of the tints.

- File list beside it: a `List` (`pb-list` rows) with the path in mono and `+12 −3` counts in `signal-ok` and `signal-fail` mono.
- Side by side only when the pane is wider than 1100px.

Consumer provides: parsed hunks with line numbers and kinds.
Don't: use saturated red and green fills, rely on colour without the + and − signs.
