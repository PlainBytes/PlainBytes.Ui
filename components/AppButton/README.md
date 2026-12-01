# App button

The site `Button` at app density: add `pb-btn--m` for the 32px `control-m` height and a 13px label. Kinds stay primary, secondary and ghost, plus danger.

- **One primary per view** (`Save`, `Run`). Everything else is secondary or ghost.
- **Danger** (`pb-btn--danger`): secondary shape with `signal-fail` text, for the first click on a destructive action ("Delete"). The confirm dialog's own button is the only filled one (`pb-btn--danger-fill`).
- **Icon with label**: a 16px icon before the word is fine in toolbars of the page head ("Edit with AI"). Icon-only actions use `IconButton`.
- **Disabled**: `disabled` or `aria-disabled="true"` turns it `surface-sunken` with `ink-muted` text. Say why near the button when it isn't obvious.

Consumer provides: a verb-first label in sentence case.
Don't: fill a danger button outside a confirm dialog, put two primaries side by side, round corners.
