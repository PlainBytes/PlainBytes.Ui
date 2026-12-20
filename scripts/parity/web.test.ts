import { test } from 'node:test';
import assert from 'node:assert/strict';
import { passedRadios, type Radio } from './web.ts';

const radio = (group: string, more: Partial<Radio> = {}): Radio => ({ group, checked: false, off: false, ...more });

test('Tab stops at the chosen option of a radio group, or else at the first', () => {
  assert.deepEqual(passedRadios([radio('after'), radio('after', { checked: true }), radio('after')]), [0, 2]);
  assert.deepEqual(passedRadios([radio('after'), radio('after')]), [1]);
});

test('Tab passes by an option that is off, also a chosen one', () => {
  assert.deepEqual(passedRadios([radio('after', { off: true }), radio('after')]), [0]);
  assert.deepEqual(passedRadios([radio('after', { off: true, checked: true }), radio('after'), radio('after')]), [0, 2]);
  assert.deepEqual(passedRadios([radio('after', { off: true, checked: true })]), [0]);
});

test('every radio group has a stop of its own', () => {
  assert.deepEqual(passedRadios([radio('after'), radio('reviewer'), radio('after', { checked: true }), radio('reviewer')]), [0, 3]);
});
