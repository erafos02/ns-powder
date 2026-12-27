-- Run only against a disposable PostgreSQL cluster with no existing app roles.
\set ON_ERROR_STOP on
create role anon nologin;
create role authenticated nologin;
create schema auth;
create table auth.users (id uuid primary key);
create function auth.uid() returns uuid language sql stable as $$
  select nullif(current_setting('request.jwt.claim.sub', true), '')::uuid;
$$;
create table public.products (id integer);
create table public.orders (id integer, status text);
create table public.order_items (id integer);
\ir ../supabase/migrations/20261227000001_store_admin.sql
insert into auth.users values ('00000000-0000-0000-0000-000000000001'), ('00000000-0000-0000-0000-000000000002');
insert into public.store_admins values ('00000000-0000-0000-0000-000000000001');
\ir ../supabase/migrations/20261227000005_slideshow_settings.sql

set role anon;
do $$ begin
  if (select interval_seconds from public.slideshow_settings) <> 6 then raise exception 'public read failed'; end if;
  begin
    update public.slideshow_settings set autoplay_enabled = false;
    raise exception 'anonymous update was permitted';
  exception when insufficient_privilege then null; end;
end $$;
reset role;
set role authenticated;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000002', false);
do $$ declare changed integer; begin
  update public.slideshow_settings set autoplay_enabled = false;
  get diagnostics changed = row_count;
  if changed <> 0 then raise exception 'non-admin update was permitted'; end if;
end $$;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000001', false);
do $$ declare changed integer; begin
  update public.slideshow_settings set autoplay_enabled = false, interval_seconds = 12;
  get diagnostics changed = row_count;
  if changed <> 1 then raise exception 'admin update failed'; end if;
  begin
    update public.slideshow_settings set interval_seconds = 1;
    raise exception 'invalid interval was permitted';
  exception when check_violation then null; end;
  begin
    update public.slideshow_settings set interval_seconds = 121;
    raise exception 'excessive interval was permitted';
  exception when check_violation then null; end;
  begin
    delete from public.slideshow_settings;
    raise exception 'settings deletion was permitted';
  exception when insufficient_privilege then null; end;
end $$;
reset role;
do $$ begin
  if not exists (select from public.slideshow_settings where autoplay_enabled = false and interval_seconds = 12) then
    raise exception 'settings did not persist';
  end if;
end $$;
