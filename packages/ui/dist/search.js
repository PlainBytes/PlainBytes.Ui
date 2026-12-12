// @plainbytes/ui v0.3.0 — generated, do not edit.
// pb-search: a search box over Pagefind. Enhances `[data-pb-search]` markup on import; no dependencies.
// See components/Search/README.md for the markup and the data attributes.

const MAX_RESULTS = 8;
const DEBOUNCE_MS = 200;
const UNAVAILABLE = 'Search is not available right now.';
const ENTITIES = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: ' ' };

/** A whitespace-separated list of bundle URLs, each ending in `/`. */
export function bundleUrls(value) {
  return String(value ?? '')
    .split(/\s+/)
    .filter(Boolean)
    .map((u) => (u.endsWith('/') ? u : `${u}/`));
}

/** The site root a bundle belongs to: the folder that holds `pagefind/`. A path on the page's own origin, else a full URL. */
export function baseUrlFor(bundle, pageUrl) {
  const url = new URL(bundle.endsWith('/') ? bundle : `${bundle}/`, pageUrl);
  const path = url.pathname.replace(/[^/]+\/$/, '');
  return url.origin === new URL(pageUrl).origin ? path : url.origin + path;
}

function decode(text) {
  return text.replace(/&(#x[0-9a-f]+|#\d+|[a-z]+);/gi, (whole, ref) => {
    if (ref[0] !== '#') return ENTITIES[ref.toLowerCase()] ?? whole;
    const code = ref[1] === 'x' || ref[1] === 'X' ? parseInt(ref.slice(2), 16) : Number(ref.slice(1));
    return code > 0 && code <= 0x10ffff ? String.fromCodePoint(code) : whole;
  });
}

/** Drops everything from a raw < to the next >, in one pass. Pagefind escapes a literal < as &lt;, so no real text is lost. */
function stripTags(html) {
  let out = '';
  let inTag = false;
  for (const ch of html) {
    if (ch === '<') inTag = true;
    else if (ch === '>') inTag = false;
    else if (!inTag) out += ch;
  }
  return out;
}

/** Splits a Pagefind excerpt into plain text runs, marking the `<mark>` ones. Every other tag is dropped. */
export function excerptParts(html) {
  const parts = [];
  let mark = false;
  for (const piece of String(html ?? '').split(/(<\/?mark\b[^>]*>)/i)) {
    if (/^<mark\b/i.test(piece)) mark = true;
    else if (/^<\/mark/i.test(piece)) mark = false;
    else {
      const text = decode(stripTags(piece));
      if (!text) continue;
      const last = parts.at(-1);
      if (last && last.mark === mark) last.text += text;
      else parts.push({ text, mark });
    }
  }
  return parts;
}

/** Project chips from Pagefind's filter counts: most results first, then by name. The selected project stays, even at 0. */
export function projectChips(counts, selected) {
  const chips = Object.entries(counts ?? {})
    .filter(([, count]) => count > 0)
    .map(([name, count]) => ({ name, count }))
    .sort((a, b) => b.count - a.count || a.name.localeCompare(b.name));
  if (selected && !chips.some((c) => c.name === selected)) chips.push({ name: selected, count: 0 });
  return chips;
}

/** The next active result for an arrow key, wrapping at both ends; -1 when there are none. */
export function moveIndex(current, delta, length) {
  if (length <= 0) return -1;
  if (current < 0) return delta > 0 ? 0 : length - 1;
  return (current + delta + length) % length;
}

/** True when a key press on this element is typing, so `/` must not steal focus. */
export function isTypingTarget(el) {
  if (!el || typeof el !== 'object') return false;
  return Boolean(el.isContentEditable) || /^(INPUT|TEXTAREA|SELECT)$/.test(el.tagName ?? '');
}

const enhanced = new WeakSet();
let uid = 0;
let slashBound = false;
/** The element `/` took focus from, per input, so Esc can give it back. */
const returnTo = new WeakMap();

