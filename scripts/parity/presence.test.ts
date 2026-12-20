import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { checkPresence } from './presence.ts';

const repo = new URL('../../', import.meta.url).pathname;
const THEME = 'avalonia/PlainBytes.Ui.Avalonia/Components/Chip.axaml';
const SAMPLE = 'avalonia/PlainBytes.Ui.Avalonia.Gallery/Samples/Chip.axaml';
const LIST = 'components/parity.json';

const matched = { status: 'matched', items: '.pb-chip' };
const chip: Record<string, string> = {
  [LIST]: JSON.stringify({ Chip: matched }),
  'components/Chip/chip.css': '.pb-chip { color: red; }\n.pb-chip--big:hover { width: 1px; }',
  'components/Chip/preview.html': '<!-- pb-chip--huge --><span class="pb-chip pb-chip--big">a</span>',
  [THEME]: '<Styles><Style Selector="^.big /template/ Border#Edge" /></Styles>',
  [SAMPLE]: '<Panel><Chip x:Name="A" Classes="big" /></Panel>',
};

/** The problems of a made-up repo: the matched Chip, with some files changed or, when undefined, left out. */
function problems(files: Record<string, string | undefined>): string[] {
  const root = mkdtempSync(join(tmpdir(), 'pb-parity-'));
  try {
    mkdirSync(join(root, 'components'));
    for (const [path, text] of Object.entries({ ...chip, ...files })) {
      if (text === undefined) continue;
      mkdirSync(dirname(join(root, path)), { recursive: true });
      writeFileSync(join(root, path), text);
    }
    return checkPresence(root);
  } finally {
    rmSync(root, { recursive: true });
  }
}

const list = (entries: Record<string, unknown>) => ({ [LIST]: JSON.stringify(entries) });
const css = (rule: string) => ({ 'components/Chip/chip.css': `${chip['components/Chip/chip.css']}\n${rule}` });
const theme = (selector: string) => ({ [THEME]: `<Styles><Style Selector="^.big" /><Style Selector="${selector}"><Setter /></Style></Styles>` });

test('the list covers everything in the repo', () => {
  assert.deepEqual(checkPresence(repo), []);
});

test('a component that is on both sides has no problems', () => {
  assert.deepEqual(problems({}), []);
});

test('a component, sample or theme without an entry is found', () => {
  assert.deepEqual(problems({ 'components/New/preview.html': '' }), ['New: components/New has no entry in components/parity.json']);
  assert.deepEqual(problems({ [SAMPLE.replace('Chip', 'New')]: '<Panel />' }), ['New: the gallery sample has no entry in components/parity.json']);
  assert.deepEqual(problems({ [THEME.replace('Chip', 'New')]: '<Styles />' }), ['New: avalonia/PlainBytes.Ui.Avalonia/Components/New.axaml belongs to no entry in components/parity.json']);
});

test('an entry with nothing behind it is found', () => {
  const others: Record<string, object> = {
    pending: { status: 'pending', issue: 1, reason: 'Later.' },
    'web only': { status: 'web only', reason: 'A page.' },
    skipped: { status: 'skipped', reason: 'Too big.' },
  };
  for (const [status, entry] of Object.entries(others)) assert.deepEqual(problems(list({ Chip: matched, Old: entry })), ["Old: components/Old doesn't exist"], status);
  assert.deepEqual(problems(list({ Chip: matched, Old: { status: 'avalonia only', reason: 'No such thing on the web.' } })), ["Old: avalonia/PlainBytes.Ui.Avalonia/Components/Old.axaml doesn't exist"]);
});

test('a matched component needs a preview folder, a theme and a sample', () => {
  assert.deepEqual(problems({ [SAMPLE]: undefined, 'components/Chip/chip.css': '', [THEME]: '' }), ['Chip: is matched, but has no gallery sample']);
  assert.deepEqual(problems({ [THEME]: undefined }), ["Chip: avalonia/PlainBytes.Ui.Avalonia/Components/Chip.axaml doesn't exist"]);
  assert.deepEqual(problems({ 'components/Chip/chip.css': undefined, 'components/Chip/preview.html': undefined }), ["Chip: components/Chip doesn't exist"]);
});

