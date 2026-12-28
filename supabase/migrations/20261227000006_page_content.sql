-- Apply after the store and store_admin migrations. Content is public; only store admins may change it.
create table public.page_content (
  id uuid primary key default gen_random_uuid(),
  page text not null check (page in ('about', 'contact')),
  kind text not null check (kind in ('intro', 'section', 'faq')),
  title text not null check (char_length(trim(title)) between 1 and 150),
  body text not null check (char_length(trim(body)) between 1 and 4000),
  sort_order integer not null default 0
);
alter table public.page_content enable row level security;
revoke all on public.page_content from public, anon, authenticated;
grant select on public.page_content to anon, authenticated;
grant insert, update, delete on public.page_content to authenticated;
create policy "Public reads page content" on public.page_content for select to anon, authenticated using (true);
create policy "Admins manage page content" on public.page_content for all to authenticated
  using (public.is_store_admin()) with check (public.is_store_admin());

insert into public.page_content (page, kind, title, body, sort_order) values
  ('about', 'intro', 'THE WORK IS WORTH IT.', E'It''s the early mornings. The last rep. The choice to keep going. At NutrinSports, we believe progress is built one day at a time.\n\nWherever you are on your journey, we''re here for the work you put in.', 0),
  ('contact', 'intro', 'LET’S CONNECT.', 'Find answers to common questions about ordering.', 0),
  ('contact', 'section', 'FREQUENTLY ASKED QUESTIONS.', 'Everything you need to know about the store right now.', 10),
  ('contact', 'faq', 'Can I place an order?', 'Add products to your bag and submit your order at checkout. Payment and delivery arrangements will be confirmed by the store.', 20),
  ('contact', 'faq', 'How can I track my order?', 'Visit the track order page and enter your order reference and phone number.', 30);
