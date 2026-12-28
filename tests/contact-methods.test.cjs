const assert = require('node:assert/strict');
const { test } = require('node:test');
const fs = require('node:fs');
const vm = require('node:vm');
class Element {
  constructor(tag = 'div') { this.tag = tag; this.children = []; this.attributes = {}; this.textContent = ''; }
  append(...nodes) { this.children.push(...nodes); }
  replaceChildren(...nodes) { this.children = nodes; }
  setAttribute(key, value) { this.attributes[key] = value; }
}
async function render(data) {
  const section = new Element(), status = new Element(), grid = new Element();
  section.querySelector = selector => selector === '.contact-methods-status' ? status : grid;
  let request;
  const document = { querySelector: () => section, createElement: tag => new Element(tag), createElementNS: (_, tag) => new Element(tag) };
  await vm.runInNewContext(fs.readFileSync('contact-methods.js', 'utf8'), { document, URL, supabaseRequest: async path => { request = path; if (data instanceof Error) throw data; return typeof data === 'function' ? data(path) : data; } });
  return { status, grid, request };
}
const item = { kind: 'email', title: '<img src=x>', description: 'Description', contact_value: 'user@example.test', badge: 'Help', note: 'Usually replies', action_label: 'Email', link_url: 'mailto:user@example.test' };

test('renders safe admin content as text and a working link', async () => {
  const { grid, status, request } = await render([item]);
  assert.match(request, /active=eq\.true/); assert.equal(status.textContent, '');
  const card = grid.children[0];
  assert.equal(card.children[1].textContent, '<img src=x>');
  assert.equal(card.children[3].textContent, 'user@example.test');
  assert.equal(card.children[5].children[0].href, 'mailto:user@example.test');
});

test('unsafe links are rejected and empty or unavailable states are clear', async () => {
  for (const link of ['javascript:alert(1)', 'http://example.test', 'https://name:secret@example.test', 'mailto:a@example.test?subject=x', 'mailto:a%0ab@example.test']) {
    const view = await render([{ ...item, link_url: link }]);
    assert.equal(view.grid.children.length, 0); assert.match(view.status.textContent, /unavailable/);
  }
  const mixed = await render([item, { ...item, link_url: 'javascript:alert(1)' }]);
  assert.equal(mixed.grid.children.length, 1); assert.match(mixed.status.textContent, /unavailable/);
  assert.match((await render([])).status.textContent, /not available yet/);
  assert.match((await render(new Error('offline'))).status.textContent, /unavailable/);
});

test('retrieves all pages of active methods', async () => {
  const entries = Array.from({ length: 101 }, () => item);
  const view = await render(path => path.includes('offset=0') ? entries.slice(0, 100) : entries.slice(100));
  assert.equal(view.grid.children.length, 101); assert.match(view.request, /offset=100/);
});
