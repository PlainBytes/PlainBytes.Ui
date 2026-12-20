# Working in PlainBytes.Ui

This repo owns the PlainBytes design tokens, rules and components, and publishes them as `@plainbytes/ui` on npm. `PlainBytes.Ui.Avalonia` brings them to Avalonia, and the same release publishes it on NuGet at the same version. The design is in [docs/design.md](docs/design.md).

## Layout

- `tokens.json` is the one source for tokens and for the component values that the CSS and the Avalonia themes share.
- `rules/` holds the brand book (`README.md`) and the app rules (`apps.md`).
- `components/<Name>/` holds a component's `README.md` (guidelines), `preview.html` (live preview) and `<kebab-name>.css`. `components/order.json` fixes the order the stylesheets are joined in; `styles/` holds the shared base rules it also lists.
- `assets/` holds logos and project marks.
- `packages/ui/` is the published package. Its `README.md` is the npm page and is edited by hand. `site/` is the catalogue site. `components/parity.json` says where each component stands on the web and Avalonia. `scripts/` holds the build, the contrast check, the parity check (`parity.ts` and `parity/`), the check of the packed packages (`check-packages.ts`) and their tests (Node 24, TypeScript run directly by node).
- `avalonia/` is the .NET side. `PlainBytes.Ui.Avalonia/` is the NuGet package: hand-written themes in `Base/` and `Components/`, where a test rejects any value that doesn't come from a token, and a `README.md` that is the nuget.org page. `PlainBytes.Ui.Avalonia.Gallery/` is the sample app, with a sample for each matched `preview.html`, on the page of its group in `SampleGroup.cs`. `PlainBytes.Ui.Avalonia.Parity/` measures the samples for the parity check. `PlainBytes.Ui.Avalonia.Tests/` holds the tests, and `consumer/` is an app that uses the packed package.

## Generated files: never edit by hand

`npm run build` writes these, and `npm run check` fails when they're stale:

- `packages/ui/dist/**`
- the copies under `packages/ui/{rules,components,assets,fonts}`
- `packages/ui/LICENSE`, copied from `LICENSE`
- `avalonia/PlainBytes.Ui.Avalonia/Generated/**`: the tokens, and the version from `packages/ui/package.json`

## Before every commit

```sh
npm test && npm run build && npm run check && npm run typecheck && npm run test:site
```

After a change to `avalonia/`, `tokens.json`, a component's CSS or `preview.html`, `components/parity.json` or the version, also run the .NET check after `npm run build`. It needs the .NET 10 SDK:

```sh
dotnet build avalonia/PlainBytes.Ui.slnx -c Release &&
dotnet test avalonia/PlainBytes.Ui.slnx -c Release --no-build &&
dotnet pack avalonia/PlainBytes.Ui.Avalonia -o avalonia/artifacts &&
dotnet run --project avalonia/consumer &&
node scripts/parity.ts
```

After a change to the parity check itself, also run `node scripts/parity.ts --self-check`.

## Web and Avalonia parity

A new component, variant or state lands on both sides in one pull request. If it can't, give it an entry in `components/parity.json` with a reason that the person you work for has approved. Never write that approval yourself.

To add a component to Avalonia:

1. Write its theme in `avalonia/PlainBytes.Ui.Avalonia/Components/`, and add a `StyleInclude` for it to `PlainBytesTheme.axaml`. Without that line the theme isn't used. Other branches add their line there too, so keep them all when you merge.
2. Add `Samples/<Name>.axaml` to the gallery. Show what `preview.html` shows, in the same order, and give every part to compare an `x:Name`. Add the component to its group in `SampleGroup.cs`, which puts it on a page of the gallery. A test fails when the group differs from the one in `preview.html`.
3. In `components/parity.json`, set the entry to `"status": "matched"` and `"items"` to a CSS selector that finds the same parts in the preview. Add `"theme"` when the theme file has another name.
4. Run `node scripts/parity.ts` after `npm run build`, and look at the images in `avalonia/artifacts/parity/index.html`.

The check pairs the items by order. It compares sizes, spacing, colours, borders, corners, shadows, text, icon bounds, what is hidden behind an opaque box, and the accessible names that the web sets, in light and dark. Every item is also compared at hover, and what Tab stops at in pressed and keyboard focus too.

- It allows less than 1px in sizes, spacing and text baselines, and 2 of 255 in a colour channel. Font sizes, corners, border widths and shadows must be equal. Weight 650 on the web may be 650 or 700 on Avalonia.
- A line height belongs on a component's own text, through `LineHeights.Scaled`. Set on a control, it reaches what an app puts in and cuts larger text.
- A nested tree row is compared without its children, and its place is the one in the whole tree.
- A shadow that its own control or a parent cuts off fails. Real popup and dialog windows are not covered, because the check only sees what is in the page, so open those from the gallery.
- When the sides differ for a real reason, add the difference to the entry's `accepted` list with both values and an approved reason. Never loosen a tolerance. The check fails when an accepted difference no longer occurs.
- `npm test` fails for a component without an entry, and for a variant or state that the CSS or a theme has and nothing shows. One that can't be shown goes in `notShown` under the name in the message, with an approved reason.
- A control that draws itself, or a gradient, can't be measured on Avalonia. Set `gallery:Parity.IsDrawing="True"` on it in the sample, and it is compared by its bounds and colour: its `Foreground` has to be one of the colours on the web.

