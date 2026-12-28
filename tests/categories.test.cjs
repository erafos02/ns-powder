const assert = require('node:assert/strict');
const { test } = require('node:test');
const fs = require('node:fs');
const vm = require('node:vm');

class Element {
  constructor() { this.children = []; this.listeners = {}; this.attributes = {}; this.dataset = {}; this.hidden = false; this.textContent = ''; }
  append(...children) { this.children.push(...children); }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  setAttribute(name, value) { this.attributes[name] = value; }
  querySelectorAll() { return this.children.filter(child => child.type === 'button'); }
  querySelector(selector) { return this.children.find(child => `.${child.className}` === selector) || { textContent: '' }; }
  scrollIntoView() {}
}
function setup(supabaseRequest, withSearch = true) {
  const events = {};
  const list = new Element(), status = new Element(), explore = new Element(), search = new Element(), searchStatus = new Element(), empty = new Element(), shop = new Element();
  const productCount = new Element(), productSort = new Element(), grid = new Element();
  productSort.value = 'name';
  search.value = '';
  const cards = [new Element(), new Element()];
  cards[0].dataset = { category: 'protein', search: 'Whey protein', productId: 'one' };
  cards[1].dataset = { category: 'creatine', search: 'Creatine powder', productId: 'three' };
  grid.children = cards.slice();
  grid.querySelectorAll = () => grid.children.slice();
  grid.append = card => { grid.children = grid.children.filter(item => item !== card); grid.children.push(card); };
  const elements = { '.category-list': list, '.category-status': status, '.category-explore': explore, '.search-form': new Element(), '#product-search': search, '.search-status': searchStatus, '.search-empty': empty, '#shop': shop, '.product-count': productCount, '#product-sort': productSort, '#products': grid };
  if (!withSearch) { elements['.search-form'] = null; elements['#product-search'] = null; elements['.search-status'] = null; elements['.product-count'] = null; elements['#product-sort'] = null; }
  const document = {
    querySelector: selector => elements[selector],
    querySelectorAll: selector => selector === '.product-card' ? grid.children : selector === '.category-button' ? list.children : [],
    createElement: () => new Element(),
    addEventListener: (type, fn) => { (events[type] ||= []).push(fn); },
    dispatchEvent: event => (events[event.type] || []).forEach(fn => fn())
  };
  const source = fs.readFileSync('script.js', 'utf8').split('// Categories and search work together on the current product lineup.')[1].split('// Reveal homepage sections')[0];
  const catalog = { one: { category_id: 'protein', name: 'Whey protein', price: 200 }, two: { category_id: 'protein' }, three: { category_id: 'creatine', name: 'Creatine powder', price: 100 } };
  const context = { document, catalog, Event: class { constructor(type) { this.type = type; } }, supabaseConfig: { url: 'https://example.com' }, supabaseRequest, encodeURIComponent };
  vm.runInNewContext(source, context);
  return { list, status, explore, search, empty, cards, document, productCount, productSort, grid };
}
const rows = [{ id: 'protein', name: 'Protein', image_path: 'protein.jpg' }, { id: 'creatine', name: 'Creatine', image_path: null }];

test('categories show catalog counts and filtering works with search and explore all', async () => {
  const { list, explore, search, empty, cards, document, productCount } = setup(async () => rows);
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(list.children.length, 2);
  assert.equal(list.children[0].querySelector('.category-count').textContent, '');
  document.dispatchEvent({ type: 'catalog-loaded' });
  assert.equal(productCount.textContent, 'Showing 2 items');
  assert.equal(list.children[0].querySelector('.category-count').textContent, '2 Products');
  assert.equal(list.children[1].querySelector('.category-count').textContent, '1 Product');
  assert.equal(list.children[0].children[0].children[0].src, 'https://example.com/storage/v1/object/public/categories/protein.jpg');
  list.children[0].listeners.click();
  assert.equal(cards[0].hidden, false); assert.equal(cards[1].hidden, true);
  assert.equal(productCount.textContent, 'Showing 1 item');
  assert.equal(list.children[0].attributes['aria-pressed'], 'true');
  assert.equal(explore.attributes['aria-pressed'], 'false');
  search.value = 'creatine'; search.listeners.input();
  assert.equal(cards[0].hidden, true); assert.equal(empty.hidden, false);
  explore.listeners.click();
  assert.equal(cards[1].hidden, false); assert.equal(cards[0].hidden, true);
  assert.equal(explore.attributes['aria-pressed'], 'true');
});

test('counts appear when the catalog loads before categories', async () => {
  let resolveCategories;
  const pending = new Promise(resolve => { resolveCategories = resolve; });
  const { list, document } = setup(() => pending);
  document.dispatchEvent({ type: 'catalog-loaded' });
  resolveCategories(rows);
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(list.children[0].querySelector('.category-count').textContent, '2 Products');
  assert.equal(list.children[1].querySelector('.category-count').textContent, '1 Product');
});


test('sorting uses catalog prices and keeps the active filter', async () => {
  const { list, cards, document, productSort, grid } = setup(async () => rows);
  await new Promise(resolve => setImmediate(resolve));
  document.dispatchEvent({ type: 'catalog-loaded' });
  assert.deepEqual(grid.children, [cards[1], cards[0]]);
  list.children[0].listeners.click();
  productSort.value = 'price-desc'; productSort.listeners.change();
  assert.deepEqual(grid.children, [cards[0], cards[1]]);
  assert.equal(cards[0].hidden, false); assert.equal(cards[1].hidden, true);
  productSort.value = 'price-asc'; productSort.listeners.change();
  assert.deepEqual(grid.children, [cards[1], cards[0]]);
});


test('homepage category filtering works without a search form', async () => {
  const { list, explore, cards, document, empty, grid } = setup(async () => rows, false);
  await new Promise(resolve => setImmediate(resolve));
  document.dispatchEvent({ type: 'catalog-loaded' });
  list.children[0].listeners.click();
  assert.equal(cards[0].hidden, false); assert.equal(cards[1].hidden, true);
  grid.children = [cards[0]];
  list.children[1].listeners.click();
  assert.equal(cards[0].hidden, true); assert.equal(empty.hidden, false);
  explore.listeners.click();
  assert.equal(cards[0].hidden, false); assert.equal(empty.hidden, true);
});
