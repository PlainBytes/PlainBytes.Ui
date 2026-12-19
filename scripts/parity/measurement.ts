// What both sides measure, in the same shape: web.ts fills it from Chromium, PlainBytes.Ui.Avalonia.Parity from Avalonia.
// All positions are in CSS pixels from the top left of the page.

export type Theme = 'light' | 'dark';
export const THEMES: Theme[] = ['light', 'dark'];

/** Red, green and blue from 0 to 255, and alpha from 0 to 1, with every opacity above it counted in. */
export type Rgba = [number, number, number, number];

export type Rect = { x: number; y: number; w: number; h: number };
export type Edge = { width: number; colour: Rgba };
export type Shadow = { inset: boolean; x: number; y: number; blur: number; spread: number; colour: Rgba };

type Common = Rect & {
  /** The item this belongs to: the nearest one around it, or null for what is painted outside every item. */
  item: number | null;
  /** The element or control, for messages. */
  source: string;
  /** Whether something around it clips part of it. */
  cut: boolean;
};

/** A filled or outlined rectangle. Edges and corners go clockwise, edges from the top and corners from the top left. */
export type Box = Common & { kind: 'box'; fill: Rgba | null; edges: Edge[]; radius: number[]; shadows: Shadow[] };

/** Text of one style on one line, without the spaces around it. Its y and h are not comparable, so use the baseline. */
export type Text = Common & {
  kind: 'text'; text: string; baseline: number; colour: Rgba; size: number; weight: number; family: string; italic: boolean; underline: boolean;
  /** The paragraph it is in, so pieces of one paragraph can be joined. */
  block: number;
};

/** An icon: its box and the colours in it, never its shape. */
export type Icon = Common & { kind: 'icon'; colours: Rgba[] };

export type Thing = Box | Text | Icon;

export type Item = { name: string; parent: number | null };

/** Everything that is painted in one state, with where each item is. */
export type Shot = { state: string; frames: Rect[]; things: Thing[] };

export type Measurement = {
  items: Item[];
  shots: Shot[];
  /** What the side paints in a way that can't be measured. */
  problems: string[];
};

/** What to measure: a preview or a fixture, on a page of this size. */
export type Page = { name: string; html: string; items: string; width: number; height: number };
