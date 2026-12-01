import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const manifest = JSON.parse(readFileSync(new URL('../packages/ui/package.json', import.meta.url), 'utf8'));

test('package manifest exports tokens.css', () => {
  assert.equal(manifest.exports['./tokens.css'], './dist/tokens.css');
  assert.equal(manifest.dependencies, undefined);
});

test('the catalogue always uses the workspace package, whatever its version', () => {
  const site = JSON.parse(readFileSync(new URL('../site/package.json', import.meta.url), 'utf8'));
  assert.equal(site.dependencies['@plainbytes/ui'], '*');
});
