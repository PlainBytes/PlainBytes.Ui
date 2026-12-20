# Tabs

Switch views inside one page: 32px tall, 13px/600 label, `ink-muted` until selected, then `ink` with a 2px `indigo` underline. Same rule as the site nav.

- A count (`pb-tab__count`) sits after the label in mono on `surface-sunken`, `radius-xs` corners.
- Document tabs (open runs) may carry a status mark before the label and a close button (`pb-tab__close`) after it.
- Tabs scroll sideways when they overflow; they never wrap. The focus ring is drawn inside the tab, so the scrolling strip never cuts it off.
- The strip is one Tab stop. Tab goes to the selected tab, and the arrow keys move from there.

Consumer provides: `role="tablist"`, `role="tab"` with `aria-selected`, `tabindex="-1"` on every tab but the selected one, the left and right arrow keys that select the tab beside it and move the focus and `tabindex` to it, a way to close a document tab with the keyboard, labels in sentence case.
Don't: use pill or boxed tabs, colour the selected tab's text `indigo`, italicise a tab.
