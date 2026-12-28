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
\ir ../supabase/migrations/20261227000006_page_content.sql
set role anon;
do $$ begin
  if (select count(*) from public.page_content) <> 5 then raise exception 'seeded content is not publicly readable'; end if;
  begin
    insert into public.page_content (page, kind, title, body) values ('about', 'section', 'x', 'y');
    raise exception 'anonymous insert was permitted';
  exception when insufficient_privilege then null; end;
end $$;
reset role;
set role authenticated;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000002', false);
do $$ declare affected integer; begin
  update public.page_content set title = 'tampered'; get diagnostics affected = row_count;
  if affected <> 0 then raise exception 'non-admin update was permitted'; end if;
  delete from public.page_content; get diagnostics affected = row_count;
  if affected <> 0 then raise exception 'non-admin delete was permitted'; end if;
  begin
    insert into public.page_content (page, kind, title, body) values ('contact', 'faq', 'x', 'y');
    raise exception 'non-admin insert was permitted';
  exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000001', false);
do $$ declare new_id uuid; affected integer; begin
  insert into public.page_content (page, kind, title, body, sort_order) values ('contact', 'faq', 'Question', 'Answer', 40) returning id into new_id;
  update public.page_content set title = 'Updated', body = 'Updated answer' where id = new_id;
  get diagnostics affected = row_count; if affected <> 1 then raise exception 'admin update failed'; end if;
  delete from public.page_content where id = new_id;
  get diagnostics affected = row_count; if affected <> 1 then raise exception 'admin delete failed'; end if;
  begin
    insert into public.page_content (page, kind, title, body) values ('other', 'section', 'x', 'y');
    raise exception 'invalid page was permitted';
  exception when check_violation then null; end;
end $$;
reset role;
