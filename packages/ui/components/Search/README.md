# Search

One search box for every PlainBytes site. Each site builds a [Pagefind](https://pagefind.app/) index at `<site root>/pagefind/`, and the box searches its own index plus the indexes of the other sites, so a reader finds a library's docs from the main site and the other way round. Results open in a panel under the box, not on a separate page.

The box is a `line-strong` edged input, 32px tall, `radius-s` corners, with a search glyph and a `/` hint in `ink-muted`. The panel matches Menu: `surface-raised`, a 1px `line` edge, `radius-l` corners, `shadow-overlay`, 4px inset.

- **Chips** (`pb-search__chip`): one per project in the results, with its count, plus All. Shown only when the results span two or more projects. The pressed chip is `indigo-tint` with `indigo` text.
- **Result** (`pb-search__result`): the page title in 14px/600, the project in 12px `ink-muted` on the right, and two lines of excerpt in 13px `ink-muted`. The search words are `<mark>`ed in `indigo-tint`. The active result takes `surface-hover` and a 2px `indigo` bar on its left edge.
- **Empty state**: "No results for “query”" in `ink-muted`. If the site's own index fails to load, the panel says "Search is not available right now."

## Markup

```html
<div class="pb-search" data-pb-search data-bundle="/pagefind/"
     data-merge="https://plainbytes.github.io/PlainBytes.Ui/pagefind/">
  <label class="pb-search__label" for="search">Search PlainBytes</label>
  <input class="pb-search__input" id="search" type="search" placeholder="Search docs">
  <kbd class="pb-search__key" aria-hidden="true">/</kbd>
</div>
<script>import '@plainbytes/ui/search.js';</script>
```

The bare `@plainbytes/ui/search.js` import goes through the site's bundler: a `<script>` in an Astro component, or a module that Vite bundles. Without a bundler, copy `node_modules/@plainbytes/ui/dist/search.js` into the site and load it by its URL: `<script type="module" src="search.js"></script>`.

The label is visually hidden but always there. Without JavaScript the box is a plain search field and nothing breaks; give it a `<form action>` if the site has a fallback.

The script enhances every `[data-pb-search]` on the page when it is imported. For boxes added later, call `initSearch(root)`:

```js
import { initSearch } from '@plainbytes/ui/search.js';
initSearch(container); // safe to call again; each box is enhanced once
```

It sets `role="combobox"`, `aria-expanded`, `aria-controls` and `aria-activedescendant` on the input, and adds the panel (`pb-search__panel` with the chips group, a `role="listbox"` of `role="option"` links and a note) and a visually hidden `role="status"` that announces the result count. Don't load `pagefind.js` yourself: the script imports it the first time the box gets focus.

## Data attributes

| Attribute | Default | Meaning |
|---|---|---|
| `data-pb-search` | | Marks the box for the script. |
| `data-bundle` | `/pagefind/` | URL of this site's Pagefind bundle. Use the site's base path, such as `/PlainBytes.Ui/pagefind/`. |
| `data-base-url` | the folder above `data-bundle` | Prefix for this site's result URLs, passed to Pagefind's `baseUrl`. Set it only when the bundle is not at `<site root>/pagefind/`. |
| `data-merge` | none | Other sites' bundle URLs, separated by spaces. |

## Merging

For each URL in `data-merge` the script first fetches `pagefind-entry.json`. If that fails, the index is skipped with a `console.warn` and the box carries on with the rest, so one site being down or not yet indexed never breaks search. Reachable indexes are added with `mergeIndex`, each with a `baseUrl` of the folder above its `pagefind/`: `https://plainbytes.github.io/PlainBytes.Ui/pagefind/` gives `/PlainBytes.Ui/`, so its results link into that site. Every site on the same origin should merge every other one.

Pages carry the Pagefind filters `project` (`Ui`, `Mediation`) and `type` (`Overview`, `Docs`, `Changelog`, `Catalogue`). The chips come from the `project` counts; the first `project` value of a page is its label in the results.

## Keyboard

- `/` focuses the first visible box from anywhere on the page, unless the reader is typing in a field.
- Arrow down and Arrow up move through the results and wrap; Enter opens the active result, or the first one.
- Tab moves from the box to the chips; Space or Enter presses a chip.
- Esc closes the panel and returns focus to the box. Esc again in an empty box returns focus to where `/` took it from.

Consumer provides: the label text, `data-bundle` with the site's base path, the other sites' bundles in `data-merge`, and `project` and `type` filters on every indexed page.
Don't: show results on a separate page, or use the placeholder as the label. A merged index on another origin needs CORS headers on that host; GitHub Pages sends them.
