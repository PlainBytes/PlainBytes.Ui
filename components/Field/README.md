# Field

Text inputs, selects, text areas, checkboxes and switches. `surface` fill, 1px `line-strong` edge, `radius-1` (2px) on text boxes only, 32px tall.

- Label above in `app-label`; hint below in `app-caption` `ink-muted`; error below in `signal-fail` 12px/600, replacing the hint, and `aria-invalid="true"` on the control turns its edge `signal-fail`.
- Focus: the standard 2px `indigo` ring, offset 0 on inputs so it hugs the edge.
- Mono (`pb-input--mono`) for paths, commands, ids and YAML.
- Select: wrap the `<select>` in `pb-select` for the chevron. Checkbox: `pb-check`, square, `indigo` when checked. Switch: `pb-switch`, a square track and square thumb.
- Placeholder text is an example, never the label.

Consumer provides: `<label for>`, the control, a hint or error message that says what to do.
Don't: use floating labels, rounded or pill inputs, coloured fills, or red without words.
