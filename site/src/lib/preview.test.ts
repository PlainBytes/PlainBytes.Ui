import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { previewDocument } from './preview.ts';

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
