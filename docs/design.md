# PlainBytes.Ui: shared styles and components

Status: draft for review, updated 20 Dec 2026.

## Why

The style guide now exists in three places: the Design System artifact (where the app components were designed), `plugins/plainbytes-style/style/` in the marketplace (tokens, generated CSS and Avalonia files, copied into projects by `vendor.mjs`), and whatever each app copied. Every change means updating the artifact by hand and re-vendoring into each project.

PlainBytes.Ui is a separate repository that owns the tokens, the CSS components and the few components that need behaviour, and publishes them as versioned public npm packages on npmjs.com, with a NuGet package for Avalonia. Our apps (PlainBytes.Site in Astro, Whiphand in React and Fluent UI) install a version instead of copying files. The Design System artifact is generated from it, and the marketplace plugin's skills read the guide from the installed or latest package. Neither is a source any more.

## Goals

- One source of truth for tokens, component CSS, component docs and previews.
- Versioned public packages on npmjs.com that the site and Whiphand install and update with a version bump.
- Components that work in Astro (rendered at build time, no JavaScript needed to show them) and in React 19 with Fluent UI v9, from one implementation.
- Avalonia apps get the same components as the web, as native control themes fed by the same token values.
- The Design System artifact is generated from a release, never edited by hand, and the marketplace keeps no copy of the guide.
- A component catalogue site, built from the same sources with Astro, that previews every component in both themes and at phone and desktop widths. It is tested in CI and published later.

## Non-goals

- A full React component library, or replacing Fluent UI in Whiphand. Fluent keeps dialogs, menus, fields and focus management; we theme it.
- Shadow-DOM web components. They need JavaScript to render, hide markup from Testing Library and break ARIA ID references.
- Blazor controls. Blazor apps use the CSS, copied from the package by the marketplace plugin's `vendor.mjs`.
- A documentation framework such as Storybook. The components are HTML, CSS and light-DOM elements, so a small Astro site needs no framework adapter and doubles as a real Astro consumer.

## Decisions already made

| Decision | Source |
|---|---|
| Separate repository `PlainBytes.Ui` | request, 1 Dec 2026 |
| Publish public packages to npmjs.com (not GitHub Packages: no install token for contributors, trusted publishing, provenance, CDN previews) | 1 Dec 2026 |
| Package names `@plainbytes/ui` and `@plainbytes/ui-fluent` | 1 Dec 2026 |
| Repo slug `PlainBytes/PlainBytes.Ui` | 1 Dec 2026 |
| Licence Apache-2.0; fonts keep their OFL licence files | 1 Dec 2026 |
| CSS classes (`pb-*`) are the shared contract; behaviour comes from light-DOM custom elements | earlier discussion |
| Fluent UI stays in Whiphand and is themed from the tokens | earlier discussion |
| A component catalogue site in Astro inside the repo (`site/`), published later | 1 Dec 2026 |
| The marketplace plugin keeps no copy of the guide: its skills use the installed `@plainbytes/ui` or the latest release, so a Ui release needs no marketplace change | 18 Dec 2026 |
| Avalonia controls are hand-written XAML on top of `Avalonia.Themes.Fluent` 12, with values from `tokens.json`, published as `PlainBytes.Ui.Avalonia` on NuGet | 18 Dec 2026 |
| The npm and NuGet packages share one version and one GitHub release | 18 Dec 2026 |
| The app guide as reviewed: calmer option B tokens, framed `SplitView`, one `PaneHeader`, square marks, hexagon and rhombi spinners, amber `signal-wait` | artifact review |

## Open decisions

None. Everything above is settled; the builder's remaining choices are listed at the end.

## Repository layout

