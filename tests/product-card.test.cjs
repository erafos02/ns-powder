const assert = require('node:assert/strict');
const { test } = require('node:test');
const fs = require('node:fs');
const vm = require('node:vm');

function render(product, productsPage = true) {
  const nodes = {};
  const card = { dataset: {}, querySelector(selector) { return nodes[selector] ||= { dataset: {}, hidden: selector === '.discount-badge', addEventListener() {}, remove() { this.removed = true; } }; } };
  const document = { createElement: () => card, querySelector: () => productsPage ? {} : null };
  const code = fs.readFileSync('script.js', 'utf8').split('function renderProduct(product) {')[1].split('\nfunction renderBag()')[0];
  const context = { document, money: amount => `₹${amount}` };
  vm.runInNewContext(`function renderProduct(product) {${code}; this.result = renderProduct(this.product);`, { ...context, product });
  return nodes;
}

test('sale badge reflects the actual discount on both product listings', () => {
  const product = { id: 'p', name: 'Protein', detail: '', price: 80, originalPrice: 100, image_url: 'protein.png' };
  const sale = render(product);
  assert.equal(sale['.discount-badge'].textContent, '20% OFF');
  assert.equal(sale['.discount-badge'].hidden, false);
  assert.equal(sale.del.textContent, '₹100');
  const home = render(product, false);
  assert.equal(home['.discount-badge'].textContent, '20% OFF');
  assert.equal(home['.discount-badge'].hidden, false);
  assert.equal(render({ ...product, originalPrice: null })['.discount-badge'], undefined);
});
