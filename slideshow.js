// Slides are maintained by store administrators. An empty or unavailable list hides the carousel.
(async function () {
  const hero = document.querySelector('.hero');
  if (!hero) return;
  let entries;
  try {
    entries = await supabaseRequest('slides?select=title,image_path,link_url&active=eq.true&order=sort_order.asc,id.asc');
  } catch (error) {
    console.error('Unable to load slides', error);
    return;
  }
  if (!Array.isArray(entries) || !entries.length) return;

  // Fail closed when settings cannot be read: visitors can still browse slides manually.
  let settings;
  try {
    const rows = await supabaseRequest('slideshow_settings?select=autoplay_enabled,interval_seconds&id=eq.true');
    if (Array.isArray(rows) && rows.length === 1 && typeof rows[0].autoplay_enabled === 'boolean' &&
        Number.isInteger(rows[0].interval_seconds) && rows[0].interval_seconds >= 2 && rows[0].interval_seconds <= 120) settings = rows[0];
  } catch (error) {
    console.error('Unable to load slideshow settings', error);
  }
  const autoplayEnabled = settings?.autoplay_enabled === true;
  const intervalMs = (settings?.interval_seconds || 6) * 1000;
  const container = hero.querySelector('.hero-slides');
  const controls = hero.querySelector('.hero-controls');
  const count = hero.querySelector('.hero-count');
  const dots = hero.querySelector('.hero-dots');
  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  const base = window.SUPABASE_CONFIG.url.replace(/\/$/, '');
  const slides = entries.map((entry, i) => {
    const slide = document.createElement('div');
    slide.className = 'hero-slide';
    slide.setAttribute('role', 'group');
    slide.setAttribute('aria-roledescription', 'slide');
    slide.setAttribute('aria-label', `${i + 1} of ${entries.length}`);
    const image = document.createElement('img');
    image.src = `${base}/storage/v1/object/public/slides/${encodeURIComponent(entry.image_path)}`;
    image.alt = entry.title;
    let target = slide;
    // Only ordinary website links are allowed, including site-relative paths and fragments.
    if (entry.link_url) {
      try {
        const url = new URL(entry.link_url, window.location.href);
        if (url.protocol === 'https:' || url.protocol === 'http:') {
          target = document.createElement('a');
          target.href = url.href;
          slide.append(target);
        }
      } catch (_) { /* Invalid links are ignored. */ }
    }
    target.append(image);
    container.append(slide);
    return slide;
  });
  const markers = entries.map((entry, i) => {
    const marker = document.createElement('button');
    marker.type = 'button';
    marker.className = 'hero-dot';
    marker.setAttribute('aria-label', `Show slide ${i + 1}: ${entry.title}`);
    marker.addEventListener('click', () => navigate(i));
    dots.append(marker);
    return marker;
  });
  let current = 0;
  let playing = autoplayEnabled && !reducedMotion.matches;
  let hover = false;
  let timer;
  function show(next, announce = false) {
    current = (next + slides.length) % slides.length;
    slides.forEach((slide, i) => {
      const active = i === current;
      slide.classList.toggle('is-active', active);
      slide.classList.toggle('is-prev', slides.length > 2 && i === (current - 1 + slides.length) % slides.length);
      slide.classList.toggle('is-next', slides.length > 1 && i === (current + 1) % slides.length);
      slide.inert = !active;
      slide.setAttribute('aria-hidden', String(!active));
    });
    count.setAttribute('aria-live', announce ? 'polite' : 'off');
    count.textContent = `${String(current + 1).padStart(2, '0')} / ${String(slides.length).padStart(2, '0')}`;
    markers.forEach((marker, i) => {
      marker.classList.toggle('is-active', i === current);
      marker.setAttribute('aria-current', String(i === current));
    });
  }
  function schedule() {
    clearTimeout(timer);
    if (playing && !hover && !document.hidden && slides.length > 1) timer = setTimeout(() => { show(current + 1); schedule(); }, intervalMs);
  }
  function navigate(next) {
    // A manual choice stops automatic movement for this visit.
    playing = false;
    show(next, true);
    schedule();
  }
  hero.querySelector('.hero-prev').addEventListener('click', () => navigate(current - 1));
  hero.querySelector('.hero-next').addEventListener('click', () => navigate(current + 1));
  container.addEventListener('pointerover', event => { if (event.pointerType === 'mouse' && event.target.closest('a')) { hover = true; schedule(); } });
  container.addEventListener('pointerout', event => { if (event.pointerType === 'mouse' && event.target.closest('a')) { hover = false; schedule(); } });
  hero.addEventListener('focusin', event => { if (event.target.matches(':focus-visible') && playing) { playing = false; schedule(); } });
  document.addEventListener('visibilitychange', schedule);
  reducedMotion.addEventListener('change', event => { if (event.matches) { playing = false; schedule(); } });
  controls.hidden = slides.length < 2;
  show(0);
  hero.hidden = false;
  schedule();
})();
