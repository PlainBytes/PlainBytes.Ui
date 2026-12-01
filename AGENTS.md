# Working in PlainBytes.Ui

This repo owns the PlainBytes design tokens, rules and components, and publishes them as `@plainbytes/ui`. The design is in [docs/design.md](docs/design.md).

## Layout

- `tokens.json` is the one token source.
- `rules/` holds the brand book (`README.md`) and the app rules (`apps.md`).
- `components/<Name>/` holds a component's `README.md` (guidelines), `preview.html` (live preview) and `<kebab-name>.css`. `components/order.json` fixes the order the stylesheets are joined in; `styles/` holds the shared base rules it also lists.
- `assets/` holds logos and project marks.
- `packages/ui/` is the published package. Its `README.md` is the npm page and is edited by hand. `site/` is the catalogue site. `scripts/` holds the build, the contrast check and their tests (Node 24, TypeScript run directly by node).

## Generated files: never edit by hand

`npm run build` writes these, and `npm run check` fails when they're stale:

- `packages/ui/dist/**`
- the copies under `packages/ui/{rules,components,assets,fonts}`
- `packages/ui/LICENSE`, copied from `LICENSE`

## Before every commit

```sh
npm test && npm run build && npm run check && npm run typecheck && npm run test:site
```

## Releasing

1. Bump `version` in `packages/ui/package.json` and add a `## <version>` section to `CHANGELOG.md`. Merge to main.
2. Publish a GitHub release tagged `v<version>`. `release.yml` publishes `@plainbytes/ui` to npm, `pages.yml` deploys the catalogue and `notify-site.yml` refreshes the project on plainbytes.github.io.

## Rules

- **Versions:** semver. A changed token value or rule is minor; a removed token, a renamed class or a changed element attribute is major. Every release adds a `## <version>` section to `CHANGELOG.md`.
- **Order matters:** later rules in `components.css` override earlier ones. Add a component's stylesheet to `components/order.json` where its cascade needs it, and keep the order test green.
- **Contrast:** every colour pair a token's usage note promises is checked by `npm run contrast`. Change a value only if the check still passes.
- **Copy:** sentence case, no emoji, no exclamation marks. Write dates as `26 Nov 2026` and versions exactly as tagged.
- **Workflows:** pin every action to a full commit SHA with a `# vX.Y.Z` comment, and use minimal `permissions`.
