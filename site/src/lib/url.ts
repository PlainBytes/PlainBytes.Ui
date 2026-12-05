/** A site path under the configured base: `href('tokens/')` → `/PlainBytes.Ui/tokens/`. */
export function href(path: string): string {
  const base = import.meta.env.BASE_URL.replace(/\/$/, '');
  return `${base}/${path.replace(/^\//, '')}`;
}

/** The project's pages on the PlainBytes site, which lists every PlainBytes project. */
export const PLAINBYTES = 'https://plainbytes.github.io/';
export const PROJECT_PAGE = `${PLAINBYTES}ui/`;
export const CHANGELOG = `${PLAINBYTES}ui/changelog/`;
