import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readdirSync, readFileSync } from 'node:fs';
import { join, posix } from 'node:path';

const root = join(import.meta.dirname, '..');
const manifest = JSON.parse(readFileSync(join(root, 'packages/ui/package.json'), 'utf8'));

// What npm would publish, not what is in the folder.
const [{ files }] = JSON.parse(
  execFileSync('npm', ['pack', '--dry-run', '--json', '-w', 'packages/ui'], { cwd: root, encoding: 'utf8' }),
) as [{ files: { path: string }[] }];
const packed = new Set(files.map((file) => file.path));

function missing(paths: string[]): string[] {
  return paths.filter((path) => !packed.has(path));
}

// The other copy of this list is PACKAGE_PATHS in scripts/style-skills.test.ts of PlainBytes.Marketplace.
const SKILL_PATHS = [
  'package.json',
  'assets/logos/favicon.png',
  'assets/logos/plain-bytes-logo.png',
  'assets/marks/system-extensions.png',
  'dist/components.css',
  'dist/fonts.css',
  'dist/tokens.css',
  'dist/tokens.json',
  'rules/README.md',
  'rules/apps.md',
];

test('the npm tarball holds every fixed path the marketplace skills read', () => {
  assert.deepEqual(missing(SKILL_PATHS), []);
});

test('the npm tarball holds the preview and guidelines of every component', () => {
  const components = readdirSync(join(root, 'components'), { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name);
  assert.ok(components.includes('Button'));
  assert.deepEqual(missing(components.map((name) => `components/${name}/preview.html`)), []);
  // Cover has no guidelines.
  const documented = components.filter((name) => name !== 'Cover');
  assert.deepEqual(missing(documented.map((name) => `components/${name}/README.md`)), []);
});

test('the npm tarball holds every font that fonts.css loads', () => {
  const css = readFileSync(join(root, 'packages/ui/dist/fonts.css'), 'utf8');
  const fonts = [...css.matchAll(/url\(["']?([^"')]+)["']?\)/g)].map((match) => posix.join('dist', match[1]));
  assert.ok(fonts.length > 0);
  assert.deepEqual(missing(fonts), []);
});

test('the exports the marketplace skills use point to files in the npm tarball', () => {
  const targets = ['./fonts.css', './tokens.css', './components.css', './tokens.json'].map((name) => {
    const target = manifest.exports[name];
    assert.equal(typeof target, 'string', `${name} should be exported`);
    return posix.normalize(target);
  });
  assert.deepEqual(missing(targets), []);
});
