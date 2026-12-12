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

/** The component markup a preview shows: the body's contents without scripts (catalogue demo code), dedented, trailing whitespace trimmed, runs of blank lines collapsed to one. */
export function previewMarkup(html: string): string {
  let doc = html.replace(/^\s*<!--\s*@dsCard[^>]*-->\s*/, '').replace(/^\s*<!doctype html>\s*/i, '');
  const body = /<body\b[^>]*>([\s\S]*?)<\/body>/i.exec(doc);
  if (body) doc = body[1];
  else doc = doc.replace(/<head\b[\s\S]*?<\/head>/i, '').replace(/<\/?html\b[^>]*>/gi, '');
  doc = withoutScripts(doc);
  const lines = doc.split(/\r?\n/).map((line) => line.trimEnd()).filter((line, i, all) => line || all[i - 1]);
  while (lines.length && !lines[0]) lines.shift();
  while (lines.length && !lines.at(-1)) lines.pop();
  const indent = Math.min(...lines.filter(Boolean).map((line) => /^[ \t]*/.exec(line)![0].length));
  return lines.map((line) => line.slice(Number.isFinite(indent) ? indent : 0)).join('\n');
}

/** Drops every <script> element, from its start tag to the next `</script` and the `>` after it. An unclosed script runs to the end. */
function withoutScripts(html: string): string {
  const lower = html.toLowerCase();
  let out = '';
  let at = 0;
  for (;;) {
    let start = lower.indexOf('<script', at);
    while (start >= 0 && /[\w-]/.test(lower[start + 7] ?? '')) start = lower.indexOf('<script', start + 7);
    if (start < 0) return out + html.slice(at);
    out += html.slice(at, start);
    const close = lower.indexOf('</script', start + 7);
    if (close < 0) return out;
    const end = lower.indexOf('>', close);
    if (end < 0) return out;
    at = end + 1;
  }
}
