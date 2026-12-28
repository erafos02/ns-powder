-- Apply after the store admin migration. Contact information is public.
create table public.contact_methods (
  id uuid primary key default gen_random_uuid(),
  kind text not null check (kind in ('whatsapp', 'instagram', 'email', 'other')),
  title text not null check (char_length(trim(title)) between 1 and 100),
  description text not null check (char_length(trim(description)) between 1 and 300),
  contact_value text not null check (char_length(trim(contact_value)) between 1 and 150),
  badge text not null default '' check (char_length(badge) <= 60),
  note text not null default '' check (char_length(note) <= 200),
  action_label text not null check (char_length(trim(action_label)) between 1 and 60),
  link_url text not null check (char_length(link_url) <= 2048 and link_url ~* '^(https://[^[:space:]]+|mailto:[^[:space:]?@]+@[^[:space:]?@]+)$' and link_url !~* '%0[ad]'),
  sort_order integer not null default 0,
  active boolean not null default false
);
alter table public.contact_methods enable row level security;
revoke all on public.contact_methods from public, anon, authenticated;
grant select on public.contact_methods to anon, authenticated;
grant insert, update, delete on public.contact_methods to authenticated;
create policy "Public reads active contact methods" on public.contact_methods
  for select to anon, authenticated using (active);
create policy "Admins manage contact methods" on public.contact_methods
  for all to authenticated using (public.is_store_admin()) with check (public.is_store_admin());
