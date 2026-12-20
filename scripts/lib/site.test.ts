import { after, test } from 'node:test';
import assert from 'node:assert/strict';
import { appendFileSync, cpSync, mkdirSync, mkdtempSync, readdirSync, rmSync, symlinkSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { build } from '../build.ts';
import { buildSite } from './site.ts';

const repo = new URL('../../', import.meta.url).pathname;
const SKIP = new Set(['node_modules', '.git', '.superpowers', 'test-results', 'playwright-report']);
// What builds write. Another test or a .NET build may be replacing these files while they are copied.
const BUILT = /^(site\/(dist|node_modules|\.astro|\.test-dist-[^/]*|public\/ui)|avalonia\/(artifacts|(.*\/)?(bin|obj)))(\/|$)/;

/** A repo copy whose node_modules links everything from the real one, except @plainbytes/ui → the copy's own package. */
function freshCopy(): string {
  const dir = mkdtempSync(join(tmpdir(), 'pb-ui-site-'));
  after(() => rmSync(dir, { recursive: true, force: true }));
  cpSync(repo, dir, { recursive: true, filter: (src) => {
    const rel = src.slice(repo.length);
    return !SKIP.has(rel.split('/')[0]) && !BUILT.test(rel);
  } });
  mkdirSync(join(dir, 'node_modules/@plainbytes'), { recursive: true });
  for (const entry of readdirSync(join(repo, 'node_modules'))) {
    if (entry !== '@plainbytes') symlinkSync(join(repo, 'node_modules', entry), join(dir, 'node_modules', entry));
  }
  symlinkSync(join(dir, 'packages/ui'), join(dir, 'node_modules/@plainbytes/ui'));
  return dir;
}

test('building the site leaves a stale package stale', async () => {
  const dir = freshCopy();
  appendFileSync(join(dir, 'packages/ui/dist/components.css'), '.hand-edit { color: red; }\n');
  buildSite(dir, { base: '/', outDir: join(dir, 'out') });
  assert.ok((await build(dir, { check: true })).stale.includes('packages/ui/dist/components.css'));
});
