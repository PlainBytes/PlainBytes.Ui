# Stepper

The steps of a run or workflow as tiles with `radius-m` corners joined by hairlines; a loop frame takes `radius-l` (`pb-steps`, `pb-step`, `pb-steps__link`). Each tile: number in mono, status mark or spinner, name in 14px/600, meta caption below (kind, duration).

- Edge says the state: hairline `line` by default, `indigo` running, `signal-wait` waiting, `signal-fail` failed. Pending tiles keep the hairline with muted text and a hollow mark. Succeeded keeps the default edge with a `signal-ok` mark, so a finished run stays calm.
- The selected step (`aria-current="step"`) gets a 2px `indigo` edge and `indigo-tint` fill.
- A loop (`pb-steps__loop`) is a hairline box round its steps with a mono label in the edge ("fix-cycle 2/3").
- Steps wrap to the next line on narrow widths, also inside a loop. There is no vertical form.
- The mark and the edge say the state by colour alone, so give each step an `aria-label` with its number, name, meta and state, such as "1 plan, agent · 4m 12s, succeeded". Keep a space between the parts in the markup, so the label has the same words as the tile. Hide the spinner with `aria-hidden="true"`, because the label says it.

Consumer provides: steps with number, name, kind, duration and state; the selected one.
Don't: round the tiles, fill succeeded tiles green, show a spinner on more than the running step.
