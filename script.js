let bag = {};
try { bag = JSON.parse(localStorage.getItem('nutrinsports-bag') || '{}'); } catch { bag = {}; }
if (!bag || typeof bag !== 'object' || Array.isArray(bag)) bag = {};
bag = Object.fromEntries(Object.entries(bag).filter(([, quantity]) => Number.isSafeInteger(quantity) && quantity > 0 && quantity <= 99));
const drawer = document.querySelector('.cart-drawer');
const backdrop = document.querySelector('.cart-backdrop');
const toggle = document.querySelector('.cart-toggle');
const items = document.querySelector('.cart-items');
const money = value => `₹${value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;

function renderProduct(product) {
  const card = document.createElement('article');
  card.className = 'product-card';
  card.innerHTML = `<div class="product-image"><span class="discount-badge" hidden></span><img class="catalog-image" alt=""></div><div class="product-details"><div class="product-meta"><div><h3></h3><p></p></div></div><div class="product-pricing"><div class="price-line"><span class="original-price"><del></del></span><strong class="sale-price"></strong></div><p class="savings"></p></div><div class="product-actions"><div class="quantity-control"><button type="button" class="quantity-minus" aria-label="Decrease quantity" disabled>−</button><output class="quantity" aria-live="polite">1</output><button type="button" class="quantity-plus" aria-label="Increase quantity">+</button></div><button type="button" class="add-button">ADD TO CART <span>+</span></button></div></div>`;
  card.dataset.search = `${product.name} ${product.detail}`;
  card.dataset.category = product.category_id || '';
  card.dataset.productId = product.id;
  card.querySelector('h3').textContent = product.name;
  card.querySelector('.product-meta p').textContent = product.detail;
  card.querySelector('.sale-price').textContent = money(product.price);
  const image = card.querySelector('.catalog-image');
  if (product.image_url) { image.src = product.image_url; image.alt = product.name; } else image.remove();
  if (product.originalPrice && product.originalPrice > product.price) {
    const discount = Math.floor((product.originalPrice - product.price) / product.originalPrice * 100);
    const badge = card.querySelector('.discount-badge');
    if (discount > 0 && document.querySelector('.products-page')) { badge.textContent = `${discount}% OFF`; badge.hidden = false; }
    card.querySelector('del').textContent = money(product.originalPrice);
    card.querySelector('.savings').textContent = `You save ${money(product.originalPrice - product.price)}`;
  }
  card.querySelector('.add-button').dataset.id = product.id;
  const quantity = card.querySelector('.quantity');
  const minus = card.querySelector('.quantity-minus');
  const plus = card.querySelector('.quantity-plus');
  function update(value) { quantity.textContent = value; minus.disabled = value <= 1; plus.disabled = value >= 99; }
  minus.addEventListener('click', () => update(Number(quantity.textContent) - 1));
  plus.addEventListener('click', () => update(Number(quantity.textContent) + 1));
  return card;
}

function renderBag() {
  const count = Object.values(bag).reduce((total, quantity) => total + quantity, 0);
  document.querySelector('.cart-count').textContent = count;
  document.querySelector('.drawer-count').textContent = count;
  items.replaceChildren();
  if (!count) {
    const empty = document.createElement('p'); empty.className = 'empty-cart';
    empty.textContent = 'Your bag is empty. Find your fuel to get started.'; items.append(empty);
  }
  let subtotal = 0;
  for (const [id, quantity] of Object.entries(bag)) {
    const product = catalog[id];
    if (!product) continue;
    subtotal += product.price * quantity;
    const row = document.createElement('div'); row.className = 'cart-row';
    row.innerHTML = '<div class="cart-thumb">NS</div><div class="cart-info"><h3></h3><p></p><strong></strong></div><button type="button">Remove</button>';
    row.querySelector('h3').textContent = product.name;
    row.querySelector('p').textContent = `${product.detail} · Qty ${quantity}`;
    row.querySelector('strong').textContent = money(product.price * quantity);
    const remove = row.querySelector('button'); remove.dataset.remove = id; remove.setAttribute('aria-label', `Remove ${product.name}`);
    items.append(row);
  }
  document.querySelector('.subtotal strong').textContent = money(subtotal);
  document.querySelector('.checkout').disabled = !count;
  try { localStorage.setItem('nutrinsports-bag', JSON.stringify(bag)); } catch { /* Bag remains usable for this visit. */ }
}

async function initializeCatalog() {
  const status = document.querySelector('.catalog-status');
  try {
    await loadCatalog();
    bag = Object.fromEntries(Object.entries(bag).filter(([id]) => catalog[id]));
    renderBag();
    const products = document.querySelector('#products');
    if (products) {
      Object.values(catalog).forEach(product => products.append(renderProduct(product)));
      status.textContent = Object.keys(catalog).length ? '' : 'No products are available right now.';
      document.dispatchEvent(new Event('catalog-loaded'));
    }
  } catch {
    if (status) status.textContent = 'Products are unavailable right now. Please try again later.';
    items.textContent = 'Your bag is temporarily unavailable. Please try again later.';
    document.querySelector('.checkout').disabled = true;
  }
}
function setDrawer(open) {
  drawer.classList.toggle('open', open);
  drawer.setAttribute('aria-hidden', String(!open));
  drawer.inert = !open;
  toggle.setAttribute('aria-expanded', String(open));
  backdrop.hidden = !open;
  document.body.style.overflow = open ? 'hidden' : '';
  if (open) document.querySelector('.cart-close').focus(); else toggle.focus();
}
document.querySelector('#products')?.addEventListener('click', event => {
  const button = event.target.closest('.add-button');
  if (!button || !catalog[button.dataset.id]) return;
  const id = button.dataset.id;
  const quantity = Number(button.closest('.product-card').querySelector('.quantity').textContent);
  bag[id] = Math.min(99, (bag[id] || 0) + quantity);
  renderBag();
  setDrawer(true);
});
items.addEventListener('click', event => {
  const button = event.target.closest('[data-remove]');
  if (button) { delete bag[button.dataset.remove]; renderBag(); }
});
toggle.addEventListener('click', () => setDrawer(true));
document.querySelector('.cart-close').addEventListener('click', () => setDrawer(false));
document.querySelector('.checkout').addEventListener('click', () => { window.location.href = 'checkout.html'; });
document.querySelector('.continue-shopping').addEventListener('click', () => setDrawer(false));
backdrop.addEventListener('click', () => setDrawer(false));
document.addEventListener('keydown', event => { if (event.key === 'Escape' && drawer.classList.contains('open')) setDrawer(false); });
const menuToggle = document.querySelector('.menu-toggle');
const mobileNav = document.querySelector('.mobile-nav');
menuToggle.addEventListener('click', () => {
  const open = mobileNav.hidden;
  mobileNav.hidden = !open;
  menuToggle.setAttribute('aria-expanded', String(open));
  menuToggle.setAttribute('aria-label', open ? 'Close menu' : 'Open menu');
});
mobileNav.querySelectorAll('a').forEach(link => link.addEventListener('click', () => {
  mobileNav.hidden = true;
  menuToggle.setAttribute('aria-expanded', 'false');
  menuToggle.setAttribute('aria-label', 'Open menu');
}));
initializeCatalog();

// Keep the tracking answer visible when returning to its navigation link.
const trackingDetails = document.getElementById('track-order');
if (trackingDetails) {
  function openTrackingDetails() {
    if (window.location.hash === '#track-order') trackingDetails.open = true;
  }
  window.addEventListener('hashchange', openTrackingDetails);
  document.querySelectorAll('a[href="contact.html#track-order"]').forEach(link => {
    link.addEventListener('click', () => { trackingDetails.open = true; });
  });
  openTrackingDetails();
}

// Categories and search work together on the current product lineup.
let selectedCategory = '';
let categoryCatalogReady = false;
function updateCategoryCounts() {
  if (!categoryCatalogReady) return;
  const counts = Object.create(null);
  Object.values(catalog).forEach(product => {
    if (product.category_id) counts[product.category_id] = (counts[product.category_id] || 0) + 1;
  });
  document.querySelectorAll('.category-button').forEach(button => {
    const count = counts[button.dataset.category] || 0;
    button.querySelector('.category-count').textContent = `${count} ${count === 1 ? 'Product' : 'Products'}`;
  });
}
document.addEventListener('catalog-loaded', () => {
  categoryCatalogReady = true;
  updateCategoryCounts();
});
async function loadCategories() {
  const list = document.querySelector('.category-list');
  const status = document.querySelector('.category-status');
  const explore = document.querySelector('.category-explore');
  if (!list) return;
  function selectCategory(id, selectedButton) {
    selectedCategory = id;
    explore.setAttribute('aria-pressed', String(!id));
    list.querySelectorAll('button').forEach(item => item.setAttribute('aria-pressed', String(item === selectedButton)));
    document.dispatchEvent(new Event('category-changed'));
    document.querySelector('#shop').scrollIntoView({ behavior: 'smooth' });
  }
  explore.addEventListener('click', () => selectCategory('', null));
  try {
    const rows = await supabaseRequest('categories?select=id,name,image_path&active=eq.true&order=sort_order.asc,name.asc,id.asc');
    status.textContent = rows.length ? '' : 'Categories are coming soon.';
    rows.forEach(row => {
      const button = document.createElement('button'); button.type = 'button'; button.className = 'category-button';
      button.dataset.category = row.id;
      button.setAttribute('aria-pressed', 'false');
      const image = document.createElement('span'); image.className = 'category-image'; image.setAttribute('aria-hidden', 'true');
      if (row.image_path) { const img = document.createElement('img'); img.src = `${supabaseConfig.url.replace(/\/$/, '')}/storage/v1/object/public/categories/${encodeURIComponent(row.image_path)}`; img.alt = ''; image.append(img); }
      else image.textContent = row.name.charAt(0).toUpperCase();
      const name = document.createElement('span'); name.className = 'category-name'; name.textContent = row.name;
      const count = document.createElement('span'); count.className = 'category-count';
      button.append(image, name, count);
      button.addEventListener('click', () => selectCategory(row.id, button));
      list.append(button);
    });
    updateCategoryCounts();
  } catch { status.textContent = 'Categories are unavailable right now.'; }
}
loadCategories();

// Search the products shown in the lineup.
const searchForm = document.querySelector('.search-form');
if (document.querySelector('#products')) {
const searchInput = document.querySelector('#product-search');
const searchStatus = document.querySelector('.search-status');
const searchEmpty = document.querySelector('.search-empty');
const productCount = document.querySelector('.product-count');
const productSort = document.querySelector('#product-sort');

function filterProducts() {
  const terms = (searchInput?.value || '').toLowerCase().trim().split(/\s+/).filter(Boolean);
  let matches = 0;
  document.querySelectorAll('.product-card').forEach(card => {
    const searchable = `${card.dataset.search} ${card.querySelector('.product-meta').textContent}`.toLowerCase();
    const match = (!selectedCategory || card.dataset.category === selectedCategory) && terms.every(term => searchable.includes(term));
    card.hidden = !match;
    if (match) matches++;
  });
  if (productCount && categoryCatalogReady) productCount.textContent = `Showing ${matches} ${matches === 1 ? 'item' : 'items'}`;
  if (searchEmpty) searchEmpty.hidden = (!terms.length && !selectedCategory) || matches > 0;
  if (searchStatus) searchStatus.textContent = (terms.length || selectedCategory) ? `${matches} ${matches === 1 ? 'product' : 'products'} found` : '';
}
function sortProducts() {
  const grid = document.querySelector('#products');
  const cards = Array.from(grid.querySelectorAll('.product-card'));
  cards.sort((a, b) => {
    const first = catalog[a.dataset.productId], second = catalog[b.dataset.productId];
    const byName = first.name.localeCompare(second.name);
    if (productSort.value === 'price-asc') return first.price - second.price || byName;
    if (productSort.value === 'price-desc') return second.price - first.price || byName;
    return byName;
  });
  cards.forEach(card => grid.append(card));
}
if (productSort) productSort.addEventListener('change', sortProducts);
document.addEventListener('catalog-loaded', () => {
  if (productSort) sortProducts();
  filterProducts();
});
document.addEventListener('category-changed', filterProducts);
searchInput?.addEventListener('input', filterProducts);
searchForm?.addEventListener('submit', event => {
  event.preventDefault();
  filterProducts();
  document.querySelector('#shop').scrollIntoView();
});
document.querySelectorAll('.category-link, a[href="#shop"], a[href="#products"]').forEach(link => link.addEventListener('click', () => {
  if (searchInput) searchInput.value = '';
  filterProducts();
}));

}

// Reveal homepage sections as they enter the viewport, while keeping the page
// visible when motion is reduced or IntersectionObserver is unavailable.
if (document.body.classList.contains('home-page') && 'IntersectionObserver' in window && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
  const revealObserver = new IntersectionObserver(entries => {
    entries.forEach(entry => {
      if (entry.isIntersecting) {
        entry.target.classList.add('is-visible');
        revealObserver.unobserve(entry.target);
      }
    });
  }, { threshold: 0.1 });
  document.querySelectorAll('.shop .section-heading, .story-photo, .story-copy, .bottom-cta .wrap').forEach(element => {
    element.classList.add('reveal-ready');
    revealObserver.observe(element);
  });
}
