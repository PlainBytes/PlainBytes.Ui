# Apps

Site design at app density: smaller type, more hairlines, no cuts. The brand book applies unless this page says otherwise.

## What changes from the site

| | Site | App |
|---|---|---|
| Root class | `pb` | `pb pb-app` |
| Body text | `body` 16px | `app-body` 14px |
| Page title | `title` 40px | `app-title` 20px |
| Controls | `control-l` 40px | `control-m` 32px (`control-s` 24px in dense rows) |
| Icons | only where words can't do it | Fluent Regular icons with labels and tooltips |
| Motion | colour only | colour, plus the two spinners |
| Corners | radius scale; chamfers on project cards and the hero | radius scale only, never a chamfer |
| Surfaces | `surface`, `surface-sunken` | adds `surface-raised`, `surface-hover`, `surface-selected` |
| Accent | one `magenta` per screen | the same; app states use `signal-*`, never `magenta` |

## Type

- `app-title` once per view (the run or workflow name), `app-heading` for panels and dialogs, `app-body` for everything else, `app-label` for nav, tabs, buttons and field labels, `app-caption` for meta under a name. Nothing smaller than 12px.
- `app-mono` (JetBrains Mono 13px) for paths, ids, durations, branch names, commands and logs. Run and workflow names stay in Archivo.
- Ship the fonts with the app (Archivo 400–700, JetBrains Mono 400 and 500, both OFL) and load them locally. Never load Google Fonts at runtime. The web build may use the same files.

## Layout

- `AppShell`: a `surface-sunken` sidebar of `sidebar-w`, a hairline, and a `surface` main column. The page head carries the title, its meta and a toolbar; content is padded `space-4` by `space-6`.
- Panels are separated by hairlines and space, not by cards. Use a bordered box only for something you can select or drag (a step, a file). Panes meet the window with square edges; only what sits inside them is rounded.
- Two panes side by side (a file tree and its preview, a list and its detail) use `SplitView`: one hairline frame round both, a divider that is always visible with a grip, and a `PaneHeader` at the top of each pane. Only the pane bodies scroll. Never a gap or a rounded panel between the panes, and never a divider that appears only on hover.
- Every pane and detail view starts with a `PaneHeader`: what it shows (a relative path, cut from the left, or a title), facts in muted mono, then view switch, icon actions and one labelled action on the right. View switches inside a pane are the segmented `pb-seg`, not underline tabs.
- Below 900px the sidebar collapses to icons; below 600px it becomes a drawer, the stepper wraps, and tables stack.

## State and status

Every state is a word plus a mark. The marks are 8px squares (`status-mark`, `radius-xs` corners): filled for a settled state, hollow for one that stopped or hasn't started. Running uses the hexagon spinner.

| State | Colour | Mark |
|---|---|---|
| running | `indigo` | hexagon spinner |
| succeeded | `signal-ok` | filled square |
| failed | `signal-fail` | filled square |
| waiting on you | `signal-wait` | filled square |
| interrupted | `signal-wait` | hollow square |
| cancelled, pending | `ink-muted` | hollow square |
| unknown | `ink-muted` | filled square |

- "Waiting on you" is the state a person must act on. It may appear many times in a list; in a view it gets one `MessageBar` with the action.
- Identity (which workspace, which series) uses `cat-1` to `cat-8` squares beside the name. Pick by a stable hash of the id, not by order.

## Spinners

Two spinners, both from the logo (see `Spinner`):

- **Hexagon**: one thing running (a step, a run, a page loading).
- **Rhombi**: background work with no single subject (syncing, connecting, indexing).

Both are `indigo`, 16, 20 or 32px, with a word beside them or in their label, and still under `prefers-reduced-motion`. Show one only after about 300ms of waiting, and at most one per row.

## Icons

- Fluent System Icons, **Regular**, 20px in toolbars and the sidebar, 16px in rows and chips, `currentColor`, default `ink-muted`. Filled only for a pressed toggle.
- Every icon-only button has an `aria-label` and a tooltip with the same words, plus its shortcut.
- Prefer a labelled button when the icon isn't obvious. "Edit with AI" keeps its words.
- No emoji, no icon fonts, no coloured icons except `signal-fail` on destructive ones.

## Destructive actions

