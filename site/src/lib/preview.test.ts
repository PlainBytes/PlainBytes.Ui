import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { previewDocument, previewMarkup } from './preview.ts';

const preview = (name: string) => readFileSync(new URL(`../../../components/${name}/preview.html`, import.meta.url), 'utf8');

test('previewDocument sets the theme and injects stylesheets', () => {
  const doc = previewDocument(preview('Button'), 'dark', ['/a.css', '/b.css']);
  assert.ok(doc.startsWith('<!doctype html>'), doc.slice(0, 40));
  assert.match(doc, /<html lang="en" data-theme="dark">/);
  const head = doc.slice(0, doc.indexOf('</head>'));
  assert.match(head, /<link rel="stylesheet" href="\/a\.css">\s*<link rel="stylesheet" href="\/b\.css">/);
  assert.doesNotMatch(doc, /@dsCard/);
});

test('previewDocument keeps a working script', () => {
  const doc = previewDocument(preview('SplitView'), 'light', []);
  assert.match(doc, /<html lang="en" data-theme="light">/);
  assert.match(doc, /setPointerCapture/);
});

test('previewDocument adds a head to a document without one', () => {
  const doc = previewDocument('<!-- @dsCard height=100 -->\n<!doctype html>\n<html><body class="pb">x</body></html>', 'light', ['/t.css']);
  assert.match(doc, /<head>[\s\S]*<link rel="stylesheet" href="\/t\.css">[\s\S]*<\/head>/);
});

test('previewDocument points repo asset paths at the given assets folder', () => {
  const html = '<!doctype html>\n<html><head></head><body><img src="../../assets/logos/plain-bytes-logo.png"></body></html>';
  const doc = previewDocument(html, 'light', [], '/base/ui/assets/');
  assert.match(doc, /src="\/base\/ui\/assets\/logos\/plain-bytes-logo\.png"/);
});

test('no component preview uses an artifact-only blob url', () => {
  for (const name of ['ProjectCard', 'SiteHeader']) assert.doesNotMatch(preview(name), /\/_blob\//, name);
});

test('previewDocument gives the page a language when it has none', () => {
  assert.match(previewDocument('<html><head></head><body></body></html>', 'light', []), /<html lang="en" data-theme="light">/);
  assert.match(previewDocument('<html lang="de"><head></head><body></body></html>', 'dark', []), /<html lang="de" data-theme="dark">/);
});

test('previewMarkup keeps only the body contents', () => {
  const markup = previewMarkup(preview('Button'));
  assert.ok(markup.startsWith('<div style="display:flex'), markup.slice(0, 40));
  assert.ok(markup.endsWith('</div>'), markup.slice(-40));
  for (const gone of ['@dsCard', '<!doctype', '<head', '<body', '</body>', '<html', '<script']) assert.ok(!markup.toLowerCase().includes(gone.toLowerCase()), gone);
});

test('previewMarkup drops every script and the blank lines they leave', () => {
  assert.doesNotMatch(previewMarkup(preview('SplitView')), /<script|setPointerCapture/);
  assert.doesNotMatch(previewMarkup(preview('InstallLine')), /<script|clipboard/);
  assert.equal(previewMarkup('<body>\n<p>x</p>\n\n<script>/* static */</script>\n\n<script type="module">\nrun();\n</script>\n\n<p>y</p>\n</body>'), '<p>x</p>\n\n<p>y</p>');
});

test('previewMarkup dedents and trims trailing whitespace', () => {
  const html = '<!-- @dsCard height=1 -->\n<!doctype html>\n<html><head><title>t</title></head>\n<body class="pb">\n\n    <div>  \n      <p>x</p>\t\n\n    </div>\n  \n</body></html>';
  assert.equal(previewMarkup(html), '<div>\n  <p>x</p>\n\n</div>');
  assert.equal(previewMarkup('<body>\n<p>x</p>\n\n\n\n<p>y</p>\n</body>'), '<p>x</p>\n\n<p>y</p>');
});

test('previewMarkup handles a document without a body', () => {
  assert.equal(previewMarkup('<!doctype html>\n<html><head><title>t</title></head>\n  <p>x</p>\n</html>'), '<p>x</p>');
  assert.equal(previewMarkup(''), '');
});

test('previewMarkup drops scripts with spaced or upper-case end tags', () => {
  assert.equal(previewMarkup('<body>\n<p>x</p>\n<SCRIPT>a()</script >\n<script>b()</SCRIPT\n>\n<p>y</p>\n</body>'), '<p>x</p>\n\n<p>y</p>');
  assert.equal(previewMarkup('<body>\n<p>x</p>\n<scripts-list></scripts-list>\n</body>'), '<p>x</p>\n<scripts-list></scripts-list>');
  assert.equal(previewMarkup('<body>\n<p>x</p>\n<script>never closed\n</body>'), '<p>x</p>');
});

