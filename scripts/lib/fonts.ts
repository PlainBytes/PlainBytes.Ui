// Picks the Latin and Latin Extended font files out of the Fontsource packages and writes their @font-face rules.
// Archivo ships as its variable font (weight axis 100–900), because the guide uses weight 650.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

type Source = { family: string; pkg: string; css: string; licence: string; weights: string[] };

const SOURCES: Source[] = [
  { family: 'Archivo', pkg: '@fontsource-variable/archivo', css: 'wght.css', licence: 'OFL-Archivo.txt', weights: ['100 900'] },
  { family: 'JetBrains Mono', pkg: '@fontsource/jetbrains-mono', css: '400.css', licence: 'OFL-JetBrainsMono.txt', weights: ['400'] },
  { family: 'JetBrains Mono', pkg: '@fontsource/jetbrains-mono', css: '500.css', licence: 'OFL-JetBrainsMono.txt', weights: ['500'] },
];
const SUBSETS = ['latin-ext', 'latin'];

/** `from` is relative to the repo root; `to` is relative to packages/ui/fonts/. */
export function fontFaces(root: string): { files: { from: string; to: string }[]; css: string } {
  const files = new Map<string, string>();
  const faces: string[] = [];
  for (const s of SOURCES) {
    const dir = join('node_modules', s.pkg);
    files.set(s.licence, join(dir, 'LICENSE'));
    const source = readFileSync(join(root, dir, s.css), 'utf8');
    for (const block of source.split('@font-face').slice(1)) {
      const file = /url\(\.\/files\/([^)]+\.woff2)\)/.exec(block)?.[1];
      const range = /unicode-range: ([^;]+);/.exec(block)?.[1];
      if (!file || !range || !SUBSETS.some((sub) => file.includes(`-${sub}-`))) continue;
      files.set(file, join(dir, 'files', file));
      faces.push(
        [
          '@font-face {',
          `  font-family: "${s.family}";`,
          '  font-style: normal;',
          '  font-display: swap;',
          `  font-weight: ${s.weights[0]};`,
          `  src: url("../fonts/${file}") format("woff2");`,
          `  unicode-range: ${range};`,
          '}',
        ].join('\n'),
      );
    }
  }
  return { files: [...files].map(([to, from]) => ({ from, to })), css: faces.join('\n\n') };
}
