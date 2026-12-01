// Turns a component's preview.html into a complete page: marker dropped, theme forced, stylesheets linked.
export type Theme = 'light' | 'dark';

/** `assetsBase` replaces the repo-relative `../../assets/` prefix previews use for logos and marks. */
export function previewDocument(html: string, theme: Theme, css: string[], assetsBase?: string): string {
  let doc = html.replace(/^\s*<!--\s*@dsCard[^>]*-->\s*/, '').replace(/^\s*<!doctype html>\s*/i, '');
  if (assetsBase) doc = doc.replaceAll('../../assets/', assetsBase);
  const links = css.map((href) => `<link rel="stylesheet" href="${href}">`).join('\n');
  doc = doc.replace(/<html([^>]*)>/i, (_m, attrs: string) => {
    const kept = attrs.replace(/\s*data-theme="[^"]*"/, '');
    const lang = /\blang=/.test(kept) ? '' : ' lang="en"';
    return `<html${kept}${lang} data-theme="${theme}">`;
  });
  if (/<\/head>/i.test(doc)) doc = doc.replace(/<\/head>/i, `${links}\n</head>`);
  else doc = doc.replace(/(<html[^>]*>)/i, `$1\n<head>\n<meta charset="utf-8">\n${links}\n</head>`);
  return `<!doctype html>\n${doc}`;
}
