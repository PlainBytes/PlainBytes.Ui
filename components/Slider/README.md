# Slider

Pick a rough amount between two ends. A 4px `line-strong` track with square ends, filled in `indigo` up to the thumb, and a 12 by 20px `indigo` thumb with `radius-xs` corners. 24px tall and as wide as its container. Horizontal only on the web.

- Put it in a `pb-field` with its label. Show the value beside it in `pb-mono`, because the track alone doesn't say it.
- Hover: the thumb darkens a step. Focus: the standard `indigo` ring round the whole control.
- Disabled: `line` track, with the filled part and the thumb in `line-strong`.
- An Avalonia `Slider` can also be vertical, reversed or have tick marks, in the same colours. Prefer the plain horizontal one.
- There is no invalid state, because every position is a valid value.

## Markup

`--value` is the filled part of the track, from 0 to 1. Set it in the `style` to match the value.

```html
<div class="pb-field">
  <label class="pb-field__label" for="context">Context to keep</label>
  <input class="pb-slider" id="context" type="range" min="0" max="100" value="40" style="--value:.4">
</div>
```

One listener per page keeps `--value` up to date. Set `--value` too when a script changes the slider's value.

```js
document.addEventListener('input', ({ target: s }) => { if (s.matches('.pb-slider')) s.style.setProperty('--value', (s.value - (s.min || 0)) / ((s.max || 100) - (s.min || 0))); });
```

## Keyboard

- The arrow keys move one step.
- Page up and Page down move further.
- Home and End go to the two ends.

Consumer provides: the label, `min`, `max` and `step`, the value as text, `--value` and the listener.
Don't: use it where the exact number matters (use a `NumberInput`), add tick marks, or colour the track by value.
