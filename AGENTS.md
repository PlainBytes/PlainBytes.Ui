# Working in PlainBytes.Ui

This repo owns the PlainBytes design tokens, rules and components, and publishes them as `@plainbytes/ui` on npm. `PlainBytes.Ui.Avalonia` brings them to Avalonia; publishing it to NuGet is planned. The design is in [docs/design.md](docs/design.md).

## Layout

- `tokens.json` is the one source for tokens and for the component values that the CSS and the Avalonia themes share.
- `rules/` holds the brand book (`README.md`) and the app rules (`apps.md`).
- `components/<Name>/` holds a component's `README.md` (guidelines), `preview.html` (live preview) and `<kebab-name>.css`. `components/order.json` fixes the order the stylesheets are joined in; `styles/` holds the shared base rules it also lists.
- `assets/` holds logos and project marks.
- `packages/ui/` is the published package. Its `README.md` is the npm page and is edited by hand. `site/` is the catalogue site. `components/parity.json` says where each component stands on the web and Avalonia. `scripts/` holds the build, the contrast check, the parity check (`parity.ts` and `parity/`) and their tests (Node 24, TypeScript run directly by node).
- `avalonia/` is the .NET side. `PlainBytes.Ui.Avalonia/` is the NuGet package: hand-written themes in `Base/` and `Components/`, where a test rejects any value that doesn't come from a token, and a `README.md` that is the nuget.org page. `PlainBytes.Ui.Avalonia.Gallery/` is the sample app, with a sample for each matched `preview.html`. `PlainBytes.Ui.Avalonia.Parity/` measures the samples for the parity check. `PlainBytes.Ui.Avalonia.Tests/` holds the tests, and `consumer/` is an app that uses the packed package.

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

1. Write its theme in `avalonia/PlainBytes.Ui.Avalonia/Components/`.
2. Add `Samples/<Name>.axaml` to the gallery. Show what `preview.html` shows, in the same order, and give every part to compare an `x:Name`. The gallery lists the file by itself.
3. In `components/parity.json`, set the entry to `"status": "matched"` and `"items"` to a CSS selector that finds the same parts in the preview. Add `"theme"` when the theme file has another name.
4. Run `node scripts/parity.ts` after `npm run build`, and look at the images in `avalonia/artifacts/parity/index.html`.

The check pairs the items by order. It compares sizes, spacing, colours, borders, corners, shadows, text, icon bounds and the accessible names that the web sets, in light and dark. Items that can take focus are also compared at hover, pressed and keyboard focus.

- It allows less than 1px in sizes, spacing and text baselines, and 2 of 255 in a colour channel. Font sizes, corners, border widths and shadows must be equal. Weight 650 on the web may be 700 on Avalonia.
- When the sides differ for a real reason, add the difference to the entry's `accepted` list with both values and an approved reason. Never loosen a tolerance. The check fails when an accepted difference no longer occurs.
- A variant or state that the preview has but one side can't show goes in `notShown`, with a reason.
- A control that draws itself, or a gradient, can't be measured on Avalonia. Set `gallery:Parity.IsDrawing="True"` on it in the sample, and it is compared by its bounds and colour: its `Foreground` has to be one of the colours on the web.

How to match parts that only the CSS draws:

- **Chevron or tick made of borders:** a turned `Border` with the same edges, or a `Path`. Both are compared by the bounds of what they paint, so don't use a `PathIcon`, which counts as its whole box.
- **SVG:** a `PathIcon` for one colour, or a `Panel` or `Viewbox` of `Path` controls for several. They are compared by the bounds of the whole icon and its colours.
- **Slider:** the whole track is one box and the filled part is a second box over it, which ends at the middle of the thumb. The check presses the thumb, so nothing moves.
- **Progress bar:** the track and the filled part are two boxes.
- **Spinner:** the web shows its still look for reduced motion. Mark the Avalonia control as a drawing, so its moment doesn't matter.
- **Open tooltip:** put a `ToolTip` in a `Popup` with `IsOpen="True"`. `ToolTip.IsOpen` in a sample does nothing, because the window isn't shown yet. A tooltip that waits before it opens stays closed while the check hovers.

## Releasing

1. Bump `version` in `packages/ui/package.json` and add a `## <version>` section to `CHANGELOG.md`. Merge to main.
2. Publish a GitHub release tagged `v<version>`. `release.yml` publishes `@plainbytes/ui` to npm, `pages.yml` deploys the catalogue and `notify-site.yml` refreshes the project on plainbytes.github.io.

## Rules

- **Versions:** semver. A changed token value or rule is minor; a removed token, a renamed class or a changed element attribute is major. Every release adds a `## <version>` section to `CHANGELOG.md`.
- **Order matters:** later rules in `components.css` override earlier ones. Add a component's stylesheet to `components/order.json` where its cascade needs it, and keep the order test green.
- **Contrast:** every colour pair a token's usage note promises is checked by `npm run contrast`. Change a value only if the check still passes.
- **Copy:** sentence case, no emoji, no exclamation marks. Write dates as `26 Nov 2026` and versions exactly as tagged.
- **Workflows:** pin every action to a full commit SHA with a `# vX.Y.Z` comment, and use minimal `permissions`.