```
PlainBytes.Ui/
  tokens.json                      # the one source for tokens and component values (moved from the marketplace)
  rules/                           # brand book: README.md (rules), apps.md
  components/
    <Name>/
      README.md                    # guidelines, as in the artifact today
      preview.html                 # live preview, as in the artifact today
      <name>.css                   # this component's pb-* rules
      <name>.ts                    # behaviour, only for elements (split, tree, copy)
  assets/                          # logos, project marks, favicon
  fonts/                           # Archivo, JetBrains Mono woff2 + OFL.txt
  packages/
    ui/                            # @plainbytes/ui (built output + package.json)
    ui-fluent/                     # @plainbytes/ui-fluent
  avalonia/
    PlainBytes.Ui.Avalonia/        # the NuGet package
      Generated/                   # tokens and version, written by scripts/build.ts
      Base/                        # accent, corner radii, focus ring
      Components/                  # control themes, written by hand
    PlainBytes.Ui.Avalonia.Gallery/ # sample app, one sample per component
    PlainBytes.Ui.Avalonia.Parity/ # measures the samples for the parity check
    PlainBytes.Ui.Avalonia.Tests/  # headless tests of the themes, samples and package
    consumer/                      # app that installs the packed package
  site/                            # catalogue site (Astro), consumes @plainbytes/ui via the workspace
  scripts/                         # build, contrast check, parity check, artifact export (Node 24, TS run directly)
  tests/                           # element behaviour, visual and a11y checks
  .github/workflows/               # ci.yml, release.yml, security.yml
```

Components are kept per folder, so a component's guidelines, preview, CSS and behaviour sit together. The artifact's `project/` tree is a near copy of `rules/`, `tokens.json`, `components/` and `assets/`.

## Packages

### `@plainbytes/ui`

Everything framework-neutral. Subpath exports, so consumers load only what they use:

| Export | Contents |
|---|---|
| `@plainbytes/ui/tokens.css` | custom properties, light and dark via `prefers-color-scheme` and `[data-theme]` |
| `@plainbytes/ui/components.css` | all `pb-*` rules, built from `components/*/<name>.css` |
| `@plainbytes/ui/fonts.css` | `@font-face` for the bundled fonts (no Google Fonts at runtime) |
| `@plainbytes/ui/tokens` | typed token values for JS (`tokens.color.indigo.light`), and `ansi` and `brandRamp` |
| `@plainbytes/ui/elements` | registers `pb-split`, `pb-tree` and `pb-copy` |
| `@plainbytes/ui/elements/jsx` | JSX typings for those tags (React 19 and Astro) |
| `@plainbytes/ui/tokens.json`, `tokens.avalonia.axaml` | raw and Avalonia outputs. Avalonia apps use the NuGet package; the file stays because removing it is a breaking change |
| `@plainbytes/ui/assets/*` | logo, favicon, project marks |
| `rules/`, `components/*/README.md` (files in the tarball, not exports) | the brand book and component guidelines, read by the marketplace skills |

No runtime dependencies.

### `@plainbytes/ui-fluent`

`createPlainBytesThemes()` returns `{ light, dark }` Fluent v9 themes: the brand ramp, plus the overrides from the Apps section (neutrals, strokes, palette colours to the `signal-*` tokens, radii from the `radius-*` scale, `shadow-overlay` on flyouts and dialogs and no other shadow, font families). It also exports `useSystemTheme()` (follows `prefers-color-scheme`), `xtermTheme(mode)` and the highlight.js class mapping. Peer dependencies: `react` 19 and `@fluentui/react-components` 9. It depends on `@plainbytes/ui` at the same version.

Both npm packages release together under one version, and `PlainBytes.Ui.Avalonia` shares it.

### `PlainBytes.Ui.Avalonia`

