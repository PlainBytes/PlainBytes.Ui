// Indexes the built catalogue with Pagefind, writing the bundle to <outDir>/pagefind/.
// Reads OUT_DIR like astro.config.mjs does, relative to the site folder. Pagefind has no dev server
// mode, so under `astro dev` the search box reports that search is not available.
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import * as pagefind from 'pagefind';

const site = fileURLToPath(new URL('../', import.meta.url));
const outDir = resolve(site, process.env.OUT_DIR ?? './dist');

function fail(errors: string[]): never {
  console.error(`pagefind: ${errors.join('\n')}`);
  process.exit(1);
}

const { index, errors } = await pagefind.createIndex();
if (!index) fail(errors);
const added = await index.addDirectory({ path: outDir });
if (added.errors.length) fail(added.errors);
const written = await index.writeFiles({ outputPath: resolve(outDir, 'pagefind') });
if (written.errors.length) fail(written.errors);
await pagefind.close();
console.log(`wrote the Pagefind index to ${written.outputPath}`);
