# Radio

A short list of options where exactly one is chosen. A 16px square box with `radius-s` corners and a 1px `line-strong` edge, and the label in `app-body` beside it. The chosen option has an `indigo` edge and an 8px `indigo` square. Never a circle.

- Wrap the options in a `<fieldset class="pb-radios">`. Its `<legend>` takes `pb-field__label` and names the group. The options stand 8px apart.
- A checkbox (see `Field`) is a filled `indigo` box with a tick, so the two stay easy to tell apart.
- Hover: `ink-muted` edge, unless the option is chosen. Focus: the standard `indigo` ring round the box.
- Disabled: `surface-sunken` box with a `line` edge, and `ink-muted` mark and label. Disable one option, or the whole `<fieldset>`.
- Invalid: `role="radiogroup"` and `aria-invalid="true"` on the fieldset turn every edge `signal-fail`. Put a `pb-field__error` below the options and point to it with `aria-describedby`.

## Markup

```html
<fieldset class="pb-radios">
  <legend class="pb-field__label">After the run</legend>
  <label class="pb-radio"><input type="radio" name="after" checked> Keep the worktree</label>
  <label class="pb-radio"><input type="radio" name="after"> Merge into main</label>
</fieldset>
```

## Keyboard

- Tab goes to the chosen option, and from there out of the group.
- The arrow keys move to the next or previous option and choose it.
- Space chooses the focused option when none is chosen yet.
- Another control between the options, such as a text input, keeps its own stop.

Consumer provides: the legend, the options with the same `name`, and which one is chosen.
Don't: use a radio for a single yes or no (that is a checkbox), use it for a long list (that is a select), or leave a group without a legend.
