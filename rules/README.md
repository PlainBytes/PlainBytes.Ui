## Principles

1. **Plain over clever.** Every element carries information: a version, a date, a link, a command. No decorative illustrations, stock imagery or filler stats.
2. **Soft corners, one angle.** Corners take a small radius from one scale (`radius-xs` 2px to `radius-l` 8px). Pills and circles are off-brand. The logo's 30° (`angle-edge`) is the signature: it lives in the mark, the spinners, the rhombus glyph and, on the site only, a few chamfered corners.
3. **Flat colour, one gradient.** The indigo-to-magenta gradient lives **only inside the logo mark**. UI uses flat `indigo` and, sparingly, `magenta`. No gradients elsewhere.
4. **Real data, not decoration.** Real version numbers, release dates and install commands, set in `version` and `code` mono type.
5. **Hairlines, not shadows.** Separate things with a 1px `line` rule or with space. Only things that float (menus, dialogs, popovers, tooltips) get `shadow-overlay`. No glow, no glass.

## Voice

- Short declarative sentences, concrete nouns, the verb first on buttons ("Read the docs", "View on GitHub").
- Say what a thing does: "a mediator with no runtime reflection", not "a blazing-fast, next-gen mediator".
- Sentence case everywhere: headings, buttons, nav. Never tracked capitals; no eyebrows above headings.
- "We" for PlainBytes, "you" for the reader. No emoji. No exclamation marks.
- Project names are written as the product names itself, minus the `PlainBytes.` prefix in display: **Whiphand**, **Mediation**, **System.Extensions**. A command or package keeps its own spelling in code: `whiphand`, `PlainBytes.Mediation.Mediator`. The repo slug (`whip-hand`) appears only in URLs.
- Dates as `26 Nov 2026`. Versions exactly as tagged (`v0.11.0`, `1.2.0`).

## Colour

- Ground is `surface`: plain white by day, a neutral dark grey by night. The greys carry no tint, so the light and dark themes read as white and black and `indigo` is the only colour in the chrome. Text is `ink`; secondary text `ink-muted`.
- Apps add `surface-raised` for things that float, `surface-hover` for hovered rows and buttons, and `surface-selected` for selected rows and nav items.
- `indigo` is the working colour: links, the one primary button, focus ring, the active nav underline, card edge on hover. Text on an `indigo` fill is `on-indigo`.
- `magenta` is the sharp accent. Use it for **one** thing per screen: the "Latest" release marker, or the single newest item. Never as a background band, never as body text.
- `logo-indigo` and `logo-magenta` are the logo's gradient stops (`#5039f2` → `#bd00ad`, top-left to bottom-right). Use them only to draw the mark.
- `signal-ok`, `signal-fail` and `signal-wait` only for state, and always with the word: "passing", "failed", "waiting on you". `signal-wait` (amber) means a person must act; unlike `magenta` it may repeat down a list. Each has a `-tint` ground for bars and chips.
- Code, diffs and terminals use their own `code-*`, `diff-*` and `ansi-*` tokens; identity marks (workspaces, chart series) use `cat-1` to `cat-8`. None of them is for UI chrome.
- `brand-10` to `brand-160` exist only to theme Fluent UI. App code names `indigo`, never a ramp step.
- `surface-sunken` holds code, install lines and version chips. `line` draws hairlines and the edges of containers (cards, step tiles, menus, dialogs), and fills the progress bar's track; `line-strong` is only for controls: the edges of inputs, checkboxes, radios and secondary buttons, and the slider's track.
- Dark theme is the same design at night. `indigo` and `magenta` lighten (`#9b95f7`, `#e27ad6`) and their `on-` text turns dark. `surface-raised` is lighter than `surface`, so layers lift without a glow. Every text pair in both themes clears 4.5:1; control borders clear 3:1.

## Type

- **Archivo** (Google Fonts, 400–700) for everything you read: `display` for the landing title only, `title` for project pages, `heading` / `subheading` for sections, `body` for prose (16px, max 70 characters a line), `body-small` for meta, `label` for nav and table heads.
- **JetBrains Mono** (400, 500) for `code` blocks, install lines and every `version` number. Never for headings or labels.
- Headings are tight (`-0.02em`), heavy (650–700) and one colour. No coloured or italic words inside a heading.

## Shape

- Corners come from one scale: `radius-xs` (2px) for status marks, swatches, checkboxes, the radio mark, the slider thumb, progress bars and inline code; `radius-s` (4px) for inputs, radio boxes, tags, chips and tooltips; `radius-m` (6px) for buttons, menu items, message bars, cards, code blocks and install lines; `radius-l` (8px) for dialogs, menus, popovers and frames. Edges that meet the window or another pane (app chrome, the sidebar, pane bodies, table cells) stay `radius-0`.
- Never a pill or a circle: a radius is at most a quarter of the shorter side.

### The 30° rule

- A **chamfer** is the site's signature and never appears in apps. It cuts a corner at 30° from horizontal: run = `chamfer-s` / `chamfer-m` / `chamfer-l`, drop = run × `slope` (0.577). Build it with `clip-path: polygon(…)`, as the classes in `components.css` do.
- Project cards: `chamfer-m`, top-right only. The hero panel and full-width bands: `chamfer-l`, one corner. Everything else, buttons, version chips, code blocks and install lines included, uses the radius scale.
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
- Project marks so far: System.Extensions, Whiphand (`assets/marks/whiphand.png`) and PlainBytes.Ui (`assets/marks/plainbytes-ui/`). The app icon is the mark on transparent padding of an eighth of its width.
- Screenshots (Whiphand ships light and dark ones) show at their real proportions, with a `line` hairline edge, swapped to match the theme. No device frames, window chrome, tilt or shadow, terminal screenshots included.
- No icon font. On sites, text links carry the meaning; where an icon is unavoidable (copy, external link), use a 16px single-stroke SVG in `currentColor`.
- Apps may use icons: Fluent System Icons, Regular weight, 16 or 20px, `currentColor`. Every icon-only button has a label and a tooltip. See Apps.

## States

- Focus: 2px solid `indigo` outline (`focus-width`), 2px offset (`focus-offset`), on every interactive element in both themes.
- Hover: links underline; the primary button darkens a step; secondary, ghost and icon buttons and rows take `surface-hover`; card edge turns `indigo`. No movement, no scale.
- Motion: none beyond colour transitions under 150ms; off under `prefers-reduced-motion`. One exception in apps: the two `Spinner`s, for work in progress.

## Components

- **Site**: `SiteHeader`, `Button`, `ProjectCard`, `VersionChip`, `InstallLine` and `ReleaseEntry` cover the site: landing grid, project overview, docs and changelog.
- **Apps**: `AppShell`, `SplitView`, `PaneHeader`, `FileTree`, `Tabs`, `Stepper`, `Expander`, `List`, `DataTable`, `AppButton`, `IconButton`, `Tooltip`, `Menu`, `Field`, `Radio`, `NumberInput`, `Slider`, `StatusBadge`, `Tag`, `Spinner`, `ProgressBar`, `MessageBar`, `Dialog`, `EmptyState`, `CodeView`, `DiffView` and `Terminal` cover desktop and web apps. `AppExample` puts them together as Whiphand's run view.

Their classes are in `components.css` (`@plainbytes/ui/components.css`); each folder's README says what to pass in. The rules for apps, terminal UIs and Fluent UI are in `apps.md`, next to this file.
