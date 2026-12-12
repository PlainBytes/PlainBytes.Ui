import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { anchorHeadings, neighbours, outline, related } from './pagenav.ts';

const readme = (name: string) => readFileSync(new URL(`../../../components/${name}/README.md`, import.meta.url), 'utf8');

test('related finds the components SplitView mentions', () => {
  const names = ['AppShell', 'PaneHeader', 'SplitView', 'FileTree', 'Button'];
  assert.deepEqual(related('SplitView', readme('SplitView'), names), ['PaneHeader']);
});

test('related matches whole words only, keeps the given order, skips itself and repeats', () => {
  const text = 'Use a Tag beside a PaneHeader. IconButton is not Button-like. Tags, SplitView.';
  assert.deepEqual(related('SplitView', text, ['PaneHeader', 'Tag', 'Button', 'SplitView', 'Tag']), ['PaneHeader', 'Tag']);
  assert.deepEqual(related('Tag', 'Nothing here.', ['Tag', 'Button']), []);
});

test('neighbours gives the previous and next names', () => {
  const order = ['Search', 'Button', 'Tag'];
  assert.deepEqual(neighbours('Button', order), { previous: 'Search', next: 'Tag' });
  assert.deepEqual(neighbours('Search', order), { previous: undefined, next: 'Button' });
  assert.deepEqual(neighbours('Tag', order), { previous: 'Button', next: undefined });
  assert.deepEqual(neighbours('Missing', order), {});
});

test('outline keeps h2 and h3', () => {
  const headings = [{ depth: 1, slug: 'a', text: 'A' }, { depth: 2, slug: 'b', text: 'B' }, { depth: 3, slug: 'c', text: 'C' }, { depth: 4, slug: 'd', text: 'D' }];
  assert.deepEqual(outline(headings).map((h) => h.slug), ['b', 'c']);
});

test('anchorHeadings adds a labelled link to h2 and h3 only', () => {
  const html = '<h1 id="x">X</h1><h2 id="data-attributes">Data attributes</h2><h3 id="a-b"><code>a</code> &amp; "b"</h3><h4 id="d">D</h4>';
  const headings = [{ depth: 2, slug: 'data-attributes', text: 'Data attributes' }, { depth: 3, slug: 'a-b', text: 'a & "b"' }];
  assert.equal(
    anchorHeadings(html, headings),
    '<h1 id="x">X</h1>' +
      '<h2 id="data-attributes">Data attributes <a class="cat-anchor" href="#data-attributes" aria-label="Link to Data attributes" data-pagefind-ignore>#</a></h2>' +
      '<h3 id="a-b"><code>a</code> &amp; "b" <a class="cat-anchor" href="#a-b" aria-label="Link to a &amp; &quot;b&quot;" data-pagefind-ignore>#</a></h3>' +
      '<h4 id="d">D</h4>',
  );
});
