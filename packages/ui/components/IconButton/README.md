# Icon button

A 32px square button with `radius-m` corners, one 20px icon and no label. Apps may use icons; sites still prefer words. Every icon button has an `aria-label` and a tooltip with the same words (and its shortcut).

- Icons: Fluent System Icons, **Regular** weight, 20px (16px in dense rows), `currentColor`. Never Filled except for a pressed toggle. No icon fonts, no emoji.
- Default `ink-muted`, hover `surface-hover` and `ink`, pressed toggle (`aria-pressed="true"`) `indigo-tint` and `indigo`.
- Danger (`pb-iconbtn--danger`): `signal-fail` icon. Always opens a confirm dialog.
- Group related buttons in a `pb-toolbar`; split groups with `pb-toolbar__sep`.
- Tooltip (`pb-tip`): `ink` fill, `surface` text, `radius-s` corners, `shadow-overlay`, no arrow, 12px.

Consumer provides: the icon, the label, the shortcut if there is one.
Don't: ship an icon-only button without a label, use an icon whose meaning needs the tooltip to guess (prefer a labelled button then), mix icon sets.
