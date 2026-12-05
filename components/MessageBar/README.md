# Message bar

A full-width band inside a page or panel that says something about the whole view. Tint fill with `radius-m` corners, a status mark and a bold word, then the sentence, then actions on the right.

- **Info** (default, `indigo-tint`): "Update available".
- **Ok** (`pb-msg--ok`): a result worth confirming ("Saved").
- **Wait** (`pb-msg--wait`): the user must act ("Waiting on you"). Several can exist in an app; one per view.
- **Fail** (`pb-msg--fail`): something broke ("Agent stopped"). Say what to do next.

Toasts use the same anatomy in a 360px box at the bottom right, on `surface-raised` with a 1px `line` edge, `radius-l` corners and `shadow-overlay`, and leave after 5s unless they hold an action.

Consumer provides: the word, one sentence, at most two actions.
Don't: add a coloured left border, use icons instead of the mark and word, stack more than two bars.
