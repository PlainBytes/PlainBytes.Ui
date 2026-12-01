// The components that have a preview, with their card markers, read from the repo.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseCard, type Card } from '../site/src/lib/cards.ts';

const root = new URL('../components/', import.meta.url).pathname;

export const components: (Card & { name: string })[] = readdirSync(root)
  .filter((n) => existsSync(join(root, n, 'preview.html')))
  .sort()
  .map((name) => ({ name, ...parseCard(readFileSync(join(root, name, 'preview.html'), 'utf8')) }));
