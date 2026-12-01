# Button

Plain rectangular action: square corners (`radius-0`), no cut.

- **Primary** (`pb-btn pb-btn--primary`): `indigo` fill, `on-indigo` text. One per view: the action the page exists for ("Read the docs", "Get started").
- **Secondary** (`pb-btn--secondary`): `surface-sunken` fill with an inset `line-strong` edge. "View on GitHub", "NuGet".
- **Ghost** (`pb-btn--ghost`): `indigo` text only, for tertiary links in a row of actions.

Consumer provides: an `<a>` (navigation) or `<button>` (action) and a short verb-first label in sentence case.
Don't: round the corners, add a gradient, add an icon to every button, put two primary buttons side by side.
