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
  card.innerHTML = `<div class="product-image"><img class="catalog-image" alt=""></div><div class="product-details"><div class="product-meta"><div><h3></h3><p></p></div></div><div class="product-pricing"><div class="price-line"><span class="original-price"><del></del></span><strong class="sale-price"></strong></div><p class="savings"></p></div><div class="product-actions"><div class="quantity-control"><button type="button" class="quantity-minus" aria-label="Decrease quantity" disabled>−</button><output class="quantity" aria-live="polite">1</output><button type="button" class="quantity-plus" aria-label="Increase quantity">+</button></div><button type="button" class="add-button">ADD TO CART <span>+</span></button></div></div>`;
  card.dataset.search = `${product.name} ${product.detail}`;
  card.querySelector('h3').textContent = product.name;
  card.querySelector('.product-meta p').textContent = product.detail;
  card.querySelector('.sale-price').textContent = money(product.price);
  const image = card.querySelector('.catalog-image');
  if (product.image_url) { image.src = product.image_url; image.alt = product.name; } else image.remove();
  if (product.originalPrice && product.originalPrice > product.price) {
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

function filterProducts() {
  const terms = searchInput.value.toLowerCase().trim().split(/\s+/).filter(Boolean);
  let matches = 0;
  document.querySelectorAll('.product-card').forEach(card => {
    const searchable = `${card.dataset.search} ${card.querySelector('.product-meta').textContent}`.toLowerCase();
    const match = terms.every(term => searchable.includes(term));
    card.hidden = !match;
    if (match) matches++;
  });
  searchEmpty.hidden = !terms.length || matches > 0;
  searchStatus.textContent = terms.length ? `${matches} ${matches === 1 ? 'product' : 'products'} found` : '';
}
document.addEventListener('catalog-loaded', filterProducts);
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
  document.querySelectorAll('.manifesto-inner, .shop .section-heading, .routine-heading, .routine-grid article, .story-photo, .story-copy, .bottom-cta .wrap').forEach(element => {
    element.classList.add('reveal-ready');
    revealObserver.observe(element);
  });
}
