import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { appendFileSync, cpSync, existsSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { build } from './build.ts';

const repo = new URL('../', import.meta.url).pathname;
const SKIP = new Set(['node_modules', '.git', '.superpowers', 'dist', 'site', 'test-results', 'playwright-report']);
const copies: string[] = [];
let tmp = '';

/** A copy of the repo's sources (no build output) with node_modules linked in. */
function freshCopy(): string {
  const dir = mkdtempSync(join(tmpdir(), 'pb-ui-build-'));
  copies.push(dir);
  cpSync(repo, dir, { recursive: true, filter: (src) => !SKIP.has(src.slice(repo.length).split('/')[0]) && !src.includes('/packages/ui/dist') && !/\/avalonia\/(artifacts|.*\/(bin|obj|Generated))$/.test(src) });
  for (const d of ['rules', 'components', 'assets', 'fonts']) rmSync(join(dir, 'packages/ui', d), { recursive: true, force: true });
  symlinkSync(join(repo, 'node_modules'), join(dir, 'node_modules'));
  return dir;
}

before(async () => {
  tmp = freshCopy();
  await build(tmp, { check: false });
});

after(() => copies.forEach((dir) => rmSync(dir, { recursive: true, force: true })));

const ui = (p: string) => join(tmp, 'packages/ui', p);

test('build then check is clean', async () => {
  assert.deepEqual((await build(tmp, { check: true })).stale, []);
});

test('hand edit is caught', async () => {
  const dir = freshCopy();
  await build(dir, { check: false });
  appendFileSync(join(dir, 'packages/ui/dist/components.css'), '.x { color: red; }\n');
  assert.ok((await build(dir, { check: true })).stale.includes('packages/ui/dist/components.css'));
});

test('a copy whose source is gone is caught and removed', async () => {
  const dir = freshCopy();
  await build(dir, { check: false });
  rmSync(join(dir, 'components/Dialog'), { recursive: true });
  const order = JSON.parse(readFileSync(join(dir, 'components/order.json'), 'utf8')).filter((e: string) => e !== 'Dialog');
  execFileSync('node', ['-e', `require('fs').writeFileSync(${JSON.stringify(join(dir, 'components/order.json'))}, ${JSON.stringify(JSON.stringify(order))})`]);
  assert.ok((await build(dir, { check: true })).stale.includes('packages/ui/components/Dialog/README.md'));
  await build(dir, { check: false });
  assert.equal(existsSync(join(dir, 'packages/ui/components/Dialog')), false);
});

test('the Avalonia files are generated and checked', async () => {
  const dir = freshCopy();
  await build(dir, { check: false });
  const generated = (f: string) => `avalonia/PlainBytes.Ui.Avalonia/Generated/${f}`;
  const { version } = JSON.parse(readFileSync(join(dir, 'packages/ui/package.json'), 'utf8'));
  assert.ok(readFileSync(join(dir, generated('Version.props')), 'utf8').includes(`<Version>${version}</Version>`));
  for (const f of ['Tokens.axaml', 'Version.props']) appendFileSync(join(dir, generated(f)), ' ');
  writeFileSync(join(dir, generated('Old.axaml')), '');
  assert.deepEqual((await build(dir, { check: true })).stale, ['Tokens.axaml', 'Version.props', 'Old.axaml'].map(generated));
});

test('components.css has the stamp and no @import', () => {
  const css = readFileSync(ui('dist/components.css'), 'utf8');
  const { version } = JSON.parse(readFileSync(join(repo, 'packages/ui/package.json'), 'utf8'));
  assert.equal(css.split('\n')[0].includes(`@plainbytes/ui v${version} — generated, do not edit`), true);
  assert.doesNotMatch(css, /@import/);
  assert.match(css, /\.pb-split \{/);
});

test('fonts.css', () => {
  const css = readFileSync(ui('dist/fonts.css'), 'utf8');
  const faces = css.split('@font-face').slice(1);
  assert.ok(faces.some((f) => /font-family: "Archivo";/.test(f) && /font-weight: 100 900;/.test(f)));
  for (const w of ['400', '500']) assert.ok(faces.some((f) => /font-family: "JetBrains Mono";/.test(f) && f.includes(`font-weight: ${w};`)), w);
  for (const [, file] of css.matchAll(/url\("\.\.\/fonts\/([^"]+)"\)/g)) assert.ok(existsSync(ui(`fonts/${file}`)), file);
  assert.ok(faces.every((f) => /font-display: swap;/.test(f) && /unicode-range: U\+/.test(f)));
  assert.ok(existsSync(ui('fonts/OFL-Archivo.txt')));
  assert.ok(existsSync(ui('fonts/OFL-JetBrainsMono.txt')));
});

test('package contents', () => {
  const [pack] = JSON.parse(execFileSync('npm', ['pack', '--dry-run', '--json'], { cwd: ui(''), encoding: 'utf8' }));
  const files: string[] = pack.files.map((f: { path: string }) => f.path);
  for (const f of ['README.md', 'LICENSE', 'dist/tokens.css', 'dist/components.css', 'dist/tokens.d.ts', 'dist/search.js', 'dist/search.d.ts', 'rules/README.md', 'components/SplitView/README.md', 'components/SplitView/preview.html', 'assets/marks/whiphand.png', 'fonts/OFL-Archivo.txt'])
    assert.ok(files.includes(f), f);
  assert.equal(files.filter((f) => f.endsWith('.ts') && !f.endsWith('.d.ts')).length, 0);
  assert.equal(files.filter((f) => f.endsWith('.css') && f.startsWith('components/')).length, 0, 'component sources are not shipped');
});

test('LICENSE is the repo licence', () => {
  assert.equal(readFileSync(ui('LICENSE'), 'utf8'), readFileSync(join(tmp, 'LICENSE'), 'utf8'));
});

test('exports resolve', async () => {
  const mod = await import(pathToFileURL(ui('dist/tokens.js')).href);
  assert.equal(mod.tokens.color.indigo.light, '#4f46d8');
  const ansi = JSON.parse(readFileSync(ui('dist/ansi.json'), 'utf8'));
  assert.equal(ansi.dark.length, 16);
  const search = await import(pathToFileURL(ui('dist/search.js')).href);
  assert.equal(typeof search.initSearch, 'function');
});
