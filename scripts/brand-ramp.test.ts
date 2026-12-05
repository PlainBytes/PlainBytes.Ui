import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { brandRamp } from './lib/ramp.ts';
import { rampFor } from './brand-ramp.ts';
import { resolveColor, type Tokens } from './lib/tokens.ts';

const tokens: Tokens = JSON.parse(readFileSync(new URL('../tokens.json', import.meta.url), 'utf8'));

test('brand ramp in tokens.json matches indigo', () => {
  const ramp = rampFor(tokens);
  for (let step = 10; step <= 160; step += 10) {
    assert.equal(resolveColor(tokens, `brand-${step}`, 'light'), ramp[step], `brand-${step}: run node scripts/brand-ramp.ts`);
  }
});

test('ramp keeps its anchors and interpolates in OKLab', () => {
  const ramp = brandRamp({ 10: '#0b0a1c', 80: '#5039f2', 100: '#8c7dff', 160: '#f5f3ff' });
  assert.equal(ramp[80], '#5039f2');
  assert.equal(ramp[100], '#8c7dff');
  assert.equal(ramp[50], '#30268e');
  assert.equal(ramp[90], '#6c5ff9');
  assert.equal(ramp[150], '#e2e0ff');
});
