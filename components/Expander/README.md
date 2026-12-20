# Expander

A title that shows or hides the content below it, for settings and details that most people can skip. The head is 32px tall with `radius-m` corners, a chevron in `ink-muted` and the title in `app-label`. The chevron points right when closed and down when open.

- No box round it. Panels in an app are separated by space and hairlines, not by cards. Stack several with a 4px gap.
- A short fact about the content (`pb-expander__meta`) sits at the right of the head in `app-caption` `ink-muted`.
- The body is `app-body`, in line with the title.
- Hover: `surface-hover` on the head. Focus: the standard `indigo` ring round the head. It opens and closes at once, without motion.
- There is no disabled state. Leave the expander out when it has nothing to show.
- On Avalonia an app can disable it, which mutes the title, and it can open up, left or right too. The chevron then points to the content when open.

## Markup

It is a native `<details>`. Add `open` to show the content at first. Give several the same `name` to keep only one open at a time.

```html
<details class="pb-expander" open>
  <summary class="pb-expander__head">Advanced settings<span class="pb-expander__meta">2 changed</span></summary>
  <div class="pb-expander__body">…</div>
</details>
```

## Keyboard

- Tab goes to the head.
- Enter and Space open and close it.

Consumer provides: a title that says what is inside, the content, and the meta text if there is one.
Don't: put a button or a link in the head, nest one expander in another, or hide an error or a required field in a closed one.
