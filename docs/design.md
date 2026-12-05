# PlainBytes.Ui: shared styles and components

Status: draft for review, 1 Dec 2026.

## Why

The style guide now exists in three places: the Design System artifact (where the app components were designed), `plugins/plainbytes-style/style/` in the marketplace (tokens, generated CSS and Avalonia files, copied into projects by `vendor.mjs`), and whatever each app copied. Every change means updating the artifact by hand and re-vendoring into each project.

PlainBytes.Ui is a separate repository that owns the tokens, the CSS components and the few components that need behaviour, and publishes them as versioned public npm packages on npmjs.com. Our apps (PlainBytes.Site in Astro, Whiphand in React and Fluent UI) install a version instead of copying files. The Design System artifact is generated from it, and the marketplace plugin's skills read the guide from a pinned release. Neither is a source any more.

## Goals

- One source of truth for tokens, component CSS, component docs and previews.
- Versioned public packages on npmjs.com that the site and Whiphand install and update with a version bump.
- Components that work in Astro (rendered at build time, no JavaScript needed to show them) and in React 19 with Fluent UI v9, from one implementation.
- The Design System artifact and the marketplace `style/` folder are generated from a release, never edited by hand.
- A component catalogue site, built from the same sources with Astro, that previews every component in both themes and at phone and desktop widths. It is tested in CI and published later.

## Non-goals

- A full React component library, or replacing Fluent UI in Whiphand. Fluent keeps dialogs, menus, fields and focus management; we theme it.
- Shadow-DOM web components. They need JavaScript to render, hide markup from Testing Library and break ARIA ID references.
- Avalonia and Blazor controls. They keep getting the generated `tokens.avalonia.axaml` and CSS, copied from the package by the marketplace plugin's `vendor.mjs`.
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
| The marketplace plugin keeps no copy of the guide: it pins a package version and integrity hash and reads the guide from that version | 1 Dec 2026 |
| The app guide as reviewed: calmer option B tokens, framed `SplitView`, one `PaneHeader`, square marks, hexagon and rhombi spinners, amber `signal-wait` | artifact review |

## Open decisions

None. Everything above is settled; the builder's remaining choices are listed at the end.

## Repository layout

