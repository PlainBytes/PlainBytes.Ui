// Every colour pair a token's usage note promises. Text at 4.5:1, marks and control edges at 3:1.
import type { Pair } from './lib/contrast.ts';

const GROUNDS = ['surface', 'surface-sunken'];
const ANSI = ['red', 'green', 'yellow', 'blue', 'magenta', 'cyan'];
const TEXT = [
  'ink', 'ink-muted', 'indigo', 'magenta', 'signal-ok', 'signal-fail', 'signal-wait',
  'code-keyword', 'code-string', 'code-number', 'code-function', 'code-type', 'code-variable', 'code-comment',
  ...ANSI.map((c) => `ansi-${c}`),
  'ansi-bright-black',
];
const MARKS = [
  'line-strong',
  ...Array.from({ length: 8 }, (_, i) => `cat-${i + 1}`),
  ...ANSI.map((c) => `ansi-bright-${c}`),
];

export const PAIRS: Pair[] = [
  ...TEXT.flatMap((fg) => GROUNDS.map((bg) => ({ fg, bg, min: 4.5 as const }))),
  { fg: 'on-indigo', bg: 'indigo', min: 4.5 },
  { fg: 'on-magenta', bg: 'magenta', min: 4.5 },
  { fg: 'ink', bg: 'indigo-tint', min: 4.5 },
  { fg: 'indigo', bg: 'indigo-tint', min: 4.5 },
  ...(['ok', 'fail', 'wait'] as const).flatMap((s) => [
    { fg: 'ink', bg: `signal-${s}-tint`, min: 4.5 as const },
    { fg: `signal-${s}`, bg: `signal-${s}-tint`, min: 4.5 as const },
  ]),
  { fg: 'line-strong', bg: 'surface-sunken', min: 3 },
  { fg: 'line-strong', bg: 'surface-raised', min: 3 },
  { fg: 'indigo', bg: 'line', min: 3 },
  ...['surface-raised', 'surface-hover', 'surface-selected'].flatMap((bg) =>
    ['ink', 'ink-muted', 'indigo'].map((fg) => ({ fg, bg, min: 4.5 as const })),
  ),
  ...MARKS.map((fg) => ({ fg, bg: 'surface', min: 3 as const })),
];