One theme, `<pb:PlainBytesTheme />`, added after `<FluentTheme />`. It targets .NET 8 and .NET 10 and depends only on `Avalonia` and `Avalonia.Themes.Fluent` 12. It holds the light and dark tokens as resources, both fonts, the Fluent accent, corner radii, focus ring and scroll bars, the themes for `Button`, `AppButton` and `IconButton`, those for the form controls, those for tabs, pane headers, split views and the app shell, and those for spinners, statuses, tags, versions, message bars, empty states and progress bars, those for tooltips, menus, flyouts and dialogs, and those for trees, lists, steps, install lines, terminal output and expanders. The classes `field` and `radios` on a `StackPanel` have a helper in code: `field` connects the label, the control and the hint or error, and `radios` makes a group one Tab stop with arrow keys. `app-shell` on a `SplitView` has one too, which changes the sidebar with the width of the window. A spinner draws itself and asks Windows and macOS for reduced motion, which the resource `ReduceMotion` overrides. `message` has helpers that tell a screen reader about a new message and place its actions. `VersionChipLatest` is the word on the latest version, for an app to translate. A popup gets a transparent margin in which its shadow fits, and a tooltip opens on keyboard focus too. `dialog` on a `Window` draws the frame, dims the owner and chooses the first focus. A tree has helpers for its keys and for cutting file names, and a log has one that follows its end and copies the selected lines. The other components follow, with parity with the web as the goal. Its [README](../avalonia/PlainBytes.Ui.Avalonia/README.md) documents the classes and resources.

Values that only the buttons, the form controls, the layout, the status and floating components, trees, lists, steps, text blocks or the scroll bar use live under `component` in `tokens.json`. Except for the scroll bar, they feed both the CSS and the Avalonia themes, so a changed value reaches both. Other components keep such values in their CSS until they get an Avalonia theme.

Known limits:

- Button labels match the browser's position at 100% and 125% display scaling. Above that they can sit one or two device pixels lower.
- A weight of 650 (`heading`, `app-title`) shows as Archivo 700, because Avalonia gets static font files and the package has no 650.

## Elements (light DOM)

Each element enhances markup that is already on the page. It adds behaviour and never inserts or removes children, so React stays in charge of the DOM it renders and Astro output works before the script loads.

- **`<pb-split>`** wraps `.pb-pane--side`, `.pb-split__handle` and `.pb-pane--main`. Attributes: `orientation` (`horizontal` or `vertical`), `default-size`, `min`, `max`, `storage-key`. It writes the size to its own `--pb-split-size` custom property, which the CSS reads, so it never fights React over an inline `style`. It handles pointer drag, the keys from the SplitView README, double-click reset and `aria-valuenow`, and fires `pb-resize` with `{ size }`. Below 600px it does nothing; the app shows one pane at a time.
- **`<pb-tree>`** wraps a `role="tree"`. It handles roving focus, the arrow keys, Home and End, typeahead, Enter and Space, and fires `pb-select` and `pb-toggle` with the item's `data-id`. The app renders the rows and decides what is open and selected, so it stays the owner of the state.
- **`<pb-copy>`** wraps a button and a text target, copies the text and announces "Copied" through a live region. Used by InstallLine and "Copy path".

Spinners, status marks, tags, pane headers, steppers and the rest stay plain markup and CSS. Their READMEs give the markup, and React apps write small local components around it if they want props.

## Build

- `scripts/build.ts` concatenates the component CSS in a fixed order into `components.css`, generates `tokens.css`, `tokens.ts`, the Avalonia dictionaries, the NuGet package's version (from `packages/ui/package.json`) and the ANSI and brand-ramp exports from `tokens.json` (the marketplace's existing generator moves here), and compiles the element and Fluent TypeScript with `tsc` to ES modules with `.d.ts`. No bundler.
- `scripts/contrast.ts` checks every text pair the token usage notes promise (4.5:1) and every control edge (3:1), in both themes. CI fails on a miss.
- `scripts/export-artifact.ts` writes the artifact's `project/` folder from a build: rules, tokens, component READMEs and previews, with the built CSS as `components/bundle.css` and the assets.

## Tests