test('a component that is on Avalonia although the list says otherwise is found', () => {
  assert.deepEqual(problems(list({ Chip: { status: 'pending', issue: 1, reason: 'Later.' } })), ['Chip: is pending, but has a gallery sample. Make it matched']);
  assert.deepEqual(problems({ ...list({ Chip: { status: 'web only', reason: 'A page.' } }), [SAMPLE]: undefined }), ['Chip: is web only, but has an Avalonia theme']);
  assert.deepEqual(problems(list({ Chip: { status: 'avalonia only', reason: 'No such thing.' } })), ['Chip: is Avalonia only, but components/Chip exists']);
});

test('an entry needs a known status, a reason and no unknown fields', () => {
  assert.deepEqual(problems(list({ Chip: { ...matched, status: 'done' } })).slice(0, 1), ['Chip: the list entry has a wrong status']);
  assert.deepEqual(problems(list({ Chip: { status: 'matched' } })), ['Chip: a matched entry needs items, the selector of the parts to compare']);
  assert.deepEqual(problems(list({ Chip: { ...matched, thme: 'Chip' } })), ['Chip: the list entry has a wrong thme']);
  assert.deepEqual(problems({ ...list({ Chip: { status: 'pending' } }), [SAMPLE]: undefined }), ['Chip: a pending entry needs a reason', 'Chip: a pending entry needs an issue number']);
});

test('several components can share a theme file, and one can have several', () => {
  const files = { 'components/Pill/preview.html': '', [SAMPLE.replace('Chip', 'Pill')]: '<Panel />', [THEME.replace('Chip', 'Extra')]: '<Styles />' };
  assert.deepEqual(problems({ ...files, ...list({ Chip: { ...matched, theme: ['Chip', 'Extra'] }, Pill: { ...matched, theme: 'Chip' } }) }), []);
});

test('a variant or state in the CSS that the preview does not show is found', () => {
  for (const [rule, name] of [
    ['.pb-chip--new { }', 'pb-chip--new'], ['.pb-chip.is-on { }', 'is-on'], ['.pb-chip[aria-pressed="true"] { }', '[aria-pressed="true"]'],
    ['.pb-chip:disabled { }', ':disabled'], ['.pb-chip:checked::after { }', ':checked'], ['@media (min-width: 1px) { .pb-chip--new { } }', 'pb-chip--new'],
    ['.pb-chip--huge { }', 'pb-chip--huge'], ['.other .pb-chip--big.is-on { }', 'is-on'],
  ]) assert.deepEqual(problems(css(rule)), [`Chip: ${name} is in the CSS, but the preview doesn't show it`], rule);
});

test('what is in a comment or a script is not shown, however it ends', () => {
  const missing = (html: string) => problems({ 'components/Chip/preview.html': `<i class="pb-chip pb-chip--big"></i>${html}`, ...css('.pb-chip--new { }') }).length;
  assert.equal(missing('<i class="pb-chip--new">'), 0);
  assert.equal(missing('<script>const a = "<i class=pb-chip--old>";</script ><i title="a > b" class=\'pb-chip--new\'>'), 0);
  assert.equal(missing('<!-- <!-- --><i class=pb-chip--new>'), 0);
  assert.equal(missing('<script>"<i class=pb-chip--new>"</SCRIPT\n>'), 1);
  assert.equal(missing('<script>"<i class=pb-chip--new>"'), 1);
  assert.equal(missing('<!-- <i class="pb-chip--new">'), 1);
  assert.equal(missing('a < b <i title="<i class=pb-chip--new>">'), 1);
});

test('a combination is named when only the combination is missing', () => {
  const preview = { 'components/Chip/preview.html': '<i class="pb-chip pb-chip--big"><input disabled><input checked></i>' };
  assert.deepEqual(problems({ ...preview, ...css('input:disabled:checked { }') }), ["Chip: :disabled with :checked is in the CSS, but the preview doesn't show it"]);
});

