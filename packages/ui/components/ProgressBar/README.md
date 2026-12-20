# Progress bar

How much of a known amount of work is done. An 8px tall `line` track with `radius-xs` corners, filled in `indigo` from the left, as wide as its container. The end of the filled part is straight.

- Give it a label: a `pb-field__label` above it, or an `aria-label`. Show the value beside it in `pb-mono`.
- It never moves by itself. When the amount of work isn't known, use a `Spinner`. A bar without a `value` shows an empty track.
- It has no colours for success or failure. When the work ends, put a `StatusBadge` in its place.

```html
<div class="pb-field">
  <label class="pb-field__label" for="index">Indexing files</label>
  <progress class="pb-progress" id="index" value="62" max="100"></progress>
</div>
```

Consumer provides: the label, `value` and `max`, and the value as text.
Don't: animate it, colour it by result, or keep a full bar on the page once the work is done.
