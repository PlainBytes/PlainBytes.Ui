# Changelog

Every release of `@plainbytes/ui` and `PlainBytes.Ui.Avalonia` adds a `## <version>` section here, newest first.

## 0.4.0

### Added

- `PlainBytes.Ui.Avalonia`, a NuGet package for Avalonia 12.2.1 or later: the tokens in light and dark, both fonts, the Fluent accent, corner radii and focus ring, and themes for buttons, icon buttons and scroll bars. Add `<pb:PlainBytesTheme />` after `<FluentTheme />`. (#25)
- The sizes and colours that only the buttons and the scroll bar use are now custom properties, such as `--app-button-icon-gap`, and Avalonia resources of the same name. The focus ring has a `--focus-offset` token. (#25)
- Six components: Radio (`pb-radio`), NumberInput (`pb-number`), Slider (`pb-slider`), ProgressBar (`pb-progress`), Tooltip (`pb-tooltip`, which opens the existing `pb-tip` on hover and keyboard focus) and Expander (`pb-expander`). They use native elements and ship no script; the READMEs have short ones to copy for the slider and the tooltip.
- The Avalonia form controls: themes for `TextBox`, `ComboBox`, `CheckBox`, `ToggleSwitch`, `RadioButton`, `NumericUpDown` and `Slider`, the class `field` that connects a label, a control and its hint or error, and the class `radios` for a group of options. (#27)
- The web field has a disabled look for inputs, selects, checkboxes and switches, an indeterminate checkbox and a selection colour. (#27)
- The Avalonia layout: `TabStrip` and `TabControl`, the classes `pane-header` and `segmented`, `split` with a themed `GridSplitter`, and `app-shell` on Avalonia's `SplitView`, whose sidebar becomes a rail of icons and then a drawer as the window gets narrow. (#30)
- The context switcher of the app shell (`pb-side__ws`) can be a `button` that opens a menu, with a hover fill, and keeps its name for screen readers in the icon rail. On Avalonia it's a `Button` with the class `workspace`. (#30)
- The Avalonia status components: the classes `spinner`, `status`, `mark`, `tag`, `swatch`, `version`, `message` and `empty`, and a theme for `ProgressBar`. Spinners stand still when Windows or macOS asks for reduced motion, or when an app sets the `ReduceMotion` resource. (#28)
- The `--message-bar-text-width` token. (#28)
- Avalonia tooltips, menus, flyouts and dialogs, with their shadows. Themes for `ToolTip`, `MenuFlyout`, `ContextMenu`, `Menu` and `Flyout` change every one in an app. A tooltip also opens on keyboard focus. The class `dialog` on a `Window` draws the frame and dims the owner. (#29)
- The web menu has rows that are disabled, checked or open a submenu. (#29)
- The Avalonia file tree, lists and expander: themes for `TreeView`, `ListBox` and `Expander`, which change every one in an app. Up, Home and End work in a tree, the focus stays in it when a folder closes round the selected row, and a long file name is cut in the middle. (#31)
- The Avalonia stepper, install line and terminal: the classes `steps`, `install-line` and `terminal`. A `ListBox` with the class `terminal` shows a long log and follows its end. (#31)
- List (`pb-list`) is a component of its own. Its styles were part of the data table, and the class names stay. (#31)
- The steps of a web stepper and the web terminal have names for screen readers in their previews, and the terminal is a Tab stop. (#31)
- The `--icon-stroke` and `--chevron` size tokens.
- One GitHub release publishes the npm and the NuGet package at the same version. (#32)

### Changed

- `components.css` reads these properties, so it needs the `tokens.css` of the same version. (#25)
- `pb-check` is only as wide as its content. In a grid or column it no longer fills the row, so its click area is smaller. (#27)
- In the previews, tabs and the segmented switch are one Tab stop, and their READMEs ask for arrow keys. The focus ring of a tab is drawn inside it. (#30)
- On Avalonia, every `GridSplitter` gets the look of the split view's divider. One between rows needs `ResizeDirection="Rows"`. (#30)
- The focus ring of a row in a file tree, list or data table is drawn inside the row. A loop in the stepper wraps when it doesn't fit. (#31)
- The word of a message bar has weight 600 instead of 650. The text of an empty state has a 20px line and is at most 360px wide, and a version chip is always 23px high. (#28)

### Fixed

- The site header shows the product name in `ink` instead of `indigo`. (#34)
- The switch shows its track, thumb and focus ring in forced colours. (#27)
- The divider of a split view no longer draws a second focus ring along its whole length. (#30)
- In the previews, a screen reader no longer reads a spinner's name beside its status word. (#28)
- The title of a dialog has the size, weight and spacing that it always showed in an app, also outside `pb-app`. (#29)

## 0.3.0

### Added

- `pb-search`, a search box over Pagefind, shipped as `@plainbytes/ui/search.js` with its styles in `components.css`. It searches the site's own index and merges the indexes of the other PlainBytes sites, with project chips, keyboard support and a quiet fallback when an index is missing. (#17)
- The catalogue publishes a Pagefind index at `/PlainBytes.Ui/pagefind/` and has the search box in its side nav. (#17)

### Changed

- The catalogue opens straight on its components: its root redirects to the component list, and the getting-started steps are in the README. (#17)

## 0.2.0

### Changed

- Neutral greys replace the indigo-tinted neutrals, so the light and dark themes read as white and black. Dark `surface` is now `#18181b`.
- `indigo` is a step calmer (`#4f46d8` light, `#9b95f7` dark), and `magenta` and the dark signal colours are softer. The brand ramp is regenerated from the new `indigo`.
- Corners take a radius from one scale instead of being square: buttons, menus, dialogs, fields, tags, chips, code blocks and the split view are rounded.
- Chamfers are a site-only signature on project cards and the hero. Version chips, install lines and code blocks lose theirs.
- Hover and selection in rows, menus, the sidebar and the file tree use neutral `surface-hover` and `surface-selected` instead of `indigo-tint`.
- Menus, dialogs and tooltips sit on `surface-raised` with `shadow-overlay`.
- The primary button darkens on hover instead of turning `ink`; the selected segment of `pb-seg` is a raised option instead of an `ink` fill.

### Added

- Colour tokens `surface-raised`, `surface-hover`, `surface-selected` and `shadow-color`.
- Radius tokens `radius-xs`, `radius-s`, `radius-m` and `radius-l`.
- `shadow-overlay`, emitted as a CSS custom property, an Avalonia `BoxShadows` resource per theme and `tokens.shadow` in JS.
- `npm run brand-ramp` regenerates the Fluent brand ramp from `indigo`.

### Deprecated

- `radius-1`: use `radius-xs`. It goes in the next major version.

## 0.1.2

### Changed

- Published from GitHub Actions with npm provenance. The package contents are the same as 0.1.0. (#8, #9)

## 0.1.0

First release.

- Design tokens as CSS custom properties, typed JS values, JSON, an Avalonia dictionary and an ANSI palette.
- Styles for 28 components in `components.css`, with their guidelines in `components/`.
- The brand book in `rules/`, the logos and project marks, and the Archivo and JetBrains Mono fonts.
