-- Apply after the store, admin and slides migrations.
create table public.slideshow_settings (
  id boolean primary key default true check (id),
  autoplay_enabled boolean not null default true,
  interval_seconds integer not null default 6 check (interval_seconds between 2 and 120)
);
insert into public.slideshow_settings (id) values (true);

alter table public.slideshow_settings enable row level security;
revoke all on public.slideshow_settings from public, anon, authenticated;
grant select on public.slideshow_settings to anon, authenticated;
grant update (autoplay_enabled, interval_seconds) on public.slideshow_settings to authenticated;
create policy "Public reads slideshow settings" on public.slideshow_settings
  for select to anon, authenticated using (true);
create policy "Admins update slideshow settings" on public.slideshow_settings
  for update to authenticated using (public.is_store_admin()) with check (public.is_store_admin());
