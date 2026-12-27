const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

async function check(copyFails) {
  const listeners = {};
  const referenceInput = { value: '', focus() { this.focused = true; }, select() { this.selected = true; } };
  const copyStatus = {};
  const copyButton = { addEventListener(type, fn) { listeners.copy = fn; }, closest: () => ({}) };
  const reference = { hidden: true, querySelector: () => referenceInput };
  const submit = { disabled: true };
  const form = {
    querySelector: () => submit,
    querySelectorAll: () => [copyButton],
    addEventListener(type, fn) { listeners[type] = fn; },
    reset() {}
  };
  const notice = {};
  const lookup = { '#checkout-form': form, '.checkout-notice': notice, '#address-section': {}, '.address-fields': {}, '.summary-items': { append() {} }, '.summary-total strong': {}, '.order-reference': reference, '.copy-reference': copyButton, '#order-reference-value': referenceInput, '.copy-status': copyStatus };
  let calls = 0, copied; const submitted = [];
  const context = { document: { querySelector: selector => lookup[selector], createElement: () => ({ append() {} }) },
    localStorage: { getItem: () => '{"p":1}', removeItem() {} },
    catalog: { p: { name: 'Product', detail: '', price: 10 } }, loadCatalog: async () => {},
    supabaseRequest: async (path, options) => { submitted.push(JSON.parse(options.body)); calls++; if (calls === 1) throw Error('network'); return '12345678901'; },
    crypto: { randomUUID: () => 'request-id' }, FormData: class { entries() { return [][Symbol.iterator](); } },
    navigator: { clipboard: { writeText: async text => { if (copyFails) throw Error('unavailable'); copied = text; } } }, console };
  vm.runInNewContext(fs.readFileSync('checkout.js', 'utf8'), context);
  await new Promise(resolve => setImmediate(resolve));
  await listeners.submit({ preventDefault() {} });
  assert.equal(submit.disabled, false, 'failed request can be retried');
  await listeners.submit({ preventDefault() {} });
  assert.deepEqual(submitted[0], submitted[1], 'retry retains request ID and order details');
  assert.equal(referenceInput.value, '12345678901');
  assert.equal(reference.hidden, false);
  assert.notEqual(copyButton.disabled, true, 'copy remains enabled after order');
  await listeners.copy();
  if (copyFails) assert.equal(referenceInput.selected, true, 'manual copy fallback selects reference');
  else assert.equal(copied, '12345678901');
}
(async () => { await check(false); await check(true); console.log('Checkout reference checks passed.'); })().catch(error => { console.error(error); process.exitCode = 1; });
