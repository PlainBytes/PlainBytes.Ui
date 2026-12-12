// Serves site/dist for the Playwright tests: static files, directory index.html, 404 otherwise.
// The site is served under a base path, like GitHub Pages serves it; build it with the same BASE.
// Usage: node scripts/serve.ts [port] [base]
import { createReadStream, existsSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, join, normalize } from 'node:path';

const root = new URL('../site/dist/', import.meta.url).pathname;
const port = Number(process.argv[2] ?? 4329);
const base = process.argv[3] ?? '/';
const TYPES: Record<string, string> = {
  '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'text/javascript', '.json': 'application/json',
  '.png': 'image/png', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.ico': 'image/x-icon',
};

createServer((req, res) => {
  const path = normalize(decodeURIComponent(new URL(req.url ?? '/', 'http://x').pathname));
  let file = path.startsWith(base) ? join(root, path.slice(base.length)) : '';
  if (file && !file.startsWith(root)) file = root;
  if (file && existsSync(file) && statSync(file).isDirectory()) file = join(file, 'index.html');
  if (!file || !existsSync(file)) {
    res.writeHead(404, { 'Content-Type': 'text/plain' }).end('Not found');
    return;
  }
  res.writeHead(200, { 'Content-Type': TYPES[extname(file)] ?? 'application/octet-stream' });
  createReadStream(file).pipe(res);
}).listen(port, '127.0.0.1', () => console.log(`serving site/dist on http://127.0.0.1:${port}${base}`));