function make(tag, className, attrs = {}) {
  const el = document.createElement(tag);
  if (className) el.className = className;
  for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, v);
  return el;
}

function enhance(root) {
  const input = root.querySelector('input[type="search"]');
  if (!input || enhanced.has(root)) return;
  enhanced.add(root);

  const id = input.id || `pb-search-${++uid}`;
  input.id = id;
  const panel = make('div', 'pb-search__panel');
  panel.hidden = true;
  const filters = make('div', 'pb-search__filters', { role: 'group', 'aria-label': 'Filter by project' });
  const list = make('div', 'pb-search__results', { role: 'listbox', id: `${id}-results`, 'aria-label': 'Search results' });
  const note = make('p', 'pb-search__note');
  const live = make('p', 'pb-search__live', { role: 'status' });
  panel.append(filters, list, note);
  root.append(panel, live);

  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('aria-expanded', 'false');
  input.setAttribute('aria-controls', list.id);
  input.setAttribute('autocomplete', 'off');

  let loading;
  let seq = 0;
  let active = -1;
  let selected = '';
  let options = [];

  function load() {
    loading ??= (async () => {
      const page = location.href;
      const bundle = root.dataset.bundle || '/pagefind/';
      const pf = await import(/* @vite-ignore */ new URL('pagefind.js', new URL(bundleUrls(bundle)[0], page)).href);
      await pf.options({ baseUrl: root.dataset.baseUrl || baseUrlFor(bundle, page) });
      const merges = bundleUrls(root.dataset.merge).map((u) => new URL(u, page).href);
      const reachable = await Promise.all(
        merges.map((u) =>
          fetch(`${u}pagefind-entry.json`).then(
            (r) => r.ok,
            () => false,
          ),
        ),
      );
      for (const [i, url] of merges.entries()) {
        if (!reachable[i]) {
          console.warn(`pb-search: skipped the index at ${url}: it did not load`);
          continue;
        }
        try {
          await pf.mergeIndex(url, { baseUrl: baseUrlFor(url, page) });
        } catch (e) {
          console.warn(`pb-search: skipped the index at ${url}`, e);
        }
      }
      return pf;
    })();
    loading.catch(() => {});
    return loading;
  }

  function setOpen(open) {
    panel.hidden = !open;
    input.setAttribute('aria-expanded', String(open));
    if (!open) setActive(-1);
  }

  function setActive(i) {
    active = i;
    options.forEach((o, n) => o.setAttribute('aria-selected', String(n === i)));
    if (i >= 0) {
      input.setAttribute('aria-activedescendant', options[i].id);
      options[i].scrollIntoView({ block: 'nearest' });
    } else input.removeAttribute('aria-activedescendant');
  }

  function showNote(text) {
    filters.hidden = true;
    list.replaceChildren();
    options = [];
    note.textContent = text;
    note.hidden = false;
    live.textContent = text;
    setOpen(true);
  }

  function renderChips(counts) {
    const chips = projectChips(counts, selected);
    const focused = filters.contains(document.activeElement) ? document.activeElement.dataset.project : undefined;
    filters.replaceChildren();
    filters.hidden = chips.length < 2 && !selected;
    if (filters.hidden) return;
    const chip = (name, label, count) => {
      const b = make('button', 'pb-search__chip', { type: 'button', 'aria-pressed': String(selected === name) });
      b.dataset.project = name;
      b.append(label);
      if (count !== undefined) {
        const n = make('span', 'pb-search__count');
        n.textContent = String(count);
        b.append(' ', n);
      }
      return b;
    };
    filters.append(chip('', 'All'), ...chips.map((c) => chip(c.name, c.name, c.count)));
    if (focused !== undefined) [...filters.children].find((b) => b.dataset.project === focused)?.focus();
  }

  function render(query, response, data) {
    renderChips(response.totalFilters?.project ?? response.filters?.project);
    options = data.map((d, i) => {
      const o = make('a', 'pb-search__result', { role: 'option', id: `${id}-opt-${i}`, href: d.url, tabindex: '-1', 'aria-selected': 'false' });
      const title = make('span', 'pb-search__title');
      title.textContent = d.meta?.title || d.url;
      o.append(title);
      const project = d.filters?.project?.[0];
      if (project) {
        const label = make('span', 'pb-search__project');
        label.textContent = project;
        o.append(label);
      }
      const excerpt = make('span', 'pb-search__excerpt');
      for (const part of excerptParts(d.excerpt)) excerpt.append(part.mark ? Object.assign(document.createElement('mark'), { textContent: part.text }) : part.text);
      o.append(excerpt);
      return o;
    });
    list.replaceChildren(...options);
    setActive(-1);
    const total = response.results.length;
    note.hidden = total > 0;
    note.textContent = total ? '' : `No results for “${query}”`;
    live.textContent = total ? `${total} ${total === 1 ? 'result' : 'results'}` : 'No results';
    setOpen(true);
  }

  async function run() {
    const mine = ++seq;
    const query = input.value.trim();
    if (!query) {
      setOpen(false);
      live.textContent = '';
      return;
    }
    try {
      const pf = await load();
      const response = await pf.debouncedSearch(query, selected ? { filters: { project: selected } } : {}, DEBOUNCE_MS);
      if (response === null || mine !== seq) return;
      const data = await Promise.all(response.results.slice(0, MAX_RESULTS).map((r) => r.data()));
      if (mine === seq) render(query, response, data);
    } catch (e) {
      console.warn('pb-search: search failed', e);
      if (mine === seq) showNote(UNAVAILABLE);
    }
  }

  const reopen = () => {
    if (!panel.hidden || !input.value.trim() || (!options.length && note.hidden)) return false;
    setOpen(true);
    return true;
  };
  input.addEventListener('focus', load);
  input.addEventListener('click', reopen);
  input.addEventListener('input', run);
  filters.addEventListener('click', (e) => {
    const chip = e.target instanceof Element ? e.target.closest('.pb-search__chip') : null;
    if (!chip) return;
    selected = chip.dataset.project ?? '';
    run();
  });
  // Checked a tick later: re-rendering the chips drops focus for a moment and puts it back.
  root.addEventListener('focusout', () => {
    setTimeout(() => {
      if (!root.contains(document.activeElement)) setOpen(false);
    });
  });
  root.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      if (!panel.hidden) {
        e.preventDefault();
        setOpen(false);
        input.focus();
      } else if (!input.value && returnTo.get(input)?.isConnected) {
        returnTo.get(input).focus();
        returnTo.delete(input);
      }
      return;
    }
    if (e.target !== input) return;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      if (panel.hidden && !reopen()) return;
      e.preventDefault();
      setActive(moveIndex(active, e.key === 'ArrowDown' ? 1 : -1, options.length));
    } else if (e.key === 'Enter' && !panel.hidden && options.length) {
      e.preventDefault();
      location.assign(options[Math.max(active, 0)].href);
    }
  });
}

function onSlash(e) {
  if (e.key !== '/' || e.ctrlKey || e.metaKey || e.altKey || e.defaultPrevented || isTypingTarget(e.target)) return;
  const input = [...document.querySelectorAll('[data-pb-search] input[type="search"]')].find((i) => i.getClientRects().length > 0);
  if (!input) return;
  e.preventDefault();
  if (document.activeElement instanceof HTMLElement && document.activeElement !== document.body) returnTo.set(input, document.activeElement);
  input.focus();
  input.select();
}

/** Enhances every `[data-pb-search]` box in `root` (the document by default). Safe to call again. */
export function initSearch(root = document) {
  if (typeof document === 'undefined') return;
  if (!slashBound) {
    document.addEventListener('keydown', onSlash);
    slashBound = true;
  }
  if (root instanceof Element && root.matches('[data-pb-search]')) enhance(root);
  root.querySelectorAll('[data-pb-search]').forEach(enhance);
}

if (typeof document !== 'undefined') {
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', () => initSearch(), { once: true });
  else initSearch();
}
