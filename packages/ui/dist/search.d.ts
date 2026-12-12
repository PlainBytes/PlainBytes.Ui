// @plainbytes/ui v0.2.0 — generated, do not edit.
/** Enhances every `[data-pb-search]` box in `root` (the document by default). Runs on import; safe to call again. */
export function initSearch(root?: ParentNode): void;

/** A whitespace-separated list of bundle URLs, each ending in `/`. */
export function bundleUrls(value: string | null | undefined): string[];

/** The site root a bundle belongs to: the folder that holds `pagefind/`. A path on the page's own origin, else a full URL. */
export function baseUrlFor(bundle: string, pageUrl: string): string;

export type ExcerptPart = { text: string; mark: boolean };

/** Splits a Pagefind excerpt into plain text runs, marking the `<mark>` ones. Every other tag is dropped. */
export function excerptParts(html: string | null | undefined): ExcerptPart[];

export type ProjectChip = { name: string; count: number };

/** Project chips from Pagefind's filter counts: most results first, then by name. The selected project stays, even at 0. */
export function projectChips(counts: Record<string, number> | null | undefined, selected?: string): ProjectChip[];

/** The next active result for an arrow key, wrapping at both ends; -1 when there are none. */
export function moveIndex(current: number, delta: number, length: number): number;

/** True when a key press on this element is typing, so `/` must not steal focus. */
export function isTypingTarget(el: unknown): boolean;
