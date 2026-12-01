# Spinner

Live work in an app, drawn from the logo. Two shapes, both flat `indigo` (they take `currentColor`), both still under `prefers-reduced-motion`.

- **Hexagon** (`pb-spin pb-spin-hex`): a dash runs round the logo's hexagon, once every 1.2s. The default. Use it for one thing that is running: a step, a run, a job, a page that is loading.
- **Rhombi** (`pb-spin pb-spin-rhombi`): three rhombus glyphs light in turn, top to bottom. Use it for a background task with no single subject (syncing, indexing, connecting), or where a hexagon would sit next to the hexagon mark and read as a logo.

Sizes: 16px (`icon-s`, inline and in chips), 20px (`pb-spin--m`, toolbars and step tiles) and 32px (`pb-spin--l`, a panel that is loading). Nothing larger.

Always pair a spinner with a word, in the same line or in the accessible name: "running", "Loading run", "Reconnecting". Show a spinner only for work that lasts longer than about 300ms, and replace it with a status word when the work ends.

Consumer provides: the inline SVG from the preview, a role="img" with an aria-label (or aria-hidden when the word is beside it).
Don't: use Fluent's round `Spinner`, colour it anything but `indigo` or `ink-muted`, put two spinners in one row, or spin anything else (icons, logos).
