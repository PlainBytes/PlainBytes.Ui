# App shell

The frame of a PlainBytes app: a `surface-sunken` sidebar on the left, a `surface` main column, one hairline between. Grid `sidebar-w` + `1fr`; the sidebar collapses to icons below 900px and becomes a drawer on phones.

- **Context switcher** (`pb-side__ws`): identity square, name in 14px/650, path in mono caption, an up-down chevron. Make it a `<button type="button">` with `aria-haspopup="menu"` that opens a `Menu`: it has a `surface-hover` fill on hover and while `aria-expanded` is `true`. A `div` has the same look at rest, for an app with one context.
- **Nav items** (`pb-side__item`): 20px icon, 13px/600 label in `pb-side__label`, 32px tall. The current one has `aria-current="page"`, a `surface-selected` fill and an `indigo` icon. Items have `radius-m` corners and a `surface-hover` fill on hover. Counts sit right in mono.
- Primary sections at the top, secondary (activity, settings, collapse) at the bottom after `pb-side__spacer`. A status line (`pb-side__note`) may sit above them.
- **Icon rail** (600 to 899px): the sidebar column is `control-l` + 2 × `space-2` wide. Items show only their icon; `pb-side__label` is visually hidden and stays the accessible name. Counts and `pb-side__note` are hidden, and `pb-side__ws` shows only its identity square. The name is visually hidden and stays the accessible name.
- **Drawer** (below 600px): one column. `pb-side` is hidden until it has `is-open`, then sits fixed on the left at full height and `sidebar-w` wide, with labels, `shadow-overlay` and a `pb-shell__scrim` behind it. Place `pb-shell__scrim` in `pb-shell` after `pb-side`. A `pb-side-toggle` icon button (`pb-iconbtn pb-side-toggle`) opens it; the toggle is hidden at 600px and wider.
- **Page head** (`pb-pagehead`): `app-title` name, mono meta, toolbar pushed right, hairline under.
- No header bar with the PlainBytes logo: the app is the product. Its own mark belongs in the window icon and the about page.

Consumer provides: the nav entries, the current one, the context and opening its menu. For the drawer: the toggle's place, `aria-label`, `aria-expanded` and `aria-controls` (the `pb-side` id), toggling `is-open`, closing on Escape, a scrim click and a followed link, moving focus into the drawer on open and back to the toggle on close, and making the rest of the page `inert` while the drawer is open.
Don't: put a gradient or the logo in the sidebar, use a filled `indigo` sidebar, add a second accent colour for the current item.
