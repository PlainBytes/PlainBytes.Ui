# PlainBytes.Ui.Avalonia

PlainBytes design tokens, fonts and control themes for Avalonia, on top of the Fluent theme.

```sh
dotnet add package PlainBytes.Ui.Avalonia
```

Add the theme after `FluentTheme` in `App.axaml`. The Fluent theme comes with the package:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:pb="using:PlainBytes.Ui"
             x:Class="MyApp.App">
    <Application.Styles>
        <FluentTheme />
        <pb:PlainBytesTheme />
    </Application.Styles>
</Application>
```

## What it sets

- The design tokens as resources, such as `SurfaceBrush`, `Space4` and `TypeAppBodySize`. Colours follow the theme variant.
- Archivo in weights 400, 500, 600 and 700, and JetBrains Mono in 400 and 500, as `FontSans` and `FontMono`. Both fonts are in the package.
- The Fluent accent, corner radii and focus ring.

## Links

- Catalogue: https://plainbytes.github.io/PlainBytes.Ui/components/
- Source and changelog: https://github.com/PlainBytes/PlainBytes.Ui

## Licence

Apache-2.0. The fonts are under the SIL Open Font License 1.1, in `licenses/`.
