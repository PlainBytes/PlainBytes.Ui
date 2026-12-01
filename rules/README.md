## Principles

1. **Plain over clever.** Every element carries information: a version, a date, a link, a command. No decorative illustrations, stock imagery or filler stats.
2. **Angled, never rounded.** Corners are square or cut at the logo's 30° (`angle-edge`). `radius-0` is the default. Rounded corners, pills and circles are off-brand.
3. **Flat colour, one gradient.** The indigo-to-magenta gradient lives **only inside the logo mark**. UI uses flat `indigo` and, sparingly, `magenta`. No gradients elsewhere.
4. **Real data, not decoration.** Real version numbers, release dates and install commands, set in `version` and `code` mono type.
5. **Hairlines, not shadows.** Separate things with a 1px `line` rule or with space. No drop shadows, no glow, no glass.

## Voice

- Short declarative sentences, concrete nouns, the verb first on buttons ("Read the docs", "View on GitHub").
- Say what a thing does: "a mediator with no runtime reflection", not "a blazing-fast, next-gen mediator".
- Sentence case everywhere: headings, buttons, nav. Never tracked capitals; no eyebrows above headings.
- "We" for PlainBytes, "you" for the reader. No emoji. No exclamation marks.
- Project names are written as the product names itself, minus the `PlainBytes.` prefix in display: **Whiphand**, **Mediation**, **System.Extensions**. A command or package keeps its own spelling in code: `whiphand`, `PlainBytes.Mediation.Mediator`. The repo slug (`whip-hand`) appears only in URLs.
- Dates as `26 Nov 2026`. Versions exactly as tagged (`v0.11.0`, `1.2.0`).

## Colour

- Ground is `surface` (pure white / near-black). Text is `ink`; secondary text `ink-muted`.
- `indigo` is the working colour: links, the one primary button, focus ring, the active nav underline, card edge on hover. Text on an `indigo` fill is `on-indigo`.
- `magenta` is the sharp accent. Use it for **one** thing per screen: the "Latest" release marker, or the single newest item. Never as a background band, never as body text.
- `logo-indigo` and `logo-magenta` are the logo's gradient stops (`#5039f2` → `#bd00ad`, top-left to bottom-right). Use them only to draw the mark.
- `signal-ok`, `signal-fail` and `signal-wait` only for state, and always with the word: "passing", "failed", "waiting on you". `signal-wait` (amber) means a person must act; unlike `magenta` it may repeat down a list. Each has a `-tint` ground for bars and chips.
- Code, diffs and terminals use their own `code-*`, `diff-*` and `ansi-*` tokens; identity marks (workspaces, chart series) use `cat-1` to `cat-8`. None of them is for UI chrome.
- `brand-10` to `brand-160` exist only to theme Fluent UI. App code names `indigo`, never a ramp step.
- `surface-sunken` holds code, install lines and version chips. `line` draws hairlines and the edges of containers (cards, step tiles, menus, dialogs); `line-strong` is only for controls: inputs, checkboxes and secondary buttons.
- Dark theme is the same design at night. `indigo` and `magenta` lighten (`#8c7dff`, `#f25ce4`) and their `on-` text turns dark. Every text pair in both themes clears 4.5:1; control borders clear 3:1.

## Type

- **Archivo** (Google Fonts, 400–700) for everything you read: `display` for the landing title only, `title` for project pages, `heading` / `subheading` for sections, `body` for prose (16px, max 70 characters a line), `body-small` for meta, `label` for nav and table heads.
- **JetBrains Mono** (400, 500) for `code` blocks, install lines and every `version` number. Never for headings or labels.
- Headings are tight (`-0.02em`), heavy (650–700) and one colour. No coloured or italic words inside a heading.

## Shape and the 30° rule

- A **chamfer** cuts a corner at 30° from horizontal: run = `chamfer-s` / `chamfer-m` / `chamfer-l`, drop = run × `slope` (0.577). Build it with `clip-path: polygon(…)`, as the classes in `components.css` do.
- Buttons are plain rectangles with square corners, no chamfer. Version chips: `chamfer-s`, top-left and bottom-right. Cards and code blocks: `chamfer-m`, top-right only. The hero panel and full-width bands: `chamfer-l`, one corner.
- The **rhombus glyph** (one logo layer, 12×7) is the only bullet-like mark: language indicator, "Latest" marker. Bulleted lists in prose keep plain bullets.
- A bordered chamfered shape gets its edge from a 1px `line` wrapper (see `pb-card`), because CSS borders don't follow a clip-path.

## Space and layout

- 4px base. Card padding `space-6`; grid gutters `space-6`; between sections `space-16` on desktop, `space-12` on phone.
- Content column max 1120px; docs prose max 70 characters. Side gutter at least `space-4` on phones.
- Landing grid: project cards in `repeat(auto-fit, minmax(280px, 1fr))`, all cards equal height.
- Left-aligned. Nothing centred except a lone button in an empty state.

## Imagery and iconography

- The **PlainBytes mark** (`assets/logos/plain-bytes-logo.png`) sits in the header at 30px and on project cards without their own mark at 40px. Give it clear space of half its width. Never recolour, outline, rotate or put it on a coloured fill other than `surface`.
- Project marks follow the same recipe: gradient hexagon outline with a gradient glyph inside (see `assets/marks/system-extensions.png`). A project without one uses the PlainBytes mark.
- Project marks so far: System.Extensions and Whiphand (`assets/marks/whiphand.png`). The app icon is the mark on transparent padding of an eighth of its width.
- Screenshots (Whiphand ships light and dark ones) show at their real proportions, with a `line` hairline edge, swapped to match the theme. No device frames, window chrome, tilt or shadow, terminal screenshots included.
- No icon font. On sites, text links carry the meaning; where an icon is unavoidable (copy, external link), use a 16px single-stroke SVG in `currentColor`.
- Apps may use icons: Fluent System Icons, Regular weight, 16 or 20px, `currentColor`. Every icon-only button has a label and a tooltip. See Apps.

## States

- Focus: 2px solid `indigo` outline, 2px offset (`focus-width`), on every interactive element in both themes.
- Hover: links underline; primary button fills `ink`; card edge turns `indigo`. No movement, no scale.
- Motion: none beyond colour transitions under 150ms; off under `prefers-reduced-motion`. One exception in apps: the two `Spinner`s, for work in progress.

## Components

- **Site**: `SiteHeader`, `Button`, `ProjectCard`, `VersionChip`, `InstallLine` and `ReleaseEntry` cover the site: landing grid, project overview, docs and changelog.
- **Apps**: `AppShell`, `SplitView`, `PaneHeader`, `FileTree`, `Tabs`, `Stepper`, `DataTable`, `AppButton`, `IconButton`, `Menu`, `Field`, `StatusBadge`, `Tag`, `Spinner`, `MessageBar`, `Dialog`, `EmptyState`, `CodeView`, `DiffView` and `Terminal` cover desktop and web apps. `AppExample` puts them together as Whiphand's run view.

Their classes are in `components.css` (`@plainbytes/ui/components.css`); each folder's README says what to pass in. The rules for apps, terminal UIs and Fluent UI are in `apps.md`, next to this file.
