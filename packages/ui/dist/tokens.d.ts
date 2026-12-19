// @plainbytes/ui v0.3.0 — generated, do not edit. PlainBytes design tokens with aliases resolved.
export type ColorName = "surface" | "surface-sunken" | "surface-raised" | "surface-hover" | "surface-selected" | "ink" | "ink-muted" | "line" | "line-strong" | "indigo" | "on-indigo" | "magenta" | "on-magenta" | "logo-indigo" | "logo-magenta" | "signal-ok" | "signal-fail" | "signal-wait" | "signal-ok-tint" | "signal-fail-tint" | "signal-wait-tint" | "indigo-tint" | "scrim" | "shadow-color" | "diff-add" | "diff-del" | "code-keyword" | "code-string" | "code-number" | "code-function" | "code-type" | "code-variable" | "code-comment" | "ansi-black" | "ansi-red" | "ansi-green" | "ansi-yellow" | "ansi-blue" | "ansi-magenta" | "ansi-cyan" | "ansi-white" | "ansi-bright-black" | "ansi-bright-red" | "ansi-bright-green" | "ansi-bright-yellow" | "ansi-bright-blue" | "ansi-bright-magenta" | "ansi-bright-cyan" | "ansi-bright-white" | "cat-1" | "cat-2" | "cat-3" | "cat-4" | "cat-5" | "cat-6" | "cat-7" | "cat-8" | "brand-10" | "brand-20" | "brand-30" | "brand-40" | "brand-50" | "brand-60" | "brand-70" | "brand-80" | "brand-90" | "brand-100" | "brand-110" | "brand-120" | "brand-130" | "brand-140" | "brand-150" | "brand-160";
/** Every dimension token (spacing, radius, chamfer, angle, line width, size). */
export type SizeName = "space-1" | "space-2" | "space-3" | "space-4" | "space-6" | "space-8" | "space-12" | "space-16" | "space-24" | "radius-0" | "radius-xs" | "radius-s" | "radius-m" | "radius-l" | "radius-1" | "chamfer-s" | "chamfer-m" | "chamfer-l" | "angle-edge" | "slope" | "hairline" | "focus-width" | "focus-offset" | "control-s" | "control-m" | "control-l" | "icon-s" | "icon-m" | "icon-stroke" | "chevron" | "status-mark" | "sidebar-w";
export type ShadowName = "shadow-overlay";
export type TypeName = "display" | "title" | "heading" | "subheading" | "body" | "body-small" | "label" | "code" | "version" | "app-title" | "app-heading" | "app-body" | "app-label" | "app-caption" | "app-mono";
export interface TypeStyle { family: "sans" | "mono"; size: string; lineHeight: string; weight: number; tracking?: string }
export declare const tokens: {
  color: Record<ColorName, { light: string; dark: string }>;
  size: Record<SizeName, string>;
  /** Box shadows with the theme's colour, as CSS writes them. */
  shadow: Record<ShadowName, { light: string; dark: string }>;
  type: Record<TypeName, TypeStyle>;
};
/** The 16 ANSI colours in index order (black … bright white) for each theme. */
export declare const ansi: { light: string[]; dark: string[] };
/** Fluent UI brand ramp, steps 10 to 160. */
export declare const brandRamp: Record<10 | 20 | 30 | 40 | 50 | 60 | 70 | 80 | 90 | 100 | 110 | 120 | 130 | 140 | 150 | 160, string>;