- `node --test` for the generators and the contrast check.
- Vitest with jsdom for element behaviour: keyboard paths, events, ARIA attributes, size clamping and storage.
- Playwright with headless Chromium against the built catalogue site: every component's preview in light and dark at 1280px and 390px, compared with committed screenshots, and axe on every catalogue page.
- `scripts/package-paths.test.ts` fails when the npm tarball lacks a file that the marketplace skills read.
- A consumer smoke test: a tiny Astro page and a tiny React and Fluent page install the packed tarballs (`npm pack`) and build.
- xUnit with Avalonia's headless platform, in its own CI job: every button kind, size and state against the tokens in both themes, label positions against the browser's, scroll bars, and the package contents. One test fails when a theme hard-codes a value. Others choose every component in the gallery in both themes.
- An Avalonia consumer: `avalonia/consumer` installs the packed NuGet package and checks the rendered buttons in both themes.
- The parity check, `scripts/parity.ts`, in its own CI job. It measures each matched `preview.html` in Chromium and its gallery sample on Avalonia's headless platform, at 100% scale, and compares what is painted: boxes, text and icons with their places, sizes and colours. It does so in light and dark, at rest, with the pointer on each item, and pressed and with keyboard focus for what Tab stops at and for the rows of a menu. `components/parity.json` lists every component as matched, pending, skipped or on one side only, with reasons and accepted differences. `npm test` runs the part that reads the files, `scripts/parity/presence.test.ts`: it fails for a component, theme or sample without an entry, and for a variant or state that no preview or sample shows. Each run saves side-by-side images, and `--self-check` runs broken fixtures to prove that the check finds what it should.

The parity check has limits:

- Letter shapes and icon outlines aren't compared, only their bounds, text style and colours. Another icon of the same size passes. The images are there to look at.
- Something behind an opaque box fails when the part of the box in sight covers all of it. Several boxes that only cover it together aren't found. Other overlaps, text carets, scroll bars and motion aren't compared.
- Space on the right of a text or icon that differs by less than 1px passes, because it only shows in the width. So does any padding that differs by less than 1px.
- The offset of an underline and the cursor aren't compared. Neither is movement of a whole item at hover, pressed or focus, because its place on the page is only compared at rest.
- Effects, masks, background images and several backgrounds on one element can't be measured, so they fail. So does a control that the browser draws itself. One that our CSS styles is measured, with the parts that the browser builds it from, such as the thumb of a slider.
- A gradient on the web counts as an icon with its colours, and a gradient of one colour as a box. A drawing or gradient on Avalonia is compared by its bounds and one colour.
- The web is measured with reduced motion. A tooltip that waits before it opens is compared only where the preview shows it open. The list that a `<select>` opens is drawn by the browser and isn't compared.
- Only what the preview shows is compared. The pointer rests on the middle of each item and of each keyboard stop in it, so the hover look of another part inside an item isn't measured. Pressed and focus are measured for the keyboard stops and the rows of a menu. In a list or tree that is one row.
- The number of keyboard stops is compared, except in a menu, where the number of rows is. How the keys move in a menu, list or tree isn't compared.
- Accessible names are compared where the web sets an `aria-label`. Roles aren't compared.

## Versioning and release

- Semver for the packages, using the marketplace's style rules: a changed token value or rule is minor; a removed token, a renamed class or a changed element attribute is major.
- `CHANGELOG.md` with a `## <version>` section per release. Tags are `v<version>`.
- The NuGet package takes its version from `packages/ui/package.json`. One GitHub release publishes it and the npm package.
- CI packs both packages once, without publishing. `scripts/check-packages.ts` reads the version inside each and fails when one differs from `packages/ui/package.json`. For a release it also checks the tag and the changelog section.
- `release.yml` runs for a published GitHub release. It runs the whole CI for the tag, then two separate jobs publish the files that CI packed: `npm`, with provenance, and `nuget`. Each uses trusted publishing from its own environment. Each skips a version that is already out, so a release that failed halfway can be run again. Actions are pinned to full SHAs with minimal permissions.
- Owner setup: create the `@plainbytes` organisation on npmjs.com, and add this repo, `release.yml` and the `npm` environment as the trusted publisher for both npm packages. On nuget.org, add a trusted publishing policy for this repo, `release.yml` and the `nuget` environment, and set the repository variable `NUGET_USER`.
- `security.yml` from the `ci-workflows` template.

