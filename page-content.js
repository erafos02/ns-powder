// Page content is public text maintained by store administrators.
(async () => {
  const page = document.querySelector('[data-content-page]');
  if (!page) return;
  const status = page.querySelector('.page-content-status');
  const container = page.querySelector('.page-content-blocks');
  const name = page.dataset.contentPage;
  const contactMethods = page.querySelector('.contact-methods');
  const trackLink = page.querySelector('.content-track-link');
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
    if (name === 'contact') {
      const layout = [];
      let insertedMethods = false;
      let firstFaq = true;
      for (let i = 0; i < entries.length;) {
        if (contactMethods && !insertedMethods && entries[i].kind !== 'intro') {
          layout.push(contactMethods); insertedMethods = true;
        }
        const hasHeading = entries[i].kind === 'section' && entries[i + 1]?.kind === 'faq';
        if (hasHeading || entries[i].kind === 'faq') {
          const group = document.createElement('section'); group.className = 'faq-section';
          group.setAttribute('aria-label', 'Frequently asked questions');
          const lead = document.createElement('div'); lead.className = 'faq-section-lead';
          if (hasHeading) {
            const headingBlock = blocks[i++];
            const heading = headingBlock.querySelector('h2');
            const match = heading.textContent.match(/(\s+\S+\s*)$/);
            if (match && heading.textContent.length > match[0].length) {
              const accent = document.createElement('span'); accent.textContent = match[0];
              heading.textContent = heading.textContent.slice(0, -match[0].length);
              heading.append(accent);
            }
            lead.append(headingBlock);
          }
          if (firstFaq && trackLink) lead.append(trackLink);
          const list = document.createElement('div'); list.className = 'faq-section-list';
          while (i < entries.length && entries[i].kind === 'faq') list.append(blocks[i++]);
          group.append(lead, list);
          if (firstFaq) { container.removeAttribute('id'); group.id = 'faq-heading'; firstFaq = false; }
          layout.push(group);
        } else layout.push(blocks[i++]);
      }
      if (contactMethods && !insertedMethods) layout.push(contactMethods);
      container.replaceChildren(...layout);
      if (!firstFaq && window.location.hash === '#faq-heading') document.getElementById('faq-heading')?.scrollIntoView();
    } else container.replaceChildren(...blocks);
    status.textContent = entries.length ? '' : 'No content has been added yet.';
  } catch {
    status.textContent = 'Content is unavailable right now. Please try again later.';
  }
})();
