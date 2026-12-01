// Builds only the catalogue site, against the package as committed: never rebuilds packages/ui,
// so a stale package stays visible to `npm run check`.
import { execFileSync } from 'node:child_process';

export function buildSite(root: string, opts: { base: string; outDir: string }): void {
  execFileSync('npm', ['run', 'build', '-w', 'site'], { cwd: root, env: { ...process.env, BASE: opts.base, OUT_DIR: opts.outDir }, stdio: 'pipe' });
}
