const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

class Element {
  constructor() { this.children = []; this.listeners = {}; this.attributes = {}; this.dataset = {}; this.hidden = false; this.textContent = ''; }
  append(...children) { this.children.push(...children); }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  setAttribute(name, value) { this.attributes[name] = value; }
  querySelectorAll() { return this.children.filter(child => child.type === 'button'); }
  querySelector() { return { textContent: '' }; }
  scrollIntoView() {}
}
(async () => {
  const events = {};
  const list = new Element(), status = new Element(), search = new Element(), searchStatus = new Element(), empty = new Element(), shop = new Element();
  search.value = '';
  const cards = [new Element(), new Element()];
  cards[0].dataset = { category: 'protein', search: 'Whey protein' };
  cards[1].dataset = { category: 'creatine', search: 'Creatine powder' };
  const elements = { '.category-list': list, '.category-status': status, '.search-form': new Element(), '#product-search': search, '.search-status': searchStatus, '.search-empty': empty, '#shop': shop };
  const document = { querySelector: selector => elements[selector], querySelectorAll: selector => selector === '.product-card' ? cards : [], createElement: () => new Element(), addEventListener: (type, fn) => { events[type] = fn; }, dispatchEvent: event => events[event.type]?.() };
  const source = fs.readFileSync('script.js', 'utf8').split('// Categories and search work together on the current product lineup.')[1].split('// Reveal homepage sections')[0];
  const context = { document, Event: class { constructor(type) { this.type = type; } }, supabaseConfig: { url: 'https://example.com' }, supabaseRequest: async () => [{ id: 'protein', name: 'Protein', image_path: null }, { id: 'creatine', name: 'Creatine', image_path: null }], encodeURIComponent };
  vm.runInNewContext(source, context);
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(list.children.length, 3);
  list.children[1].listeners.click();
  assert.equal(cards[0].hidden, false); assert.equal(cards[1].hidden, true);
  search.value = 'creatine'; search.listeners.input();
  assert.equal(cards[0].hidden, true); assert.equal(empty.hidden, false);
  list.children[0].listeners.click();
  assert.equal(cards[1].hidden, false); assert.equal(cards[0].hidden, true);
  console.log('Category filtering checks passed.');
})().catch(error => { console.error(error); process.exitCode = 1; });
