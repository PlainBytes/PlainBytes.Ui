# Status badge

A status as a square mark (`radius-xs` corners) and a word. The word carries the meaning; the colour only helps scanning. Plain (`pb-status`) in rows and headers; chip (`pb-status--chip`, `radius-s`) where it must stand out on its own.

| Status | Class | Mark |
|---|---|---|
| running | `is-running` | hexagon spinner in `indigo` (a full, still hexagon when motion is off) |
| succeeded | `is-ok` | filled square, `signal-ok` |
| failed | `is-fail` | filled square, `signal-fail` |
| waiting on you | `is-wait` | filled square, `signal-wait` |
| interrupted | `is-interrupted` | hollow square, `signal-wait` |
| cancelled | `is-cancelled` | hollow square, `ink-muted` |
| pending, unknown | `is-pending`, `is-unknown` | hollow or filled, `ink-muted` |

"Waiting on you" may repeat down a list; it is amber, not `magenta`. Words are lower case in rows ("succeeded"), as the product writes them.

The word is the accessible name, so the mark has none of its own. Set `aria-hidden="true"` on the spinner of `is-running`, or a screen reader says "running" twice.

Consumer provides: the status word, the state class.
Don't: show a mark without its word, use circles or pills, use `magenta` for a status.