```
PlainBytes.Ui/
  tokens.json                      # the one token source (moved from the marketplace)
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
  site/                            # catalogue site (Astro), consumes @plainbytes/ui via the workspace
  scripts/                         # build, contrast check, artifact export (Node 24, TS run directly)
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
| `@plainbytes/ui/tokens.json`, `tokens.avalonia.axaml` | raw and Avalonia outputs, for `vendor.mjs` in the marketplace plugin |
| `@plainbytes/ui/assets/*` | logo, favicon, project marks |
| `rules/`, `components/*/README.md` (files in the tarball, not exports) | the brand book and component guidelines, read by the marketplace skills |

No runtime dependencies.

### `@plainbytes/ui-fluent`

`createPlainBytesThemes()` returns `{ light, dark }` Fluent v9 themes: the brand ramp, plus the overrides from the Apps section (neutrals, strokes, palette colours to the `signal-*` tokens, radii from the `radius-*` scale, `shadow-overlay` on flyouts and dialogs and no other shadow, font families). It also exports `useSystemTheme()` (follows `prefers-color-scheme`), `xtermTheme(mode)` and the highlight.js class mapping. Peer dependencies: `react` 19 and `@fluentui/react-components` 9. It depends on `@plainbytes/ui` at the same version.

Both packages release together under one version.

## Elements (light DOM)

Each element enhances markup that is already on the page. It adds behaviour and never inserts or removes children, so React stays in charge of the DOM it renders and Astro output works before the script loads.

- **`<pb-split>`** wraps `.pb-pane--side`, `.pb-split__handle` and `.pb-pane--main`. Attributes: `orientation` (`horizontal` or `vertical`), `default-size`, `min`, `max`, `storage-key`. It writes the size to its own `--pb-split-size` custom property, which the CSS reads, so it never fights React over an inline `style`. It handles pointer drag, the keys from the SplitView README, double-click reset and `aria-valuenow`, and fires `pb-resize` with `{ size }`. Below 600px it does nothing; the app shows one pane at a time.
- **`<pb-tree>`** wraps a `role="tree"`. It handles roving focus, the arrow keys, Home and End, typeahead, Enter and Space, and fires `pb-select` and `pb-toggle` with the item's `data-id`. The app renders the rows and decides what is open and selected, so it stays the owner of the state.
- **`<pb-copy>`** wraps a button and a text target, copies the text and announces "Copied" through a live region. Used by InstallLine and "Copy path".

Spinners, status marks, tags, pane headers, steppers and the rest stay plain markup and CSS. Their READMEs give the markup, and React apps write small local components around it if they want props.

## Build

- `scripts/build.ts` concatenates the component CSS in a fixed order into `components.css`, generates `tokens.css`, `tokens.ts`, the Avalonia dictionary and the ANSI and brand-ramp exports from `tokens.json` (the marketplace's existing generator moves here), and compiles the element and Fluent TypeScript with `tsc` to ES modules with `.d.ts`. No bundler.
- `scripts/contrast.ts` checks every text pair the token usage notes promise (4.5:1) and every control edge (3:1), in both themes. CI fails on a miss.
- `scripts/export-artifact.ts` writes the artifact's `project/` folder from a build: rules, tokens, component READMEs and previews, with the built CSS as `components/bundle.css` and the assets.

## Tests

- `node --test` for the generators and the contrast check.
- Vitest with jsdom for element behaviour: keyboard paths, events, ARIA attributes, size clamping and storage.
- Playwright with headless Chromium against the built catalogue site: every component's preview in light and dark at 1280px and 390px, compared with committed screenshots, and axe on every catalogue page.
- A consumer smoke test: a tiny Astro page and a tiny React and Fluent page install the packed tarballs (`npm pack`) and build.

## Versioning and release

- Semver for the packages, using the marketplace's style rules: a changed token value or rule is minor; a removed token, a renamed class or a changed element attribute is major.
- `CHANGELOG.md` with a `## <version>` section per release. Tags are `v<version>`.
- `release.yml` on a tag, from the `ci-workflows` npm template: build, run every test, check the tag matches both `package.json` files, publish both packages with trusted publishing and `--provenance` from an `npm` environment, and create a GitHub release with the changelog section. Actions are pinned to full SHAs with minimal permissions.
- Owner setup: create the `@plainbytes` organisation on npmjs.com, and add this repo and `release.yml` as the trusted publisher for both packages.
- `security.yml` from the `ci-workflows` template.

## Consuming the packages

Consumers install from the public registry with no token or `.npmrc`. Dependabot keeps the version current in each consumer.

### PlainBytes.Site (Astro)

- `npm i @plainbytes/ui`. The base layout imports `tokens.css`, `fonts.css` and `components.css`, and loads `elements` in one `<script>` for `pb-copy`.
- Remove the vendored copies and the Google Fonts link.

### Whiphand (React, Fluent, Tauri)

- `npm i @plainbytes/ui @plainbytes/ui-fluent` in `apps/desktop`.
- `App.tsx`: `FluentProvider theme={themes[mode]}` from `createPlainBytesThemes()` and `useSystemTheme()`. `main.tsx` imports `tokens.css`, `fonts.css` and `components.css` and puts `pb pb-app` on `#root`.
- Replace `ResizablePane` and `TreePreviewSplit` with `<pb-split>`, the file tree's keyboard handling with `<pb-tree>`, `StatusBadge` and step pills with the `pb-status` and `pb-step` markup, Fluent `Spinner` with the hexagon, workspace dots with `cat-*` squares, the hljs block in `index.css` with the package's mapping, and the terminal theme with `xtermTheme()`.
- The Rust TUI can't install npm packages. `tokens` exports `ansi.json`, and a test in Whiphand compares its Rust palette constants against the installed package, so drift fails CI.

