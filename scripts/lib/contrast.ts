// WCAG 2 contrast for token pairs, in both themes.
import { resolveColor, type Tokens } from './tokens.ts';

export type Pair = { fg: string; bg: string; min: 3 | 4.5 };
export type Failure = Pair & { theme: 'light' | 'dark'; actual: number };

const channels = (hex: string) => {
  const h = hex.replace('#', '');
  const rgb = [0, 2, 4].map((i) => parseInt(h.slice(i, i + 2), 16) / 255);
  const alpha = h.length === 8 ? parseInt(h.slice(6, 8), 16) / 255 : 1;
  return { rgb, alpha };
};
const linear = (c: number) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
const luminance = (rgb: number[]) => 0.2126 * linear(rgb[0]) + 0.7152 * linear(rgb[1]) + 0.0722 * linear(rgb[2]);

/** Contrast ratio of `fg` on an opaque `bg`. A translucent `fg` is composited over `bg` first. */
export function ratio(fg: string, bg: string): number {
  const b = channels(bg).rgb;
  const f = channels(fg);
  const shown = f.rgb.map((c, i) => c * f.alpha + b[i] * (1 - f.alpha));
  const [hi, lo] = [luminance(shown), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
}

export function checkPairs(tokens: Tokens, pairs: Pair[]): Failure[] {
  const failures: Failure[] = [];
  for (const theme of ['light', 'dark'] as const) {
    for (const p of pairs) {
      const actual = ratio(resolveColor(tokens, p.fg, theme), resolveColor(tokens, p.bg, theme));
      if (actual < p.min) failures.push({ ...p, theme, actual });
    }
  }
  return failures;
}
