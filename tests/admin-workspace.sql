-- Run only in a new disposable PostgreSQL database.
\set ON_ERROR_STOP on
create role anon nologin;
create role authenticated nologin;
create role service_role nologin;
create schema auth;
create table auth.users (id uuid primary key);
create table auth.mfa_factors (user_id uuid, status text, factor_type text);
create function auth.uid() returns uuid language sql stable as $$ select nullif(current_setting('request.jwt.claim.sub', true), '')::uuid $$;
create function auth.jwt() returns jsonb language sql stable as $$ select coalesce(nullif(current_setting('request.jwt.claims', true), '')::jsonb, '{}'::jsonb) $$;
create schema storage;
create table storage.buckets (id text, name text, public boolean, file_size_limit integer, allowed_mime_types text[]);
create table storage.objects (bucket_id text);
\ir ../supabase/migrations/20261227000000_store.sql
\ir ../supabase/migrations/20261227000001_store_admin.sql
\ir ../supabase/migrations/20261227000002_slides.sql
\ir ../supabase/migrations/20261227000003_categories_order_references.sql
\ir ../supabase/migrations/20261227000006_page_content.sql
\ir ../supabase/migrations/20261227000007_contact_methods.sql
\ir ../supabase/migrations/20261227000008_admin_mfa.sql
insert into auth.users values ('00000000-0000-0000-0000-000000000001'), ('00000000-0000-0000-0000-000000000002');
insert into public.store_admins values ('00000000-0000-0000-0000-000000000001');
insert into public.products (id, name, price, active) values ('10000000-0000-0000-0000-000000000001', 'Existing', 10, true);
\ir ../supabase/migrations/20261227000009_admin_stock_and_reorder.sql
insert into public.categories (id, name, sort_order, active) values
 ('20000000-0000-0000-0000-000000000001', 'A', 0, true),
 ('20000000-0000-0000-0000-000000000002', 'B', 0, false),
 ('20000000-0000-0000-0000-000000000003', 'C', 8, true);
insert into public.slides (id, title, image_path, sort_order, active) values
 ('40000000-0000-0000-0000-000000000001', 'First', 'a.png', 0, true),
 ('40000000-0000-0000-0000-000000000002', 'Second', 'b.webp', 1, false);
insert into public.contact_methods (id, kind, title, description, contact_value, action_label, link_url, sort_order, active) values
 ('50000000-0000-0000-0000-000000000001', 'email', 'First', 'Description', 'a@example.test', 'Email', 'mailto:a@example.test', 0, true),
 ('50000000-0000-0000-0000-000000000002', 'email', 'Second', 'Description', 'b@example.test', 'Email', 'mailto:b@example.test', 1, false);
insert into public.page_content (id, page, kind, title, body, sort_order) values
 ('30000000-0000-0000-0000-000000000001', 'about', 'section', 'A', 'Text', 0),
 ('30000000-0000-0000-0000-000000000002', 'about', 'section', 'B', 'Text', 1),
 ('30000000-0000-0000-0000-000000000003', 'contact', 'section', 'C', 'Text', 2);
do $$ begin
 if (select stock_quantity from public.products where name='Existing') is not null then raise exception 'Existing stock was invented'; end if;
 if has_function_privilege('anon', 'public.move_directory_item(text,uuid,uuid,text,boolean)', 'execute') then raise exception 'Anonymous reorder permitted'; end if;
 if has_column_privilege('anon', 'public.products', 'stock_quantity', 'select') then raise exception 'Anonymous stock access permitted'; end if;
end $$;
set role authenticated;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000002', false);
do $$ declare changed integer; begin
 update public.products set stock_quantity=99 where name='Existing';
 get diagnostics changed = row_count;
 if changed <> 0 then raise exception 'Non-admin changed stock'; end if;
 begin
  perform public.move_directory_item('categories', '20000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000001');
  raise exception 'Non-admin reorder permitted';
 exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000001', false);
select public.move_directory_item('slides', '40000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001');
select public.move_directory_item('contact_methods', '50000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000001');
select public.move_directory_item('page_content', '30000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000001', 'about');
do $$ begin
 if (select array_agg(title order by sort_order, id) from public.slides) <> array['Second','First'] then raise exception 'Slide reorder failed'; end if;
 if (select array_agg(title order by sort_order, id) from public.contact_methods) <> array['Second','First'] then raise exception 'Contact reorder failed'; end if;
 if (select sort_order from public.page_content where id='30000000-0000-0000-0000-000000000002') >= (select sort_order from public.page_content where id='30000000-0000-0000-0000-000000000001') then raise exception 'Page reorder failed'; end if;
 if (select sort_order from public.page_content where id='30000000-0000-0000-0000-000000000003') <> 2 then raise exception 'Different page changed'; end if;
end $$;
select public.move_directory_item('categories', '20000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000001');
do $$ begin
 if (select array_agg(name order by sort_order, name, id) from public.categories) <> array['C','A','B'] then raise exception 'Move before failed'; end if;
end $$;
select public.move_directory_item('categories', '20000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000002', null, true);
do $$ begin
 if (select array_agg(name order by sort_order, name, id) from public.categories) <> array['A','B','C'] then raise exception 'Move after failed'; end if;
 begin
  perform public.move_directory_item('page_content', '30000000-0000-0000-0000-000000000003', '30000000-0000-0000-0000-000000000001', 'about');
  raise exception 'Cross-page move permitted';
 exception when raise_exception then if sqlerrm = 'Cross-page move permitted' then raise; end if; end;
 begin
  perform public.move_directory_item('products', '20000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000002');
  raise exception 'Unsupported directory accepted';
 exception when raise_exception then if sqlerrm = 'Unsupported directory accepted' then raise; end if; end;
 update public.products set stock_quantity=5 where name='Existing';
 if (select stock_quantity from public.products where name='Existing') <> 5 then raise exception 'Stock update failed'; end if;
 begin
  update public.products set stock_quantity=-1 where name='Existing';
  raise exception 'Negative stock permitted';
 exception when check_violation then null; end;
end $$;
reset role;
set role anon;
select public.place_order('60000000-0000-0000-0000-000000000001',
 '{"fullName":"Synthetic Customer","phone":"1234567890","deliveryMethod":"Store Pickup"}'::jsonb,
 '[{"id":"10000000-0000-0000-0000-000000000001","quantity":2,"price":10}]'::jsonb);
reset role;
do $$ begin
 if (select stock_quantity from public.products where name='Existing') <> 5 then raise exception 'Checkout behavior changed without authorization'; end if;
end $$;
insert into auth.mfa_factors values ('00000000-0000-0000-0000-000000000001', 'verified', 'totp');
set role authenticated;
select set_config('request.jwt.claims', '{"aal":"aal1"}', false);
do $$ declare changed integer; begin
 update public.products set stock_quantity=99 where name='Existing';
 get diagnostics changed = row_count;
 if changed <> 0 then raise exception 'AAL1 admin changed stock'; end if;
 begin
  perform public.move_directory_item('categories', '20000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000002');
  raise exception 'MFA bypassed';
 exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claims', '{"aal":"aal2"}', false);
select public.move_directory_item('categories', '20000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000002');
reset role;