test('a disabled fieldset disables the controls in it, except those in its first legend', () => {
  const missing = (html: string, rule = 'input:disabled:checked::before { }') =>
    problems({ 'components/Chip/preview.html': `<i class="pb-chip pb-chip--big"></i><b><input disabled></b><input checked>${html}`, ...css(rule) }).length;
  // The shape of the Radio preview.
  assert.equal(missing('<fieldset class="pb-radios" disabled><legend>Run in</legend><label><input type="radio" name="place" checked> New worktree</label></fieldset>'), 0);
  assert.equal(missing('<fieldset disabled><legend>a</legend><legend><input checked></legend></fieldset>'), 0);
  assert.equal(missing('<fieldset disabled><fieldset><legend><input checked></legend></fieldset></fieldset>'), 0);
  assert.equal(missing('<fieldset disabled><legend><input checked></legend></fieldset>'), 1);
  assert.equal(missing('<fieldset disabled></fieldset><input checked>'), 1);
  assert.equal(missing('<fieldset><input checked></fieldset>'), 1);
  assert.equal(missing('<fieldset disabled><label class="on"></label></fieldset>', 'label:disabled { }'), 1);
});

test('an open or indeterminate state is watched', () => {
  const preview = (html: string) => ({ 'components/Chip/preview.html': `<i class="pb-chip pb-chip--big"></i>${html}` });
  assert.deepEqual(problems(css('.pb-chip[open] { }')), ["Chip: [open] is in the CSS, but the preview doesn't show it"]);
  assert.deepEqual(problems(css('progress:indeterminate { }')), ["Chip: :indeterminate is in the CSS, but the preview doesn't show it"]);
  assert.deepEqual(problems({ ...preview('<details open></details>'), ...css('details[open] > summary { }') }), []);
  assert.deepEqual(problems({ ...preview('<progress></progress>'), ...css('progress:indeterminate { }') }), []);
  assert.equal(problems({ ...preview('<progress value="1"></progress>'), ...css('progress:indeterminate { }') }).length, 1);
});

test('an alternative in the same selector list counts as shown', () => {
  assert.deepEqual(problems(css('.pb-chip--big, .pb-chip--large { }')), []);
  assert.deepEqual(problems(css('.pb-chip:hover, .pb-chip.is-dragging { }')), []);
  assert.equal(problems(css('.pb-chip.is-on, .pb-chip--large { }')).length, 2);
  assert.deepEqual(problems(css('.pb-chip:not(.pb-chip--new, :disabled) { } @keyframes x { to { color: red; } }')), []);
});

test('a class in the Avalonia theme that no sample uses is found', () => {
  assert.deepEqual(problems(theme('^.new')), ['Chip: new is in the Avalonia theme, but no gallery sample uses it']);
  assert.deepEqual(problems(theme('^.big.new:pointerover &gt; Border')), ['Chip: new is in the Avalonia theme, but no gallery sample uses it']);
  assert.deepEqual(problems(theme('^.big, ^.large')), []);
  assert.deepEqual(problems(theme('^:not(.new)')), []);
  assert.deepEqual(problems({ ...theme('^.new'), [SAMPLE]: '<Panel><Chip Classes="big" Classes.new="True" /></Panel>' }), []);
});

test('a variant can be listed with a reason, until it is shown', () => {
  const entry = (...notShown: object[]) => list({ Chip: { ...matched, notShown } });
  const both = { ...css('.pb-chip--new { }'), ...theme('^.new') };
  assert.deepEqual(problems({ ...both, ...entry({ web: 'pb-chip--new', avalonia: 'new', reason: 'Elsewhere.' }) }), []);
  assert.deepEqual(problems({ ...both, ...entry({ web: 'pb-chip--new', avalonia: 'new' }) }), ['Chip: an exception needs a reason']);
  assert.deepEqual(problems({ ...css('.pb-chip--new { }'), ...entry({ web: 'pb-chip--new', avalonia: 'new', reason: 'Elsewhere.' }) }), ['Chip: the exception for new is no longer needed']);
  assert.deepEqual(problems({ ...theme('^.new'), ...entry({ web: 'pb-chip--new', avalonia: 'new', reason: 'Elsewhere.' }) }), ['Chip: the exception for pb-chip--new is no longer needed']);
});
