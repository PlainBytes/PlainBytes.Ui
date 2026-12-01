// Joins the shared base styles and each component's stylesheet, in the order components/order.json fixes.
import { readFile } from 'node:fs/promises';
import { join } from 'node:path';

/** `SplitView` → `split-view`: a component folder's stylesheet name. */
export function kebab(name: string): string {
  return name.replace(/(?<!^)([A-Z])/g, '-$1').toLowerCase();
}

/** Path of an order.json entry: a `styles/…` path as given, else the component's own stylesheet. */
export function entryPath(entry: string): string {
  return entry.startsWith('styles/') ? entry : `components/${entry}/${kebab(entry)}.css`;
}

export async function concatCss(root: string): Promise<string> {
  const order: string[] = JSON.parse(await readFile(join(root, 'components/order.json'), 'utf8'));
  const parts = await Promise.all(order.map((e) => readFile(join(root, entryPath(e)), 'utf8')));
  return parts.map((p) => p.trim()).join('\n\n') + '\n';
}
