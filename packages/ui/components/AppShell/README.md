# App shell

The frame of a PlainBytes app: a `surface-sunken` sidebar on the left, a `surface` main column, one hairline between. Grid `sidebar-w` + `1fr`; the sidebar collapses to icons below 900px and becomes a drawer on phones.

- **Context switcher** (`pb-side__ws`): identity square, name in 14px/650, path in mono caption, an up-down chevron.
- **Nav items** (`pb-side__item`): 20px icon, 13px/600 label, 32px tall. The current one has `aria-current="page"`, a `surface-selected` fill and an `indigo` icon. Items have `radius-m` corners and a `surface-hover` fill on hover. Counts sit right in mono.
- Primary sections at the top, secondary (activity, settings, collapse) at the bottom after `pb-side__spacer`. A status line (`pb-side__note`) may sit above them.
- **Page head** (`pb-pagehead`): `app-title` name, mono meta, toolbar pushed right, hairline under.
- No header bar with the PlainBytes logo: the app is the product. Its own mark belongs in the window icon and the about page.

Consumer provides: the nav entries, the current one, the context.
Don't: put a gradient or the logo in the sidebar, use a filled `indigo` sidebar, add a second accent colour for the current item.
