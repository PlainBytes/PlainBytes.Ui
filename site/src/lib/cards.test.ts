import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { parseCard } from './cards.ts';

const preview = (name: string) => readFileSync(new URL(`../../../components/${name}/preview.html`, import.meta.url), 'utf8');

test('parseCard reads the SplitView marker', () => {
  assert.deepEqual(parseCard(preview('SplitView')), {
    group: 'App layout',
    height: 460,
    width: 1100,
    subtitle: 'File tree beside its preview; drag the divider',
  });
});

test('parseCard without a marker defaults the height', () => {
  assert.deepEqual(parseCard('<!doctype html><p>hi</p>'), { height: 120 });
});

test('parseCard on the Cover marker has only a height', () => {
  assert.deepEqual(parseCard(preview('Cover')), { height: 288 });
});
