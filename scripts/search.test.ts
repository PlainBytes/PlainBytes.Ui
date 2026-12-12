import { test } from 'node:test';
import assert from 'node:assert/strict';
import { baseUrlFor, bundleUrls, excerptParts, initSearch, isTypingTarget, moveIndex, projectChips } from '../components/Search/search.js';

test('importing without a DOM does nothing', () => {
  assert.equal(typeof initSearch, 'function');
});

test('bundleUrls splits on whitespace and adds the trailing slash', () => {
  assert.deepEqual(bundleUrls(' /pagefind  https://plainbytes.github.io/PlainBytes.Ui/pagefind/\n'), [
    '/pagefind/',
    'https://plainbytes.github.io/PlainBytes.Ui/pagefind/',
  ]);
  assert.deepEqual(bundleUrls(undefined), []);
  assert.deepEqual(bundleUrls(''), []);
});

test('baseUrlFor is the folder that holds the bundle', () => {
  const page = 'https://plainbytes.github.io/ui/docs/';
  assert.equal(baseUrlFor('/pagefind/', page), '/');
  assert.equal(baseUrlFor('/PlainBytes.Ui/pagefind/', page), '/PlainBytes.Ui/');
  assert.equal(baseUrlFor('https://plainbytes.github.io/PlainBytes.Ui/pagefind/', page), '/PlainBytes.Ui/');
  assert.equal(baseUrlFor('https://plainbytes.github.io/PlainBytes.Ui/pagefind', page), '/PlainBytes.Ui/');
  assert.equal(baseUrlFor('https://example.org/docs/pagefind/', page), 'https://example.org/docs/');
  assert.equal(baseUrlFor('../pagefind/', 'https://plainbytes.github.io/PlainBytes.Ui/components/'), '/PlainBytes.Ui/');
});

test('excerptParts keeps the marks and nothing else', () => {
  assert.deepEqual(excerptParts('Load <mark>tokens</mark>.css &amp; <b>fonts</b>'), [
    { text: 'Load ', mark: false },
    { text: 'tokens', mark: true },
    { text: '.css & fonts', mark: false },
  ]);
  assert.deepEqual(excerptParts('<img src=x onerror=alert(1)>&lt;script&gt; &#39;a&#x27;'), [{ text: "<script> 'a'", mark: false }]);
  assert.deepEqual(excerptParts('&bogus; &#99999999;'), [{ text: '&bogus; &#99999999;', mark: false }]);
  assert.deepEqual(excerptParts(undefined), []);
  assert.deepEqual(excerptParts('a <scr<b>ipt> b'), [{ text: 'a script b', mark: false }]);
  assert.deepEqual(excerptParts('<'.repeat(50_000)), []);
});

test('projectChips sorts by count, then name, and keeps the selected one', () => {
  assert.deepEqual(projectChips({ Ui: 2, Mediation: 5, Site: 2, Empty: 0 }), [
    { name: 'Mediation', count: 5 },
    { name: 'Site', count: 2 },
    { name: 'Ui', count: 2 },
  ]);
  assert.deepEqual(projectChips({ Ui: 3 }, 'Mediation'), [
    { name: 'Ui', count: 3 },
    { name: 'Mediation', count: 0 },
  ]);
  assert.deepEqual(projectChips(undefined), []);
});

test('moveIndex steps through the results and wraps', () => {
  assert.equal(moveIndex(-1, 1, 3), 0);
  assert.equal(moveIndex(-1, -1, 3), 2);
  assert.equal(moveIndex(2, 1, 3), 0);
  assert.equal(moveIndex(0, -1, 3), 2);
  assert.equal(moveIndex(0, 1, 0), -1);
});

test('isTypingTarget spots fields', () => {
  assert.equal(isTypingTarget({ tagName: 'INPUT' }), true);
  assert.equal(isTypingTarget({ tagName: 'TEXTAREA' }), true);
  assert.equal(isTypingTarget({ tagName: 'SELECT' }), true);
  assert.equal(isTypingTarget({ tagName: 'DIV', isContentEditable: true }), true);
  assert.equal(isTypingTarget({ tagName: 'A' }), false);
  assert.equal(isTypingTarget(null), false);
});
