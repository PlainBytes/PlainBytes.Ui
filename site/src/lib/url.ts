/** A site path under the configured base: `href('tokens/')` → `/PlainBytes.Ui/tokens/`. */
export function href(path: string): string {
  const base = import.meta.env.BASE_URL.replace(/\/$/, '');
  return `${base}/${path.replace(/^\//, '')}`;
}
