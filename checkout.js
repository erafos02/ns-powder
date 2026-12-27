let bag = {};
try { bag = JSON.parse(localStorage.getItem('nutrinsports-bag') || '{}'); } catch { bag = {}; }
if (!bag || typeof bag !== 'object' || Array.isArray(bag)) bag = {};
bag = Object.fromEntries(Object.entries(bag).filter(([, quantity]) => Number.isSafeInteger(quantity) && quantity > 0 && quantity <= 99));
const money = value => `₹${value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const form = document.querySelector('#checkout-form');
const notice = document.querySelector('.checkout-notice');
const submit = form.querySelector('.place-order');
const address = document.querySelector('#address-section');
const addressFields = document.querySelector('.address-fields');
const summaryItems = document.querySelector('.summary-items');
let requestId = null;
let requestPayload = null;

form.addEventListener('change', event => {
  if (event.target.name === 'deliveryMethod') {
    const pickup = event.target.value === 'Store Pickup';
    address.hidden = pickup;
    addressFields.disabled = pickup;
  }
});

async function initializeCheckout() {
  try {
    await loadCatalog();
    const unavailable = Object.keys(bag).some(id => !catalog[id]);
    if (unavailable) {
      notice.textContent = 'Some items are no longer available. Please update your bag before ordering.';
      return;
    }
    let subtotal = 0;
    for (const [id, quantity] of Object.entries(bag)) {
      const product = catalog[id]; subtotal += product.price * quantity;
      const row = document.createElement('div'); row.className = 'summary-row';
      const description = document.createElement('div');
      const name = document.createElement('h3'); name.textContent = product.name;
      const detail = document.createElement('p'); detail.textContent = `${product.detail} · Qty ${quantity}`;
      const price = document.createElement('strong'); price.textContent = money(product.price * quantity);
      description.append(name, detail); row.append(description, price); summaryItems.append(row);
    }
    document.querySelector('.summary-total strong').textContent = money(subtotal);
    if (!Object.keys(bag).length) {
      notice.textContent = 'Your bag is empty. Add a product to get started.';
      return;
    }
    notice.textContent = 'Payment and delivery arrangements will be confirmed by the store.';
    submit.disabled = false;
  } catch {
    notice.textContent = 'Your bag is temporarily unavailable. Please try again later.';
  }
}

form.addEventListener('submit', async event => {
  event.preventDefault();
  if (submit.disabled) return;
  const fields = Object.fromEntries(new FormData(form).entries());
  const payload = JSON.stringify({ fields, items: Object.entries(bag).map(([id, quantity]) => ({ id, quantity, price: catalog[id].price })) });
  if (payload !== requestPayload) { requestPayload = payload; requestId = crypto.randomUUID(); }
  submit.disabled = true;
  notice.textContent = 'Submitting your order…';
  try {
    const orderId = await supabaseRequest('rpc/place_order', { method: 'POST', body: JSON.stringify({ p_id: requestId, p_customer: fields, p_items: JSON.parse(payload).items }) });
    try { localStorage.removeItem('nutrinsports-bag'); } catch { /* Order was still submitted. */ }
    form.reset();
    form.querySelectorAll('input, button').forEach(element => { if (!element.closest('.order-reference')) element.disabled = true; });
    notice.textContent = 'Order received. Payment and delivery arrangements will be confirmed by the store.';
    const reference = document.querySelector('.order-reference');
    reference.querySelector('input').value = orderId;
    reference.hidden = false;
  } catch {
    notice.textContent = 'Could not confirm your order. Please retry with the same details, or return to your bag to check current prices.';
    submit.disabled = false;
  }
});
initializeCheckout();

document.querySelector('.copy-reference').addEventListener('click', async () => {
  const input = document.querySelector('#order-reference-value');
  const status = document.querySelector('.copy-status');
  try { await navigator.clipboard.writeText(input.value); status.textContent = 'Copied'; }
  catch { input.focus(); input.select(); status.textContent = 'Select and copy the reference above.'; }
});
