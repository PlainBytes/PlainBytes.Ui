# @plainbytes/ui

![PlainBytes.Ui mark](https://raw.githubusercontent.com/PlainBytes/PlainBytes.Ui/main/assets/marks/plainbytes-ui/plainbytes-ui-128.png)

PlainBytes design tokens, CSS components, rules and assets.

```sh
npm install @plainbytes/ui
```

Load the stylesheets in this order, and put `class="pb"` on the root element (`pb pb-app` in an app):

```js
import '@plainbytes/ui/fonts.css';
import '@plainbytes/ui/tokens.css';
import '@plainbytes/ui/components.css';
```

## Exports

| Export | Contents |
|---|---|
| `@plainbytes/ui/fonts.css` | `@font-face` rules for Archivo and JetBrains Mono, served from the package |
| `@plainbytes/ui/tokens.css` | Custom properties for light and dark, by `prefers-color-scheme` or `data-theme` |
| `@plainbytes/ui/components.css` | The `pb-*` component rules |
| `@plainbytes/ui/tokens` | Token values for JavaScript, with types |
| `@plainbytes/ui/tokens.json` | The raw tokens |
| `@plainbytes/ui/tokens.avalonia.axaml` | An Avalonia resource dictionary |
| `@plainbytes/ui/ansi.json` | The 16-colour terminal palette for light and dark |
| `@plainbytes/ui/search.js` | The search box script over Pagefind, with types. See `components/Search/README.md` |
| `@plainbytes/ui/assets/*` | Logos and project marks |

The package also contains the brand book in `rules/` and each component's guidelines and preview in `components/<Name>/`.

## Links

- Catalogue: https://plainbytes.github.io/PlainBytes.Ui/components/
- Source and changelog: https://github.com/PlainBytes/PlainBytes.Ui

## Licence

Apache-2.0. The fonts in `fonts/` are under the SIL Open Font License 1.1.
