# PlainBytes.Ui

![PlainBytes.Ui mark](assets/marks/plainbytes-ui/plainbytes-ui-128.png)

The PlainBytes design tokens and CSS components, published as `@plainbytes/ui`. Plain CSS, light and dark, for any framework. `PlainBytes.Ui.Avalonia` is the theme for Avalonia. The rules are in [rules/](rules/); each component's guidelines sit beside its styles in [components/](components/).

## Install

```sh
npm i @plainbytes/ui
```

## Use

Load the stylesheets in this order. `fonts.css` bundles Archivo and JetBrains Mono.

```js
import '@plainbytes/ui/fonts.css';
import '@plainbytes/ui/tokens.css';
import '@plainbytes/ui/components.css';
```

Put `pb` on the root element, or `pb pb-app` in an app, and use the classes:

```html
<body class="pb">
  <a class="pb-btn pb-btn--primary" href="/docs/">Read the docs</a>
  <a class="pb-btn pb-btn--secondary" href="/changelog/">Changelog</a>
  <span class="pb-version">
    <span class="pb-version__num">v1.2.0</span>
    <span class="pb-version__latest">Latest</span>
  </span>
</body>
```

The theme follows the system. To force one, set `data-theme="light"` or `data-theme="dark"` on `<html>`.

## Avalonia

`PlainBytes.Ui.Avalonia` has the tokens, the fonts and the first control themes for Avalonia 12. It is released on NuGet together with the npm package, at the same version. Add it to the app:

```sh
dotnet add package PlainBytes.Ui.Avalonia
```

Add the theme after `FluentTheme` in `App.axaml`, with `xmlns:pb="using:PlainBytes.Ui"` on the root element:

```xml
<Application.Styles>
    <FluentTheme />
    <pb:PlainBytesTheme />
</Application.Styles>
```

The classes and resources are in its [README](avalonia/PlainBytes.Ui.Avalonia/README.md).

## Catalogue

The catalogue at https://plainbytes.github.io/PlainBytes.Ui/components/ previews every component in both themes, next to its guidelines and the tokens. Its search box covers the catalogue and the PlainBytes site. The source is in [site/](site/); run it with `npm run site:dev`.

## Contributing

See [AGENTS.md](AGENTS.md) for the layout, the generated files and the checks to run before a commit.

## License

Apache-2.0. See [LICENSE](LICENSE).
