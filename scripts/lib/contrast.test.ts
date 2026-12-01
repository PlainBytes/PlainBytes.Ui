import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { checkPairs, ratio } from './contrast.ts';
import { PAIRS } from '../contrast-pairs.ts';
import type { Tokens } from './tokens.ts';

const tokens: Tokens = JSON.parse(readFileSync(new URL('../../tokens.json', import.meta.url), 'utf8'));

test('ratio of black on white is 21', () => {
  assert.equal(ratio('#000000', '#ffffff'), 21);
});

test('ratio matches a measured token pair', () => {
  assert.equal(Math.round(ratio('#5c5970', '#f7f6fa') * 100) / 100, 6.26);
});

test('a translucent colour is composited over the background', () => {
  assert.equal(ratio('#00000000', '#ffffff'), 1);
  assert.ok(Math.abs(ratio('#00000080', '#ffffff') - ratio('#7f7f7f', '#ffffff')) < 0.05);
});

test('a failing pair is reported with theme and ratio', () => {
  const failures = checkPairs(tokens, [{ fg: 'line', bg: 'surface', min: 4.5 }]);
  assert.equal(failures.length, 2);
  assert.deepEqual(failures.map((f) => f.theme).sort(), ['dark', 'light']);
  assert.ok(failures.every((f) => f.actual < 4.5 && f.fg === 'line'));
});

test('all promised pairs pass', () => {
  assert.deepEqual(checkPairs(tokens, PAIRS), []);
});

test('the promised pairs cover the text colours', () => {
  const fgs = new Set(PAIRS.map((p) => p.fg));
  for (const n of ['ink', 'ink-muted', 'indigo', 'signal-wait', 'code-type', 'ansi-yellow', 'line-strong', 'cat-3', 'on-indigo'])
    assert.ok(fgs.has(n), n);
});
