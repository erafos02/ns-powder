-- Apply after the store and store_admin migrations.
create table public.slides (
  id uuid primary key default gen_random_uuid(),
  title text not null check (char_length(trim(title)) between 1 and 150),
  image_path text not null check (image_path ~ '^[a-f0-9-]+\.(jpg|png|webp)$'),
  link_url text check (link_url is null or char_length(link_url) <= 2048),
  sort_order integer not null default 0,
  active boolean not null default false
);
alter table public.slides enable row level security;
grant select on public.slides to anon, authenticated;
grant insert, update, delete on public.slides to authenticated;
create policy "Public reads active slides" on public.slides for select to anon, authenticated using (active);
create policy "Admins manage slides" on public.slides for all to authenticated
  using (public.is_store_admin()) with check (public.is_store_admin());

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('slides', 'slides', true, 10485760, array['image/jpeg', 'image/png', 'image/webp']);
create policy "Admins upload slides" on storage.objects for insert to authenticated
  with check (bucket_id = 'slides' and public.is_store_admin());
