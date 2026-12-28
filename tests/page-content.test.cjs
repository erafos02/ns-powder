const assert = require('node:assert/strict');
const { test } = require('node:test');
const fs = require('node:fs');
const vm = require('node:vm');

class Element {
  constructor(tag = 'div') { this.tag = tag; this.children = []; this.dataset = {}; this.textContent = ''; this.className = ''; }
  append(...items) { this.children.push(...items); }
  replaceChildren(...items) { this.children = items; }
}
async function render(pageName, result) {
  const page = new Element('main'), status = new Element('p'), container = new Element('div');
  page.dataset.contentPage = pageName;
  page.querySelector = selector => selector === '.page-content-status' ? status : selector === '.page-content-blocks' ? container : null;
  let requested;
  const context = {
    document: { querySelector: () => page, createElement: tag => new Element(tag) },
    supabaseRequest: async path => { requested = path; if (result instanceof Error) throw result; return typeof result === 'function' ? result(path) : result; }
  };
  await vm.runInNewContext(fs.readFileSync('page-content.js', 'utf8'), context);
  return { status, container, requested };
}

test('renders admin text as text, with ordered intro and FAQ blocks', async () => {
  const data = [{ kind: 'intro', title: '<img src=x onerror=alert(1)>', body: 'First\nSecond' }, { kind: 'faq', title: 'Question?', body: 'Answer' }];
  const { status, container, requested } = await render('contact', data);
  assert.match(requested, /page=eq\.contact&order=sort_order\.asc,id\.asc/);
  assert.equal(status.textContent, ''); assert.equal(container.children.length, 2);
  assert.equal(container.children[0].children[0].textContent, data[0].title);
  assert.equal(container.children[0].children[1].textContent, data[0].body);
  assert.equal(container.children[1].tag, 'details'); assert.equal(container.children[1].children[0].tag, 'summary');
});

test('empty and unavailable content show distinct messages', async () => {
  assert.match((await render('about', [])).status.textContent, /No content/);
  assert.match((await render('about', new Error('offline'))).status.textContent, /unavailable/);
  assert.match((await render('about', [{ kind: 'unsafe', title: 'x', body: 'y' }])).status.textContent, /unavailable/);
});

test('About navigation points to the standalone page and tracking link remains', () => {
  for (const file of ['index.html', 'products.html', 'contact.html', 'track-order.html', 'account.html', 'about.html']) {
    const html = fs.readFileSync(file, 'utf8');
    assert.match(html, /href="about\.html"/); assert.doesNotMatch(html, /href="(?:index\.html)?#about"/);
  }
  assert.match(fs.readFileSync('contact.html', 'utf8'), /id="faq-heading"/);
  assert.match(fs.readFileSync('contact.html', 'utf8'), /href="track-order\.html">TRACK YOUR ORDER/);
});


test('loads all content pages in order', async () => {
  const entries = Array.from({ length: 101 }, (_, i) => ({ kind: 'section', title: `Heading ${i}`, body: 'Text' }));
  const view = await render('about', path => path.includes('offset=0') ? entries.slice(0, 100) : entries.slice(100));
  assert.equal(view.container.children.length, 101);
  assert.equal(view.container.children[100].children[0].textContent, 'Heading 100');
  assert.match(view.requested, /offset=100/);
});


test('contact methods remain between the intro and other content', async () => {
  const page = new Element('main'), status = new Element('p'), container = new Element('div'), methods = new Element('section');
  page.dataset.contentPage = 'contact';
  page.querySelector = selector => ({ '.page-content-status': status, '.page-content-blocks': container, '.contact-methods': methods })[selector];
  const context = { document: { querySelector: () => page, createElement: tag => new Element(tag) }, supabaseRequest: async () => [{ kind: 'intro', title: 'Hello', body: 'Intro' }, { kind: 'faq', title: 'Question', body: 'Answer' }] };
  await vm.runInNewContext(fs.readFileSync('page-content.js', 'utf8'), context);
  assert.equal(container.children[0].className, 'content-block content-block--intro');
  assert.equal(container.children[1], methods);
  assert.equal(container.children[2].tag, 'details');
});
