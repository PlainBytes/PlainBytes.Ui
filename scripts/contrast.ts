// Checks every promised colour pair in both themes. Usage: node scripts/contrast.ts
import { readFileSync } from 'node:fs';
import { checkPairs } from './lib/contrast.ts';
import { PAIRS } from './contrast-pairs.ts';

const tokens = JSON.parse(readFileSync(new URL('../tokens.json', import.meta.url), 'utf8'));
const failures = checkPairs(tokens, PAIRS);
for (const f of failures) console.error(`${f.theme.padEnd(6)} ${f.fg} on ${f.bg}  ${f.actual.toFixed(2)} < ${f.min}`);
if (failures.length) process.exit(1);
console.log(`${PAIRS.length * 2} colour pairs pass.`);
