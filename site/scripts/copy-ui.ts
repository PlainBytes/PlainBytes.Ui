// Mirrors the installed @plainbytes/ui stylesheets, fonts and logos into public/ui/, so preview pages
// (complete documents outside the bundler) can link them. Files are found through the package's exports.
import { cpSync, mkdirSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const out = fileURLToPath(new URL('../public/ui/', import.meta.url));
const tokensCss = fileURLToPath(import.meta.resolve('@plainbytes/ui/tokens.css'));
const pkg = dirname(dirname(tokensCss));
rmSync(out, { recursive: true, force: true });
mkdirSync(out, { recursive: true });
for (const f of ['fonts.css', 'tokens.css', 'components.css']) {
  cpSync(fileURLToPath(import.meta.resolve(`@plainbytes/ui/${f}`)), join(out, 'dist', f));
}
cpSync(join(pkg, 'fonts'), join(out, 'fonts'), { recursive: true });
cpSync(join(pkg, 'assets'), join(out, 'assets'), { recursive: true });
for (const f of ['favicon.png', 'plain-bytes-logo.png']) {
  cpSync(fileURLToPath(import.meta.resolve(`@plainbytes/ui/assets/logos/${f}`)), join(out, f));
}
console.log(`copied @plainbytes/ui styles and fonts to ${out}`);
