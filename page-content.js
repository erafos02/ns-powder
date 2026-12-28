// Page content is public text maintained by store administrators.
(async () => {
  const page = document.querySelector('[data-content-page]');
  if (!page) return;
  const status = page.querySelector('.page-content-status');
  const container = page.querySelector('.page-content-blocks');
  const name = page.dataset.contentPage;
  const contactMethods = page.querySelector('.contact-methods');
  if (name !== 'about' && name !== 'contact') return;
  try {
    const entries = [];
    const pageSize = 100;
    for (let offset = 0; ; offset += pageSize) {
      const rows = await supabaseRequest(`page_content?select=kind,title,body&page=eq.${name}&order=sort_order.asc,id.asc&limit=${pageSize}&offset=${offset}`);
      if (!Array.isArray(rows) || rows.length > pageSize) throw new Error('Invalid page content');
      entries.push(...rows);
      if (rows.length < pageSize) break;
    }
    const blocks = entries.map(entry => {
      if (!['intro', 'section', 'faq'].includes(entry.kind) || typeof entry.title !== 'string' || typeof entry.body !== 'string') throw new Error('Invalid page content');
      const block = document.createElement(entry.kind === 'faq' ? 'details' : 'section');
      block.className = `content-block content-block--${entry.kind}`;
      const heading = document.createElement(entry.kind === 'faq' ? 'summary' : 'h2');
      heading.textContent = entry.title;
      const body = document.createElement('p');
      body.textContent = entry.body;
      block.append(heading, body);
      return block;
    });
    if (contactMethods) {
      const firstNonIntro = entries.findIndex(entry => entry.kind !== 'intro');
      blocks.splice(firstNonIntro < 0 ? blocks.length : firstNonIntro, 0, contactMethods);
    }
    container.replaceChildren(...blocks);
    status.textContent = entries.length ? '' : 'No content has been added yet.';
  } catch {
    status.textContent = 'Content is unavailable right now. Please try again later.';
  }
})();
