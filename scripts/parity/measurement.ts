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
  /** What everything around it leaves in sight. Missing when nothing clips. */
  clip?: Rect | null;
};

/** A filled or outlined rectangle. Edges and corners go clockwise, edges from the top and corners from the top left. */
export type Box = Common & {
  kind: 'box'; fill: Rgba | null; edges: Edge[]; radius: number[]; shadows: Shadow[];
  /** The outline that the CSS draws around what has the focus. Only for messages. */
  ring?: boolean;
};

/** Text of one style on one line, without the spaces around it. Its y and h are not comparable, so use the baseline. */
export type Text = Common & {
  kind: 'text'; text: string; baseline: number; colour: Rgba; size: number; weight: number; family: string; italic: boolean; underline: boolean;
  /** The paragraph it is in, so pieces of one paragraph can be joined. */
  block: number;
};

/** An icon: its box, the colours in it and how much of it is drawn, never its shape. */
export type Icon = Common & {
  kind: 'icon'; colours: Rgba[];
  /** A control that draws itself, so only the colour it was given is known. */
  drawing?: boolean;
  /** The part of the box that the drawing covers. Missing when it can't be read, or in a state other than at rest. */
  ink?: Rect;
};

export type Thing = Box | Text | Icon;

export type Item = {
  name: string;
  parent: number | null;
  enabled: boolean;
  /** How many things in it the keyboard stops at, itself included, but not the rows of a menu. */
  stops: number;
  /** How many rows of a menu it holds, itself included. The sides stop at those in another way: the arrow keys move in a menu on Avalonia. */
  rows: number;
  /** The accessible names set on it and in it. */
  labels: string[];
};

/** Everything that is painted in one state, in the order it is painted, with where each item is. At rest it is about the page, and else about one item. */
export type Shot = { item: number | null; state: string; frames: Rect[]; things: Thing[] };

export type Measurement = {
  items: Item[];
  shots: Shot[];
  /** The accessible names outside the items. */
  labels: string[];
  /** What the side paints in a way that can't be measured. */
  problems: string[];
};

/** What to measure: a preview and its sample, or a pair of fixtures, on a page of this size. */
export type Page = { fixture?: string; name: string; html: string; items: string; width: number; height: number };
