const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

class Element {
  constructor() { this.children = []; this.events = {}; this.attributes = {}; this.style = {}; this.hidden = false; this.classList = { toggle: (name, on) => { this.active = on; } }; }
  append(child) { this.children.push(child); }
  setAttribute(name, value) { this.attributes[name] = value; }
  addEventListener(name, fn) { this.events[name] = fn; }
  matches() { return true; }
}
async function setup(entries, reduced = false) {
  const elements = Object.fromEntries(['.hero-slides', '.hero-controls', '.hero-index', '.hero-pause', '.hero-count', '.hero-caption', '.hero-progress i', '.hero-prev', '.hero-next'].map(name => [name, new Element()]));
  const hero = new Element(); hero.hidden = true; hero.querySelector = name => elements[name];
  const document = new Element(); document.hidden = false; document.querySelector = () => hero; document.createElement = () => new Element();
  let timer;
  const motion = { matches: reduced, addEventListener(name, handler) { this.change = handler; } };
  const context = { document, window: { SUPABASE_CONFIG: { url: 'https://example.supabase.co' }, location: { href: 'https://store.example/' }, matchMedia: () => motion },
    supabaseRequest: async () => { if (entries instanceof Error) throw entries; return entries; }, URL, console: { error() {} },
    setTimeout: fn => { timer = fn; return 1; }, clearTimeout: () => { timer = undefined; } };
  await vm.runInNewContext(fs.readFileSync('slideshow.js', 'utf8'), context);
  return { hero, elements, motion, tick() { assert.ok(timer, 'expected automatic timer'); const next = timer; timer = undefined; next(); }, hasTimer: () => !!timer };
}
(async () => {
  for (const rows of [[], new Error('offline')]) {
    const view = await setup(rows);
    assert.equal(view.hero.hidden, true, 'empty or unavailable slides keep carousel hidden');
  }
  const view = await setup([{ title: 'First', image_path: 'a.jpg', link_url: 'javascript:alert(1)' }, { title: 'Second', image_path: 'b.png', link_url: 'https://example.com/' }]);
  const slides = view.elements['.hero-slides'].children;
  assert.equal(view.hero.hidden, false);
  assert.equal(slides[0].children[0].alt, 'First', 'unsafe links are not made clickable');
  assert.equal(slides[1].children[0].href, 'https://example.com/');
  assert.equal(slides[0].inert, false); assert.equal(slides[1].inert, true);
  view.tick();
  assert.equal(view.elements['.hero-count'].textContent, '02 / 02');
  assert.equal(slides[0].inert, true); assert.equal(slides[1].inert, false);
  view.elements['.hero-prev'].events.click();
  assert.equal(view.elements['.hero-count'].textContent, '01 / 02');
  view.elements['.hero-pause'].events.click(); assert.equal(view.hasTimer(), false);
  const single = await setup([{ title: 'Only', image_path: 'a.jpg' }]);
  assert.equal(single.elements['.hero-controls'].hidden, true); assert.equal(single.hasTimer(), false);
  const reduced = await setup([{ title: 'One', image_path: 'a.jpg' }, { title: 'Two', image_path: 'b.jpg' }], true);
  assert.equal(reduced.hasTimer(), false); reduced.elements['.hero-pause'].events.click(); assert.equal(reduced.hasTimer(), true);
  console.log('Slideshow behavior checks passed.');
})().catch(error => { console.error(error); process.exitCode = 1; });
