# Tag

A label that names a kind: a step type, a flag, a file kind. 20px tall, `radius-s`, no chamfer.

- **Neutral** (`pb-tag`): `surface-sunken` with a `line` edge. Most tags: `agent`, `approval`, `command`.
- **Indigo** (`pb-tag--indigo`): structure the user should notice: `loop`, `ends loop`.
- **Signal** (`pb-tag--ok`, `--fail`, `--wait`): only when the tag states an outcome (`verdict`, `failed 2×`).
- **Mono** (`pb-tag--mono`): ids, branch names, model names.
- **Identity square** (`pb-swatch` with `--cat: var(--cat-N)`): an 8px square with `radius-xs` corners in a categorical colour before a name, for workspaces or series. Always beside the name.

Consumer provides: the text, lower case as the product writes it.
Don't: round it into a pill, colour tags by kind with more than these four fills, put more than three tags on one row.
