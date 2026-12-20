# Tooltip

A few words about a control, shown on hover and keyboard focus. `ink` fill, `surface` text in `app-caption`, `radius-s` corners, `shadow-overlay`, no arrow, always one line.

- Put the control and its `pb-tip` in a `pb-tooltip` wrapper. The tip opens below the control, centred, 8px away. `pb-tooltip--top` opens it above, and `pb-tooltip--end` lines it up with the control's right edge, for the last button in a toolbar.
- It opens 400ms after the pointer arrives and at once on keyboard focus, and stays open while the pointer is on the tip. A browser without `@starting-style` opens it at once on hover too.
- A shortcut goes in a `<kbd>` after the words, and only in a tip with `aria-hidden="true"`. Screen readers would read the words and the shortcut as one word.
- A container that scrolls or clips cuts an open tip off. Use `pb-tooltip--top` on its last row.
- No variant lines the tip up with the control's left edge, so leave room for a long tip on a control near the left edge.
- `is-open` keeps a tip open and `is-dismissed` keeps it closed.

## Labels

Every `IconButton` has a tooltip with the words of its `aria-label`. Hide that tip from screen readers with `aria-hidden="true"`, so the label is read once. A tip that adds something gets `role="tooltip"` and an `id`, and the control points to it with `aria-describedby`.

```html
<span class="pb-tooltip">
  <button class="pb-iconbtn" aria-label="Run again">…</button>
  <span class="pb-tip" aria-hidden="true">Run again<kbd>Ctrl R</kbd></span>
</span>

<span class="pb-tooltip pb-tooltip--top">
  <button class="pb-btn pb-btn--m pb-btn--secondary" aria-describedby="sign-off-tip">Sign off</button>
  <span class="pb-tip" role="tooltip" id="sign-off-tip">Merges the worktree</span>
</span>
```

## Escape

Escape must close an open tip, and CSS can't do that. Add this script once per page. The tip stays closed until both the pointer and the focus have left the control.

```js
document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape') for (const t of document.querySelectorAll('.pb-tooltip:is(:hover, :has(:focus-visible))')) t.classList.add('is-dismissed');
});
// When one of the two leaves, the other may still hold the tip.
for (const [type, other] of [['pointerout', ':has(:focus-visible)'], ['focusout', ':hover']]) document.addEventListener(type, (e) => {
  const t = e.target.closest('.pb-tooltip');
  if (t && !t.contains(e.relatedTarget) && !t.matches(other)) t.classList.remove('is-dismissed');
});
```

Consumer provides: the control with its own label, the tip's words, the shortcut if there is one, and the script.
Don't: put a link, a button or anything a person must read in a tip, write more than one line, or add a tip that repeats a visible label.

## Avalonia

Stock `ToolTip.Tip` has this look, opens below the control and on keyboard focus, and closes with Escape, with no script. `ToolTip.Placement` is `Top` for above and `BottomEdgeAlignedRight` for the control's right edge. A text longer than 320px wraps.
