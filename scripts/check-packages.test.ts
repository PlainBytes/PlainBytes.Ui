import { test, type TestContext } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { checkPackages } from './check-packages.ts';

const expected = { version: '1.2.3', changelog: '# Changelog\n\n## 1.2.3\n\n- A change.\n\n## 1.2.2\n' };

/** A folder with a small npm tarball and NuGet package. A version of null leaves that package out. */
function pack(t: TestContext, versions: { npm?: string | null; nuget?: string | null } = {}): string {
  const { npm = '1.2.3', nuget = '1.2.3' } = versions;
  const work = mkdtempSync(join(tmpdir(), 'check-packages-'));
  t.after(() => rmSync(work, { recursive: true }));
  const folder = join(work, 'packed');
  mkdirSync(folder);
  mkdirSync(join(work, 'package'));
  if (npm !== null) {
    writeFileSync(join(work, 'package/package.json'), JSON.stringify({ name: '@plainbytes/ui', version: npm }));
    execFileSync('tar', ['-czf', join(folder, 'ui.tgz'), '-C', work, 'package']);
  }
  if (nuget !== null) {
    const nuspec = `<package><metadata><id>PlainBytes.Ui.Avalonia</id><version>${nuget}</version></metadata></package>`;
    writeFileSync(join(work, 'PlainBytes.Ui.Avalonia.nuspec'), nuspec);
    execFileSync('zip', ['-q', join(folder, 'ui.nupkg'), 'PlainBytes.Ui.Avalonia.nuspec'], { cwd: work });
  }
  return folder;
}

test('packages at the expected version pass, with the tag, an empty tag or none', (t) => {
  const folder = pack(t);
  assert.deepEqual(checkPackages(folder, expected), []);
  assert.deepEqual(checkPackages(folder, { ...expected, tag: 'v1.2.3' }), []);
  assert.deepEqual(checkPackages(folder, { ...expected, changelog: '', tag: '' }), []);
});

test('an npm package with another version fails', (t) => {
  assert.deepEqual(checkPackages(pack(t, { npm: '1.2.2' }), expected), [
    '@plainbytes/ui is 1.2.2, but packages/ui/package.json says 1.2.3.',
  ]);
});

test('a NuGet package with another version fails', (t) => {
  assert.deepEqual(checkPackages(pack(t, { nuget: '1.2.2' }), expected), [
    'PlainBytes.Ui.Avalonia is 1.2.2, but packages/ui/package.json says 1.2.3.',
  ]);
});

test('every version that differs is named', (t) => {
  assert.equal(checkPackages(pack(t, { npm: '1.0.0', nuget: '1.1.0' }), { ...expected, tag: 'v2.0.0' }).length, 3);
});

test('a tag with another version fails', (t) => {
  assert.deepEqual(checkPackages(pack(t), { ...expected, tag: 'v1.3.0' }), [
    'The tag is v1.3.0, expected v1.2.3 from packages/ui/package.json.',
  ]);
});

test('a tag without its v fails', (t) => {
  assert.deepEqual(checkPackages(pack(t), { ...expected, tag: '1.2.3' }), [
    'The tag is 1.2.3, expected v1.2.3 from packages/ui/package.json.',
  ]);
});

test('a pre-release packs, but fails as a release', (t) => {
  const version = '1.2.3-beta.1';
  const folder = pack(t, { npm: version, nuget: version });
  const beta = { version, changelog: `## ${version}\n` };
  assert.deepEqual(checkPackages(folder, beta), []);
  assert.deepEqual(checkPackages(folder, { ...beta, tag: `v${version}` }), [
    "1.2.3-beta.1 is a pre-release, which this release can't publish to npm.",
  ]);
});

test('a release without its changelog section fails', (t) => {
  assert.deepEqual(checkPackages(pack(t), { ...expected, changelog: '## 1.2.30\n\n## Unreleased\n', tag: 'v1.2.3' }), [
    'CHANGELOG.md has no "## 1.2.3" section.',
  ]);
});

test('a missing package fails', (t) => {
  const folder = pack(t, { nuget: null });
  assert.deepEqual(checkPackages(folder, expected), [`Expected one .nupkg file in ${folder}, found none.`]);
});

test('a second package fails, because the release would not know which to publish', (t) => {
  const folder = pack(t);
  writeFileSync(join(folder, 'old.tgz'), '');
  assert.deepEqual(checkPackages(folder, expected), [`Expected one .tgz file in ${folder}, found old.tgz, ui.tgz.`]);
});
