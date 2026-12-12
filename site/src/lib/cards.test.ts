import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { parseCard } from './cards.ts';

const components = new URL('../../../components/', import.meta.url);
const preview = (name: string) => readFileSync(new URL(`../../../components/${name}/preview.html`, import.meta.url), 'utf8');

test('parseCard reads the SplitView marker', () => {
  assert.deepEqual(parseCard(preview('SplitView')), {
    group: 'App layout',
    height: 460,
    width: 1100,
    subtitle: 'File tree beside its preview; drag the divider',
    summary: 'Two panes side by side with a divider you can drag.',
  });
});

test('parseCard without a marker defaults the height', () => {
  assert.deepEqual(parseCard('<!doctype html><p>hi</p>'), { height: 120 });
});

test('parseCard on the Cover marker has a height and a summary', () => {
  assert.deepEqual(parseCard(preview('Cover')), { height: 288, summary: 'The PlainBytes cover: the name beside blocks drawn from the logo.' });
});

test('parseCard reads a summary with an apostrophe', () => {
  assert.deepEqual(parseCard(`<!-- @dsCard height=96 summary="One release on a project's changelog page." -->`), {
    height: 96,
    summary: "One release on a project's changelog page.",
  });
});

test('every component preview has a one-sentence summary', () => {
  const names = readdirSync(components, { withFileTypes: true }).filter((d) => d.isDirectory()).map((d) => d.name);
  for (const name of names) {
    const summary = parseCard(preview(name)).summary;
    assert.match(summary ?? '', /^[A-Z].*\.$/, `${name} needs a summary`);
  }
});
