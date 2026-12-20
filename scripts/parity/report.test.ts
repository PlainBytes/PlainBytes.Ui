import { test } from 'node:test';
import assert from 'node:assert/strict';
import { pairPage, reportPage } from './report.ts';

test('the report shows both themes of each component and what differs', () => {
  const html = reportPage([{ name: 'Button', problems: [] }, { name: 'Tag', problems: ['Tag, light: text "a" is <b> & c'] }]);
  for (const file of ['Button-light.png', 'Button-dark.png', 'Tag-light.png', 'Tag-dark.png']) assert.ok(html.includes(`<img src="${file}"`), file);
  assert.ok(html.includes('1 of 2 components differ.'));
  assert.ok(html.includes('<li>Tag, light: text &quot;a&quot; is &lt;b> &amp; c</li>'));
  assert.equal(html.match(/No differences\./g)?.length, 1);
});

test('the report says so when nothing differs', () => {
  assert.ok(reportPage([{ name: 'Button', problems: [] }]).includes('All 1 components look the same.'));
});

test('a pair has the web on the left and Avalonia on the right', () => {
  const html = pairPage('Button', 'dark', Buffer.from('web'), Buffer.from('avalonia'));
  const [web, avalonia] = ['web', 'avalonia'].map((s) => html.indexOf(Buffer.from(s).toString('base64')));
  assert.ok(web > 0 && avalonia > web);
  assert.ok(html.indexOf('Button, dark: web') < html.indexOf('Button, dark: Avalonia'));
});