## Consuming the packages

Consumers install from the public registries with no token or `.npmrc`. Dependabot keeps the version current in each consumer.

### PlainBytes.Site (Astro)

- `npm i @plainbytes/ui`. The base layout imports `tokens.css`, `fonts.css` and `components.css`, and loads `elements` in one `<script>` for `pb-copy`.
- Remove the vendored copies and the Google Fonts link.

### Whiphand (React, Fluent, Tauri)

- `npm i @plainbytes/ui @plainbytes/ui-fluent` in `apps/desktop`.
- `App.tsx`: `FluentProvider theme={themes[mode]}` from `createPlainBytesThemes()` and `useSystemTheme()`. `main.tsx` imports `tokens.css`, `fonts.css` and `components.css` and puts `pb pb-app` on `#root`.
- Replace `ResizablePane` and `TreePreviewSplit` with `<pb-split>`, the file tree's keyboard handling with `<pb-tree>`, `StatusBadge` and step pills with the `pb-status` and `pb-step` markup, Fluent `Spinner` with the hexagon, workspace dots with `cat-*` squares, the hljs block in `index.css` with the package's mapping, and the terminal theme with `xtermTheme()`.
- The Rust TUI can't install npm packages. `tokens` exports `ansi.json`, and a test in Whiphand compares its Rust palette constants against the installed package, so drift fails CI.

### Avalonia apps

- `dotnet add package PlainBytes.Ui.Avalonia`, then `<pb:PlainBytesTheme />` after `<FluentTheme />` in `App.axaml`.
- Delete a copied `tokens.avalonia.axaml`, after moving any edits of the app's own out of it.

## The marketplace plugin afterwards

The plugin keeps no copy of the guide. It reads everything from the package the project has installed, or from the latest release, so a Ui release needs no change in the marketplace.

- **Resolving the guide** (`skills/apply-style/scripts/ui.mjs`, Node built-ins only, located from `import.meta.url`):
  1. If the project has `@plainbytes/ui` in `node_modules`, use that version. If it declares the package but hasn't installed it, stop and say so.
  2. Otherwise ask npm for the latest version, and download it into the plugin's cache folder unless it is there already.
  3. If npm can't be reached, use the newest cached version and say that it may be old.
  4. Print the resolved folder, so the skills can read `rules/README.md`, `rules/apps.md` and `components/<Name>/README.md` from it.
- **No network, no cache:** the skill says so and stops.
- **`vendor.mjs`** copies from the resolved folder instead of `style/`. Targets: `blazor` and `web` (for projects without npm) copy the CSS; `assets` copies the logos. The `.plainbytes-style.json` lock records the package version along with the hashes, so `--check` also reports an outdated version.
- **`apply-style`:** web and React projects run `npm i @plainbytes/ui` (plus `@plainbytes/ui-fluent` for Fluent) and Avalonia projects run `dotnet add package PlainBytes.Ui.Avalonia`, instead of vendoring. The skill reads the rules from the resolved folder. New references: `fluent.md`, `tauri.md` and `tui.md`.
- **`style-review`:** checks the project's installed `@plainbytes/ui` version against the latest release, flags vendored copies in npm projects, and adds the app checks (status words, spinner shapes, hidden dividers, absolute paths in headers).
- **Removed from the marketplace:** `plugins/plainbytes-style/style/` and the style part of `scripts/generate.ts`. `AGENTS.md` and the validator stop mentioning the generated style files.
- **Version:** the plugin goes to `1.0.0`, because `style/` and the in-repo files go away.

## Catalogue site

`site/` is an Astro site that depends on `@plainbytes/ui` through the workspace, so it loads the package only through its public exports.

