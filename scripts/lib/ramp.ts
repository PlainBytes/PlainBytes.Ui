// The Fluent UI brand ramp: 16 steps interpolated in OKLab between four anchors.
// brand-10 (darkest) and brand-160 (lightest) are fixed; brand-80 is `indigo` light and brand-100 is `indigo` dark.

type Lab = [number, number, number];

const toLinear = (c: number) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
const fromLinear = (c: number) => (c <= 0.0031308 ? 12.92 * c : 1.055 * c ** (1 / 2.4) - 0.055);

function hexToOklab(hex: string): Lab {
  const [r, g, b] = [1, 3, 5].map((i) => toLinear(parseInt(hex.slice(i, i + 2), 16) / 255));
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
  return [
    0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s,
    0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s,
  ];
}

function oklabToHex([L, A, B]: Lab): string {
  const l = (L + 0.3963377774 * A + 0.2158037573 * B) ** 3;
  const m = (L - 0.1055613458 * A - 0.0638541728 * B) ** 3;
  const s = (L - 0.0894841775 * A - 1.291485548 * B) ** 3;
  const rgb = [
    4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
    -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
    -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s,
  ];
  return `#${rgb.map((c) => Math.round(Math.min(1, Math.max(0, fromLinear(c))) * 255).toString(16).padStart(2, '0')).join('')}`;
}

const mix = (a: Lab, b: Lab, t: number): Lab => [0, 1, 2].map((i) => a[i] + (b[i] - a[i]) * t) as Lab;

/** What CSS `color-mix(in oklab, a <share>, b)` gives for two opaque colours; `share` is 0 to 1. */
export function mixOklab(a: string, b: string, share: number): string {
  return oklabToHex(mix(hexToOklab(b), hexToOklab(a), share));
}

/** Steps 10…160 from the anchors at steps 10, 80, 100 and 160. */
export function brandRamp(anchors: { 10: string; 80: string; 100: string; 160: string }): Record<number, string> {
  const stops = ([10, 80, 100, 160] as const).map((step) => ({ step, lab: hexToOklab(anchors[step].toLowerCase()) }));
  const ramp: Record<number, string> = {};
  for (let step = 10; step <= 160; step += 10) {
    const i = Math.max(0, stops.findIndex((s) => s.step >= step) - 1);
    const [a, b] = [stops[i], stops[i + 1]];
    const t = (step - a.step) / (b.step - a.step);
    ramp[step] = step === a.step ? anchors[a.step].toLowerCase() : step === b.step ? anchors[b.step].toLowerCase() : oklabToHex(mix(a.lab, b.lab, t));
  }
  return ramp;
}