The first click is a `pb-btn--danger` button, an `pb-iconbtn--danger` icon or a red menu item. It always opens a `Dialog` that names what goes, and only that dialog has the filled `pb-btn--danger-fill` button. Undo is better than a dialog where the app can offer it.

## Code, diffs and terminals

- Code, artifacts and logs: `CodeView` on `surface-sunken`, mono 13px, with `code-*` syntax colours. `components.css` maps the highlight.js classes, so no highlight theme stylesheet is needed.
- Diffs: `diff-add` and `diff-del` tints with `+` and `−` signs in `signal-ok` and `signal-fail`.
- Terminals: the 16 `ansi-*` tokens (see `Terminal` for the xterm.js mapping).
- Rendered Markdown inside an app uses the app scale: h1 `app-title`, h2 `app-heading`, body `app-body` capped at 70 characters, and code in `CodeView`. Mermaid diagrams use `surface`, `ink`, `line-strong` and `indigo` only.

## Fluent UI React v9

Keep Fluent and theme it; don't wrap every component.

1. Build a `BrandVariants` object from `brand-10` … `brand-160` and pass it to `createLightTheme` and `createDarkTheme`.
2. Override, per theme:
   - `colorNeutralBackground1` → `surface`; `colorNeutralBackground2`/`3` → `surface-sunken`; `colorNeutralForeground1` → `ink`; `colorNeutralForeground2`/`3` → `ink-muted`
   - `colorNeutralBackground1Hover`, `colorSubtleBackgroundHover` → `surface-hover`; `colorNeutralBackground1Selected`, `colorSubtleBackgroundSelected` → `surface-selected`; the backgrounds of `Menu`, `Popover` and `Dialog` surfaces → `surface-raised`
   - `colorNeutralStroke1` → `line-strong`; `colorNeutralStroke2` → `line`
   - `colorBrandForeground1` → `indigo`; `colorBrandBackground` → `indigo`; `colorNeutralForegroundOnBrand` → `on-indigo`
   - `colorPaletteGreen*` → `signal-ok` and its tint; `colorPaletteRed*` → `signal-fail` and its tint; `colorPaletteYellow*` and `colorPaletteMarigold*` → `signal-wait` and its tint
   - `borderRadiusSmall` → `radius-s`, `borderRadiusMedium` → `radius-m`, `borderRadiusLarge` and `borderRadiusXLarge` → `radius-l`, `borderRadiusCircular` → `radius-m` (no pills)
   - `shadow16`, `shadow28` and `shadow64` (flyouts, dialogs) → `shadow-overlay`; every other `shadow*` → `none`
   - `fontFamilyBase` → `sans`, `fontFamilyMonospace` → `mono`; `fontSizeBase300` 14px
   - `strokeWidthThick` 2px for the focus ring, `colorStrokeFocus2` → `indigo`
3. Replace Fluent's `Spinner` with the PlainBytes spinners, `Badge`s and `Tag`s with `StatusBadge` and `Tag` markup, and Fluent's palette-coloured workspace dots with `cat-*` squares.
4. Choose light or dark from `prefers-color-scheme` and follow its `change` event. Never add a theme toggle.

## Terminal UIs

TUIs keep the colour rules and drop the shapes.

- Truecolor terminals get the `ansi-*` values as RGB for the current theme. 16-colour terminals get the ANSI indices.
- Map: running `ansi-blue` with the word; succeeded `ansi-green` ✓; failed `ansi-red` ✗; waiting `ansi-yellow` bold with the words "waiting on you"; muted text `ansi-bright-black`; selection reverse video. Never `ansi-magenta` for a state.
- Borders are plain single lines, square corners (`┌─┐`), not rounded (`╭─╮`). One bold title per pane, sentence case.
- Status marks are `■` (settled) and `□` (stopped or pending). The running mark cycles `◇ ◈ ◆` at 4 frames a second, and stays on `◆` when `NO_COLOR` or reduced motion is set.
- The key hint line sits at the bottom in `ansi-bright-black`, separated by `·`, keys in default ink.

## README and screenshots

- Each screenshot comes in light and dark, swapped with `<picture>` and `prefers-color-scheme`, at real proportions with a hairline edge.
- Terminal screenshots show the terminal's contents only: no window frame, traffic lights, rounded corners or shadow.
- The app's own mark (not the PlainBytes mark) heads the README at 96px, right-aligned, with empty alt text.
