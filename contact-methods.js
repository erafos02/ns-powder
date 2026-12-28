// Contact details are public and maintained by store administrators.
(async () => {
  const section = document.querySelector('.contact-methods');
  if (!section) return;
  const status = section.querySelector('.contact-methods-status');
  const grid = section.querySelector('.contact-methods-grid');
  const icons = {
    whatsapp: 'M20 11.5a8 8 0 0 1-11.8 7L4 20l1.4-4A8 8 0 1 1 20 11.5ZM8.5 8.2c.3 3.5 3 6.2 6.5 6.5l1-1.5-2-1-1 .8a7 7 0 0 1-2.8-2.8l.8-1-1-2-1.5 1Z',
    instagram: 'M7 3h10a4 4 0 0 1 4 4v10a4 4 0 0 1-4 4H7a4 4 0 0 1-4-4V7a4 4 0 0 1 4-4Zm5 5a4 4 0 1 0 0 8 4 4 0 0 0 0-8Zm5-1h.01',
    email: 'M3 6h18v12H3V6Zm0 1 9 7 9-7',
    other: 'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18'
  };
  function safeLink(value) {
    if (typeof value !== 'string' || /[\s\u0000-\u001f\u007f]|%0[ad]/i.test(value)) return null;
    try {
      const url = new URL(value);
      if (url.protocol === 'https:' && url.hostname && !url.username && !url.password) return url.href;
      if (url.protocol === 'mailto:' && /^mailto:[^?@]+@[^?@]+$/i.test(value)) return url.href;
    } catch { /* Ignore invalid links. */ }
    return null;
  }
  function text(tag, className, value) {
    const node = document.createElement(tag); node.className = className; node.textContent = value; return node;
  }
  try {
    const entries = [];
    const pageSize = 100;
    for (let offset = 0; ; offset += pageSize) {
      const rows = await supabaseRequest(`contact_methods?select=kind,title,description,contact_value,badge,note,action_label,link_url&active=eq.true&order=sort_order.asc,id.asc&limit=${pageSize}&offset=${offset}`);
      if (!Array.isArray(rows) || rows.length > pageSize) throw new Error('Invalid contact details');
      entries.push(...rows);
      if (rows.length < pageSize) break;
    }
    const cards = entries.map(entry => {
      const link = safeLink(entry?.link_url);
      if (!entry || !Object.hasOwn(icons, entry.kind) || !link || !['title', 'description', 'contact_value', 'badge', 'note', 'action_label'].every(key => typeof entry[key] === 'string')) return null;
      const card = document.createElement('article'); card.className = 'contact-method-card';
      const top = document.createElement('div'); top.className = 'contact-method-top';
      const icon = document.createElement('span'); icon.className = `contact-method-icon contact-method-icon--${entry.kind}`;
      const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
      svg.setAttribute('viewBox', '0 0 24 24'); svg.setAttribute('fill', 'none'); svg.setAttribute('stroke', 'currentColor'); svg.setAttribute('stroke-width', '1.6'); svg.setAttribute('aria-hidden', 'true');
      const path = document.createElementNS('http://www.w3.org/2000/svg', 'path'); path.setAttribute('d', icons[entry.kind]); svg.append(path); icon.append(svg); top.append(icon);
      if (entry.badge) top.append(text('span', 'contact-method-badge', entry.badge));
      card.append(top, text('h3', 'contact-method-title', entry.title), text('p', 'contact-method-description', entry.description), text('p', 'contact-method-value', entry.contact_value));
      if (entry.note) card.append(text('p', 'contact-method-note', entry.note));
      const action = text('a', 'contact-method-action', entry.action_label); action.href = link;
      const arrow = text('span', '', '↗'); arrow.setAttribute('aria-hidden', 'true'); action.append(arrow);
      const actionWrap = document.createElement('div'); actionWrap.className = 'contact-method-action-wrap'; actionWrap.append(action); card.append(actionWrap);
      return card;
    }).filter(Boolean);
    grid.replaceChildren(...cards);
    status.textContent = cards.length < entries.length ? 'Some contact details are unavailable right now.' : cards.length ? '' : 'Contact details are not available yet.';
  } catch {
    status.textContent = 'Contact details are unavailable right now. Please try again later.';
  }
})();
