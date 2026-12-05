# Code view

Source, logs and artifacts in a `surface-sunken` block with `radius-m` corners. Inside a pane body it fills the pane and drops its corners. Mono 13px/1.6, line numbers in `ink-muted` behind a hairline.

Syntax colours come from the `code-*` tokens, and `components.css` maps highlight.js classes onto them under `.pb`, so a highlight.js app needs no theme stylesheet:

| Token | Gets |
|---|---|
| `code-keyword` | keywords, literals, built-ins |
| `code-string` | strings, attribute values |
| `code-number` | numbers, meta |
| `code-function` | function names, titles, sections |
| `code-type` | types, classes |
| `code-variable` | variables, attributes |
| `code-comment` | comments, upright |

Inside code, colours may repeat and the magenta-family `code-type` is fine: the one-magenta rule is for UI.

Consumer provides: highlighted HTML (highlight.js or similar) and line numbers.
Don't: use an editor theme's own palette, italicise comments, put code on `surface`.