## The marketplace plugin afterwards

The plugin keeps no copy of the guide. It pins one release and reads everything from it.

- **The pin.** `plugins/plainbytes-style/plugin.yml` gains `ui: { package: "@plainbytes/ui", version: "1.2.0", integrity: "sha512-…" }`. The generator writes it into the generated manifests so the skills can read it at run time.
- **Resolving the guide** (`skills/apply-style/scripts/ui.mjs`, Node built-ins only, located from `import.meta.url`):
  1. If the project has `node_modules/@plainbytes/ui` at the pinned version, use it.
  2. Otherwise use the plugin's cache folder for that version, if present.
  3. Otherwise run `npm pack @plainbytes/ui@<version> --json` into the cache, check the tarball's integrity against the pin, and unpack it with the system `tar`. If the hash doesn't match, delete the tarball and stop.
  4. Print the resolved folder, so the skills can read `rules/README.md`, `rules/apps.md` and `components/<Name>/README.md` from it.
- **No network, no cache:** the skill says so and stops. It never falls back to a different version.
- **`vendor.mjs`** copies from the resolved folder instead of `style/`. Targets: `blazor` and `web` (for projects without npm) copy the CSS; `avalonia` copies the AXAML; `assets` copies the logos. The `.plainbytes-style.json` lock records the package version along with the hashes, so `--check` also reports an outdated version.
- **`apply-style`:** web and React projects run `npm i @plainbytes/ui` (plus `@plainbytes/ui-fluent` for Fluent) at the pinned version instead of vendoring. The skill reads the rules from the resolved folder. New references: `fluent.md`, `tauri.md` and `tui.md`.
- **`style-review`:** checks the project's installed `@plainbytes/ui` version against the pin, flags vendored copies in npm projects, and adds the app checks (status words, spinner shapes, hidden dividers, absolute paths in headers).
- **Removed from the marketplace:** `plugins/plainbytes-style/style/` and the style part of `scripts/generate.ts`. `AGENTS.md` and the validator stop mentioning the generated style files.
- **Updating the pin:** after each Ui release, a workflow in PlainBytes.Ui opens a pull request on the marketplace that bumps the pin and the integrity, bumps the plugin version (minor or major, matching the Ui release) and adds the changelog line. The marketplace CI checks that the pinned version exists on npm and that its integrity matches.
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
5. **First release.** Set up the npm organisation and trusted publishing, publish `0.1.0` of both packages, deploy the catalogue site to GitHub Pages, export the artifact from the release, and switch the artifact to synced.
6. **The site adopts it.** Install the package, delete the vendored files, and check the pages look the same.
7. **Whiphand adopts it.** Do this as separate pull requests: theme and fonts, then the split view and tree, then status, steppers and spinners, then the terminal and TUI palette, then fresh screenshots without frames.
8. **The marketplace follows.** Add the pin and `ui.mjs`, point `vendor.mjs` and both skills at the resolved package, remove `style/` and its generator, add the pin-bump workflow in PlainBytes.Ui, and release the plugin as `1.0.0`.

## Risks

- **Skills need network and npm on first use** in a project without the package installed. The cache makes later uses offline, and the skill reports the cause plainly.

- **Fluent overrides drift when Fluent renames tokens.** A test in `ui-fluent` checks that every overridden key still exists in the installed Fluent version.
- **Light-DOM elements and React.** If React re-renders and replaces a handle element, listeners are lost. Elements delegate events from the host element, never bind to children, so this can't happen.
- **Visual regressions in Whiphand during adoption.** Each pull request carries before-and-after screenshots in both themes.

## What's left to the builder

The exact CSS file order, the typeahead timing in `pb-tree`, the Playwright screenshot thresholds, and the wording of the new skill references.
