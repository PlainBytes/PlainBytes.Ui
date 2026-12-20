// Builds the @plainbytes/ui package contents and the generated files of PlainBytes.Ui.Avalonia from the repo sources.
// Usage: node scripts/build.ts [--check]
import { existsSync } from 'node:fs';
import { mkdir, readFile, readdir, rm, writeFile } from 'node:fs/promises';
import { dirname, join, relative } from 'node:path';
import { concatCss } from './lib/css.ts';
import { fontFaces } from './lib/fonts.ts';
import { ansiJson, tokensAvalonia, tokensAvaloniaPackage, tokensCss, tokensModule, versionProps, type Tokens } from './lib/tokens.ts';

/** `path` is relative to the repo root. */
type Out = { path: string; content: string | Buffer };

const PKG = 'packages/ui';
const AVALONIA = 'avalonia/PlainBytes.Ui.Avalonia/Generated';
/** Folders that the build owns completely: anything there without a source is stale. */
const OWNED = [...['dist', 'rules', 'components', 'assets', 'fonts'].map((dir) => join(PKG, dir)), AVALONIA];

async function walk(dir: string): Promise<string[]> {
  if (!existsSync(dir)) return [];
  const entries = await readdir(dir, { withFileTypes: true, recursive: true });
  return entries.filter((e) => e.isFile()).map((e) => join(e.parentPath, e.name));
}

async function outputs(root: string): Promise<Out[]> {
  const version: string = JSON.parse(await readFile(join(root, PKG, 'package.json'), 'utf8')).version;
  const tokensText = await readFile(join(root, 'tokens.json'), 'utf8');
  const tokens: Tokens = JSON.parse(tokensText);
  const stamp = `@plainbytes/ui v${version} — generated, do not edit`;
  const mod = tokensModule(tokens, version);
  const fonts = fontFaces(root);
  const out: Out[] = [
    { path: 'dist/tokens.css', content: tokensCss(tokens, version) },
    { path: 'dist/components.css', content: `/* ${stamp}. PlainBytes components: load fonts.css and tokens.css first. */\n${await concatCss(root)}` },
    { path: 'dist/fonts.css', content: `/* ${stamp}. Archivo and JetBrains Mono, served from this package (SIL OFL 1.1). */\n${fonts.css}\n` },
    { path: 'dist/tokens.js', content: mod.js },
    { path: 'dist/tokens.d.ts', content: mod.dts },
    { path: 'dist/tokens.json', content: tokensText },
    { path: 'dist/tokens.avalonia.axaml', content: tokensAvalonia(tokens, version) },
    { path: 'dist/ansi.json', content: ansiJson(tokens) },
    { path: 'dist/search.js', content: `// ${stamp}.\n${await readFile(join(root, 'components/Search/search.js'), 'utf8')}` },
    { path: 'dist/search.d.ts', content: `// ${stamp}.\n${await readFile(join(root, 'components/Search/search.d.ts'), 'utf8')}` },
    { path: 'LICENSE', content: await readFile(join(root, 'LICENSE')) },
  ];
  for (const f of fonts.files) out.push({ path: `fonts/${f.to}`, content: await readFile(join(root, f.from)) });
  for (const file of await walk(join(root, 'rules'))) out.push({ path: relative(root, file), content: await readFile(file) });
  for (const file of await walk(join(root, 'assets'))) out.push({ path: relative(root, file), content: await readFile(file) });
  for (const file of await walk(join(root, 'components'))) {
    if (/\/(README\.md|preview\.html)$/.test(file)) out.push({ path: relative(root, file), content: await readFile(file) });
  }
  return [
    ...out.map((f) => ({ ...f, path: join(PKG, f.path) })),
    { path: join(AVALONIA, 'Tokens.axaml'), content: tokensAvaloniaPackage(tokens, version) },
    { path: join(AVALONIA, 'Version.props'), content: versionProps(version) },
  ];
}

const same = (a: Buffer, b: string | Buffer) => a.equals(typeof b === 'string' ? Buffer.from(b) : b);

export async function build(root: string, opts: { check: boolean }): Promise<{ written: string[]; stale: string[] }> {
  const files = await outputs(root);
  const expected = new Set(files.map((f) => f.path));
  const written: string[] = [];
  const stale: string[] = [];
  for (const f of files) {
    const rel = f.path;
    const abs = join(root, rel);
    const current = await readFile(abs).catch(() => undefined);
    if (current && same(current, f.content)) continue;
    if (opts.check) {
      stale.push(rel);
      continue;
    }
    await mkdir(dirname(abs), { recursive: true });
    await writeFile(abs, f.content);
    written.push(rel);
  }
  for (const dir of OWNED) {
    for (const abs of await walk(join(root, dir))) {
      const rel = relative(root, abs);
      if (expected.has(rel)) continue;
      stale.push(rel);
      if (!opts.check) await rm(abs);
    }
  }
  if (!opts.check) {
    for (const dir of OWNED) await removeEmptyDirs(join(root, dir));
  }
  return { written, stale: opts.check ? stale : [] };
}

async function removeEmptyDirs(dir: string): Promise<boolean> {
  if (!existsSync(dir)) return true;
  const entries = await readdir(dir, { withFileTypes: true });
  let empty = true;
  for (const e of entries) {
    if (e.isDirectory()) {
      if (await removeEmptyDirs(join(dir, e.name))) await rm(join(dir, e.name), { recursive: true });
      else empty = false;
    } else empty = false;
  }
  return empty;
}

if (import.meta.main) {
  const check = process.argv.includes('--check');
  const root = new URL('../', import.meta.url).pathname;
  try {
    const { written, stale } = await build(root, { check });
    for (const p of written) console.log(`wrote: ${p}`);
    for (const p of stale) console.error(`stale: ${p}`);
    if (stale.length) {
      console.error('Generated files are out of date: run npm run build');
      process.exit(1);
    }
    if (!check && !written.length) console.log('Everything up to date.');
  } catch (e) {
    console.error((e as Error).message);
    process.exit(1);
  }
}
