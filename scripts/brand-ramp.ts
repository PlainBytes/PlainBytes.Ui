// Rewrites brand-20 … brand-150 in tokens.json from the anchors: brand-10, `indigo` light (80), `indigo` dark (100) and brand-160.
// Usage: node scripts/brand-ramp.ts
import { readFileSync, writeFileSync } from 'node:fs';
import { brandRamp } from './lib/ramp.ts';
import { resolveColor, type Tokens } from './lib/tokens.ts';

export function rampFor(t: Tokens): Record<number, string> {
  return brandRamp({
    10: resolveColor(t, 'brand-10', 'light'),
    80: resolveColor(t, 'indigo', 'light'),
    100: resolveColor(t, 'indigo', 'dark'),
    160: resolveColor(t, 'brand-160', 'light'),
  });
}

if (import.meta.main) {
  const file = new URL('../tokens.json', import.meta.url);
  const t: Tokens = JSON.parse(readFileSync(file, 'utf8'));
  const ramp = rampFor(t);
  for (const token of t.color.tokens) {
    const step = /^brand-(\d+)$/.exec(token.name)?.[1];
    if (step) token.value = ramp[Number(step)];
  }
  writeFileSync(file, `${JSON.stringify(t, null, 2)}\n`);
  console.log('Brand ramp updated.');
}