How to match parts that only the CSS draws:

- **Chevron or tick made of borders:** a turned `Border` with the same edges, or a `Path`. Both are compared by the bounds of what they paint, so don't use a `PathIcon`, which counts as its whole box.
- **SVG:** a `PathIcon` for one colour. Our web icons are strokes, and a `PathIcon` only fills its data, so a copied stroke draws nothing or a filled shape: turn it into an outline, or use a `Path` control with a `Stroke`. Put `M0 0M24 24` in front of the data. That is the frame of the 24px grid; without it the icon is stretched. The check fails for each of these. Use a `Panel` or `Viewbox` of `Path` controls for several. They are compared by the bounds of the whole icon, the part of it that is drawn, and its colours.
- **Form controls:** put the label, the control and its hint or error in a `StackPanel` with the class `field`, and radio buttons in one with the class `radios`. A radio group counts as one Tab stop on both sides.
- **Slider:** the whole track is one box and the filled part is a second box over it, which ends at the middle of the thumb. The check presses the thumb, so nothing moves.
- **Progress bar:** the track and the filled part are two boxes.
- **Spinner:** the check asks for reduced motion on both sides, so both stand still. Mark the Avalonia control as a drawing, because the check can't see what it paints. For one inside a template, use a style with `/template/` in the sample.
- **Focus ring round one part only**, such as the box of a checkbox: set `FocusAdorner` to `{x:Null}` on the control, and put a `Border` for the ring in the template, shown at `:focus-visible`. Its margin and corners have to match the outline on the web: the offset and the width outside the part, and the part's radius plus both. A control with the ring round all of it needs nothing, but must not clip.
- **List or tree:** Tab stops at one row, the selected one, or else the first. In the sample, set `IsSelected` on the row that has `tabindex="0"` in the preview. Avalonia's `ListBox` and `TreeView` do the rest, so a row needs no setting of its own. Only that row is compared pressed and at focus; every row that is an item is compared at hover.
- **Menu:** use `MenuItem` controls in a `Menu` or a `MenuFlyoutPresenter`, for elements with `role="menuitem"`. The arrow keys move in a menu on Avalonia, so its rows don't count as keyboard stops on either side. Each row is compared at hover, pressed and focus all the same, and the focus look has to be set at `:focus-visible`.
- **Open tooltip:** put a `ToolTip` in a `Panel` with its button and move it there with margins, as `Samples/Tooltip.axaml` does. In a `Popup` it wouldn't scroll with the page of the gallery. `ToolTip.IsOpen` in a sample does nothing, because the window isn't shown yet. A tooltip that waits before it opens stays closed while the check hovers.

## Releasing

One GitHub release publishes `@plainbytes/ui` to npm and `PlainBytes.Ui.Avalonia` to NuGet, at the same version.

1. Bump `version` in `packages/ui/package.json`, add a `## <version>` section to `CHANGELOG.md` and run `npm run build`, which gives the NuGet package the same version. Merge to main.
2. Publish a GitHub release tagged `v<version>`. `release.yml` runs the whole CI for the tag, then publishes the two packages that CI packed and tested. When the `npm` or `nuget` environment asks for approval, its job waits for it. `pages.yml` deploys the catalogue and `notify-site.yml` refreshes the project on plainbytes.github.io.
3. Check that the version is on both npmjs.com and nuget.org.

CI stops the release before anything is published when a package version differs from the tag, when the changelog section is missing, or when the version is a pre-release such as `1.2.0-beta.1`, which npm would refuse after NuGet has taken it.

The two packages are published by separate jobs, so one can fail while the other is out. Fix the setting of the registry that failed and choose "Re-run failed jobs" on the run, within 30 days. A version that is already out is skipped. A re-run uses the tagged commit, so a mistake in the code or in a workflow needs a new version. A published version can't be replaced.

There are no API keys. Both registries trust `release.yml` and its environment, so don't rename the file, `npm` or `nuget`. The header of `release.yml` lists the setup on each side.

## Rules

- **Versions:** semver. A changed token value or rule is minor; a removed token, a renamed class or a changed element attribute is major. Every release adds a `## <version>` section to `CHANGELOG.md`.
- **Order matters:** later rules in `components.css` override earlier ones. Add a component's stylesheet to `components/order.json` where its cascade needs it, and keep the order test green.
- **Contrast:** every colour pair a token's usage note promises is checked by `npm run contrast`. Change a value only if the check still passes.
- **Copy:** sentence case, no emoji, no exclamation marks. Write dates as `26 Nov 2026` and versions exactly as tagged.
- **Workflows:** pin every action to a full commit SHA with a `# vX.Y.Z` comment, and use minimal `permissions`.
