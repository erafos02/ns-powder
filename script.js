let bag = {};
try { bag = JSON.parse(localStorage.getItem('nutrinsports-bag') || '{}'); } catch { bag = {}; }
if (!bag || typeof bag !== 'object' || Array.isArray(bag)) bag = {};
bag = Object.fromEntries(Object.entries(bag).filter(([id, quantity]) => catalog[id] && Number.isSafeInteger(quantity) && quantity > 0));
const drawer = document.querySelector('.cart-drawer');
const backdrop = document.querySelector('.cart-backdrop');
const toggle = document.querySelector('.cart-toggle');
const items = document.querySelector('.cart-items');
const money = value => `₹${value.toLocaleString('en-IN')}`;
const cardMoney = value => `₹${value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
document.querySelectorAll('.product-card').forEach(card => {
  const product = catalog[card.querySelector('.add-button').dataset.id];
  const savings = product.originalPrice - product.price;
  card.querySelector('.discount-badge').textContent = `-${Math.round(savings / product.originalPrice * 100)}% OFF`;
  card.querySelector('.original-price del').textContent = cardMoney(product.originalPrice);
  card.querySelector('.sale-price').innerHTML = `<span class="sr-only">Sale price </span>${cardMoney(product.price)}`;
  card.querySelector('.savings').textContent = `You save ${cardMoney(savings)}`;

  const quantity = card.querySelector('.quantity');
  const minus = card.querySelector('.quantity-minus');
  const plus = card.querySelector('.quantity-plus');
  function updateQuantity(value) {
    quantity.textContent = value;
    minus.disabled = value <= 1;
    plus.disabled = value >= 99;
  }
  minus.addEventListener('click', () => updateQuantity(Number(quantity.textContent) - 1));
  plus.addEventListener('click', () => updateQuantity(Number(quantity.textContent) + 1));
});
function renderBag() {
  const count = Object.values(bag).reduce((total, quantity) => total + quantity, 0);
  document.querySelector('.cart-count').textContent = count;
  document.querySelector('.drawer-count').textContent = count;
  items.replaceChildren();
  if (!count) {
    const empty = document.createElement('p');
    empty.className = 'empty-cart';
    empty.textContent = 'Your bag is empty. Find your fuel to get started.';
    items.append(empty);
  }
  let subtotal = 0;
  for (const [id, quantity] of Object.entries(bag)) {
    const product = catalog[id];
    subtotal += product.price * quantity;
    const row = document.createElement('div');
    row.className = 'cart-row';
    row.innerHTML = `<div class="cart-thumb">NS</div><div class="cart-info"><h3>${product.name}</h3><p>${product.detail} · Qty ${quantity}</p><strong>${money(product.price * quantity)}</strong></div><button type="button" data-remove="${id}" aria-label="Remove ${product.name}">Remove</button>`;
    items.append(row);
  }
  document.querySelector('.subtotal strong').textContent = money(subtotal);
  document.querySelector('.checkout').disabled = !count;
  try { localStorage.setItem('nutrinsports-bag', JSON.stringify(bag)); } catch { /* Bag remains usable for this visit. */ }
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
document.querySelectorAll('.add-button').forEach(button => button.addEventListener('click', () => {
  const id = button.dataset.id;
  const quantity = Number(button.closest('.product-card').querySelector('.quantity').textContent);
  bag[id] = (bag[id] || 0) + quantity;
  renderBag();
  setDrawer(true);
}));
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
renderBag();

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

const hero = document.querySelector('.hero');
if (hero) {
const slides = [...hero.querySelectorAll('.hero-slide')];
const heroControls = hero.querySelector('.hero-controls');
const pauseButton = hero.querySelector('.hero-pause');
const slideNames = ['THE DAILY GRIND', 'THE JOURNEY', 'YOUR NEXT'];
const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
let currentSlide = 0;
let playing = !reducedMotion.matches;
let timer;
let hoveringSlideLink = false;

function showSlide(index, announce = false) {
  hero.querySelector('.hero-index').setAttribute('aria-live', announce ? 'polite' : 'off');
  currentSlide = (index + slides.length) % slides.length;
  slides.forEach((slide, i) => { slide.hidden = i !== currentSlide; });
  hero.querySelector('.hero-count').textContent = `${String(currentSlide + 1).padStart(2, '0')} / ${String(slides.length).padStart(2, '0')}`;
  hero.querySelector('.hero-caption').textContent = slideNames[currentSlide];
  hero.querySelector('.hero-progress i').style.width = `${(currentSlide + 1) / slides.length * 100}%`;
}
function scheduleSlide() {
  clearTimeout(timer);
  if (playing && !hoveringSlideLink && !document.hidden) {
    timer = setTimeout(() => { showSlide(currentSlide + 1); scheduleSlide(); }, 6000);
  }
}
function updatePlayback() {
  pauseButton.textContent = playing ? 'Ⅱ' : '▶';
  pauseButton.setAttribute('aria-label', playing ? 'Pause slideshow' : 'Play slideshow');
  hero.querySelector('.hero-index').setAttribute('aria-live', playing ? 'off' : 'polite');
  scheduleSlide();
}
hero.querySelector('.hero-prev').addEventListener('click', () => { showSlide(currentSlide - 1, true); scheduleSlide(); });
hero.querySelector('.hero-next').addEventListener('click', () => { showSlide(currentSlide + 1, true); scheduleSlide(); });
pauseButton.addEventListener('click', () => { playing = !playing; updatePlayback(); });
// Keep slide links available under the pointer without pausing over the banner.
function updateLinkHover(event) {
  if (event.pointerType !== 'mouse') return;
  hoveringSlideLink = event.type === 'pointerenter';
  scheduleSlide();
}
hero.querySelectorAll('.hero-slide a').forEach(link => {
  link.addEventListener('pointerenter', updateLinkHover);
  link.addEventListener('pointerleave', updateLinkHover);
});
hero.addEventListener('focusin', event => {
  if (event.target.matches(':focus-visible') && playing) { playing = false; updatePlayback(); }
  else scheduleSlide();
});
hero.addEventListener('focusout', () => setTimeout(scheduleSlide, 0));
document.addEventListener('visibilitychange', scheduleSlide);
reducedMotion.addEventListener('change', event => { if (event.matches) { playing = false; updatePlayback(); } });
heroControls.hidden = false;
updatePlayback();
}

// Search the products shown in the lineup.
const searchForm = document.querySelector('.search-form');
if (searchForm) {
const searchInput = document.querySelector('#product-search');
const searchStatus = document.querySelector('.search-status');
const searchEmpty = document.querySelector('.search-empty');
const productCards = [...document.querySelectorAll('.product-card')];
function filterProducts() {
  const terms = searchInput.value.toLowerCase().trim().split(/\s+/).filter(Boolean);
  let matches = 0;
  productCards.forEach(card => {
    const searchable = `${card.dataset.search} ${card.querySelector('.product-meta').textContent}`.toLowerCase();
    const match = terms.every(term => searchable.includes(term));
    card.hidden = !match;
    if (match) matches++;
  });
  searchEmpty.hidden = matches > 0;
  searchStatus.textContent = terms.length ? `${matches} ${matches === 1 ? 'product' : 'products'} found` : '';
}
searchInput.addEventListener('input', filterProducts);
searchForm.addEventListener('submit', event => {
  event.preventDefault();
  filterProducts();
  document.querySelector('#shop').scrollIntoView();
});
document.querySelectorAll('.category-link, a[href="#shop"], a[href="#products"]').forEach(link => link.addEventListener('click', () => {
  searchInput.value = '';
  filterProducts();
}));

}