- **Pages:**
  - `/` lists the components by group.
  - `/components/<name>` shows the README and the preview.
  - `/tokens` shows the colour, type and size tokens with their usage notes and measured contrast.
  - `/rules` and `/rules/apps` show the brand book.
- **Previews** are static pages, `/previews/<name>/<theme>`, built from each `preview.html`. A component page shows them in two frames side by side (light and dark) and has a segmented width switch (1280, 720, 390). It has no theme toggle, so it follows the guide's own rule.
- **The site is styled with the components it shows:** `AppShell`, `PaneHeader`, `Tabs` and `pb-seg`.
- **Publishing:** `pages.yml` deploys it to GitHub Pages at https://plainbytes.github.io/PlainBytes.Ui/ for each published release, so it matches the package on npm. `site` and `base` come from environment variables. The header, sidebar and footer link back to the project page and changelog on https://plainbytes.github.io/ui/, and `plainbytes.yml` names the catalogue as the project's `site`, so the two sites link both ways.

The Design System artifact stays for now. Once the site is published it can link to the site, or be retired.

## The Design System artifact afterwards

After each release, `scripts/export-artifact.ts` writes the `project/` folder, and Claude Code publishes it to the existing artifact. The artifact type has a "synced from code" mode that makes the page read-only, so nobody edits it by hand. Previews load the released CSS and elements from jsDelivr, pinned to the release (`cdn.jsdelivr.net/npm/@plainbytes/ui@<version>/…`), so the artifact runs the shipped code and an update only changes the version in the export.

## Phases

1. **Decide.** Settle the open decisions above.
2. **Create the repo.** Apply the `repo-scaffold` and `ci-workflows` skills, set up npm workspaces on Node 24, and move `tokens.json`, the rules and the 23 components from the artifact. Add the build, contrast check, the catalogue site, Playwright tests against it and the CI workflow. Done when CI is green on the moved content.
3. **Elements.** Build `pb-split`, `pb-tree` and `pb-copy` with Vitest coverage, add the JSX typings, and update the SplitView, FileTree and InstallLine previews to use them.
4. **Fluent package.** Build `createPlainBytesThemes`, `useSystemTheme`, `xtermTheme` and the highlight.js mapping, with a test page that renders Fluent's own controls under both themes.
5. **First release.** Set up the npm organisation and trusted publishing, publish `0.1.0` of both npm packages, deploy the catalogue site to GitHub Pages, export the artifact from the release, and switch the artifact to synced.
6. **The site adopts it.** Install the package, delete the vendored files, and check the pages look the same.
7. **Whiphand adopts it.** Do this as separate pull requests: theme and fonts, then the split view and tree, then status, steppers and spinners, then the terminal and TUI palette, then fresh screenshots without frames.
8. **The marketplace follows.** Add `ui.mjs`, point `vendor.mjs` and both skills at the resolved package, remove `style/` and its generator, and release the plugin as `1.0.0`.
9. **Avalonia.** Build `PlainBytes.Ui.Avalonia` with the tokens, fonts and buttons, then the other components, and publish it from the shared release.

## Risks

- **Skills need network and npm on first use** in a project without the package installed. The cache covers later uses without a network, and the skill reports the cause plainly.
- **The latest release can change what a skill reads.** A project without the package gets the newest guide on each run. A project that installs the package keeps its own version until it updates.
- **Avalonia and the web drift apart.** Shared values come from `tokens.json`, and the parity check compares the gallery samples with the web previews in CI.
- **Fluent overrides drift when Fluent renames tokens.** A test in `ui-fluent` checks that every overridden key still exists in the installed Fluent version.
- **Light-DOM elements and React.** If React re-renders and replaces a handle element, listeners are lost. Elements delegate events from the host element, never bind to children, so this can't happen.
- **Visual regressions in Whiphand during adoption.** Each pull request carries before-and-after screenshots in both themes.

## What's left to the builder

The exact CSS file order, the typeahead timing in `pb-tree`, the Playwright screenshot thresholds, and the wording of the new skill references.
