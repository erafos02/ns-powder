-- Run only against a disposable PostgreSQL cluster with no existing app roles.
\set ON_ERROR_STOP on
create role anon nologin;
create role authenticated nologin;
create schema auth;
create table auth.users (id uuid primary key);
create function auth.uid() returns uuid language sql stable as $$ select nullif(current_setting('request.jwt.claim.sub', true), '')::uuid; $$;
create table public.products (id integer);
create table public.orders (id integer, status text);
create table public.order_items (id integer);
\ir ../supabase/migrations/20261227000001_store_admin.sql
insert into auth.users values ('00000000-0000-0000-0000-000000000001'), ('00000000-0000-0000-0000-000000000002');
insert into public.store_admins values ('00000000-0000-0000-0000-000000000001');
\ir ../supabase/migrations/20261227000007_contact_methods.sql
insert into public.contact_methods (kind, title, description, contact_value, action_label, link_url, active) values
  ('email', 'Visible', 'Description', 'test@example.test', 'Email', 'mailto:test@example.test', true),
  ('other', 'Hidden', 'Description', 'Hidden', 'Visit', 'https://example.test', false);
set role anon;
do $$ begin
  if (select count(*) from public.contact_methods) <> 1 then raise exception 'public must see only visible methods'; end if;
  begin
    insert into public.contact_methods (kind, title, description, contact_value, action_label, link_url) values ('email', 'x', 'x', 'x', 'x', 'mailto:x@example.test');
    raise exception 'anonymous insert permitted';
  exception when insufficient_privilege then null; end;
end $$;
reset role;
set role authenticated;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000002', false);
do $$ declare affected integer; begin
  update public.contact_methods set title='tampered'; get diagnostics affected = row_count;
  if affected <> 0 then raise exception 'non-admin update permitted'; end if;
  delete from public.contact_methods; get diagnostics affected = row_count;
  if affected <> 0 then raise exception 'non-admin delete permitted'; end if;
  begin
    insert into public.contact_methods (kind, title, description, contact_value, action_label, link_url) values ('email', 'x', 'x', 'x', 'x', 'mailto:x@example.test');
    raise exception 'non-admin insert permitted';
  exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000001', false);
do $$ declare new_id uuid; affected integer; begin
  if (select count(*) from public.contact_methods) <> 2 then raise exception 'admin cannot view hidden methods'; end if;
  insert into public.contact_methods (kind, title, description, contact_value, action_label, link_url) values ('whatsapp', 'Chat', 'Description', '123', 'Chat', 'https://wa.me/123') returning id into new_id;
  update public.contact_methods set active=true, title='Updated' where id=new_id; get diagnostics affected = row_count;
  if affected <> 1 then raise exception 'admin update failed'; end if;
  delete from public.contact_methods where id=new_id; get diagnostics affected = row_count;
  if affected <> 1 then raise exception 'admin delete failed'; end if;
  begin
    insert into public.contact_methods (kind, title, description, contact_value, action_label, link_url) values ('email', 'x', 'x', 'x', 'x', 'javascript:alert(1)');
    raise exception 'unsafe URL permitted';
  exception when check_violation then null; end;
end $$;
reset role;
