let bag = {};
try { bag = JSON.parse(localStorage.getItem('nutrinsports-bag') || '{}'); } catch { bag = {}; }
if (!bag || typeof bag !== 'object' || Array.isArray(bag)) bag = {};
bag = Object.fromEntries(Object.entries(bag).filter(([id, quantity]) => catalog[id] && Number.isSafeInteger(quantity) && quantity > 0));
const money = value => `₹${value.toLocaleString('en-IN')}`;
const summaryItems = document.querySelector('.summary-items');
let subtotal = 0;
for (const [id, quantity] of Object.entries(bag)) {
  const product = catalog[id];
  subtotal += product.price * quantity;
  const row = document.createElement('div');
  row.className = 'summary-row';
  const description = document.createElement('div');
  const name = document.createElement('h3');
  name.textContent = product.name;
  const detail = document.createElement('p');
  detail.textContent = `${product.detail} · Qty ${quantity}`;
  description.append(name, detail);
  const price = document.createElement('strong');
  price.textContent = money(product.price * quantity);
  row.append(description, price);
  summaryItems.append(row);
}
if (!Object.keys(bag).length) {
  const empty = document.createElement('p');
  empty.textContent = 'Your bag is empty. Add a product to get started.';
  summaryItems.append(empty);
}
document.querySelector('.summary-total strong').textContent = money(subtotal);
const form = document.querySelector('#checkout-form');
const address = document.querySelector('#address-section');
const addressFields = document.querySelector('.address-fields');
form.addEventListener('change', event => {
  if (event.target.name === 'deliveryMethod') {
    const pickup = event.target.value === 'Store Pickup';
    address.hidden = pickup;
    addressFields.disabled = pickup;
  }
});
// Submission remains unavailable until the store has an order destination.
form.addEventListener('submit', event => event.preventDefault());
