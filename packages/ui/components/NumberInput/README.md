# Number input

A field for a number. It looks like the text input in `Field`: 32px tall, `surface` fill, 1px `line-strong` edge, `radius-s` corners, with an up and a down chevron in `ink-muted` at the right.

- Wrap the `<input type="number">` in a `pb-number` span, inside a `pb-field` with its label and its hint or error.
- The top half of the right side adds one step and the bottom half removes one. Set `min`, `max` and `step` on the input.
- Hover, focus and invalid look as they do on the text input.
- Disabled: `surface-sunken` fill, `line` edge, `ink-muted` number and `line-strong` chevrons.
- Firefox shows its own spin buttons, because they can't be styled.

## Markup

```html
<div class="pb-field">
  <label class="pb-field__label" for="runs">Parallel runs</label>
  <span class="pb-number"><input class="pb-input" id="runs" type="number" min="1" max="8" value="3" aria-describedby="runs-hint"></span>
  <span class="pb-field__hint" id="runs-hint">1 to 8</span>
</div>
```

## Keyboard

- Type a number.
- Arrow up adds one step and Arrow down removes one.

Consumer provides: the label, the limits and the step, a hint that gives the limits, and an error that says which numbers fit.
Don't: use it for a number that is a name (a port, an id or a version goes in a text input), or leave the unit out of the label.
