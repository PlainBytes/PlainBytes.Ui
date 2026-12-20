// Checks that the packed npm and NuGet packages have the version in packages/ui/package.json.
// For a release it also checks the tag and the changelog. It needs tar and unzip.
// Usage: node scripts/check-packages.ts <folder> [--tag <tag>]. An empty tag counts as none.
import { execFileSync } from 'node:child_process';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';

const NPM_ID = '@plainbytes/ui';
const NUGET_ID = 'PlainBytes.Ui.Avalonia';

type Package = { id?: string; version?: string };

function readNpm(file: string): Package {
  const { name, version } = JSON.parse(execFileSync('tar', ['-xzOf', file, 'package/package.json'], { encoding: 'utf8' }));
  return { id: name, version };
}

function readNuGet(file: string): Package {
  const nuspec = execFileSync('unzip', ['-p', file, '*.nuspec'], { encoding: 'utf8' });
  return { id: /<id>([^<]*)<\/id>/.exec(nuspec)?.[1], version: /<version>([^<]*)<\/version>/.exec(nuspec)?.[1] };
}

/** Says what is wrong with the packages in the folder. The list is empty when they can be published. */
export function checkPackages(folder: string, expected: { version: string; changelog: string; tag?: string }): string[] {
  const { version, changelog, tag } = expected;
  const problems: string[] = [];
  const names = readdirSync(folder);

  for (const [extension, id, read] of [['.tgz', NPM_ID, readNpm], ['.nupkg', NUGET_ID, readNuGet]] as const) {
    const found = names.filter((name) => name.endsWith(extension)).sort();
    if (found.length !== 1) {
      problems.push(`Expected one ${extension} file in ${folder}, found ${found.length ? found.join(', ') : 'none'}.`);
      continue;
    }
    const actual = read(join(folder, found[0]));
    if (actual.id !== id) problems.push(`${found[0]} holds ${actual.id}, expected ${id}.`);
    if (actual.version !== version) problems.push(`${id} is ${actual.version}, but packages/ui/package.json says ${version}.`);
  }

  if (tag) {
    // npm refuses a pre-release without a tag of its own, after NuGet has already taken it.
    if (version.includes('-')) problems.push(`${version} is a pre-release, which this release can't publish to npm.`);
    if (tag !== `v${version}`) problems.push(`The tag is ${tag}, expected v${version} from packages/ui/package.json.`);
    if (!changelog.split(/\r?\n/).includes(`## ${version}`)) problems.push(`CHANGELOG.md has no "## ${version}" section.`);
  }
  return problems;
}

if (import.meta.main) {
  const { values, positionals } = parseArgs({ options: { tag: { type: 'string' } }, allowPositionals: true });
  if (positionals.length !== 1) {
    console.error('Usage: node scripts/check-packages.ts <folder> [--tag <tag>]');
    process.exit(1);
  }
  const read = (path: string) => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
  const { version } = JSON.parse(read('packages/ui/package.json'));
  const problems = checkPackages(positionals[0], { version, changelog: read('CHANGELOG.md'), tag: values.tag });
  for (const problem of problems) console.error(problem);
  if (problems.length) process.exit(1);
  console.log(`${NPM_ID} and ${NUGET_ID} are both ${version}.`);
}
