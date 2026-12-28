-- Run only in a new disposable PostgreSQL database.
\set ON_ERROR_STOP on
\ir admin-workspace.sql
update public.products set image_url='https://legacy.example.test/existing.png' where name='Existing';
alter table storage.objects enable row level security;
grant usage on schema storage to anon, authenticated;
grant select, insert on storage.objects to anon, authenticated;
\ir ../supabase/migrations/20261227000010_product_images_and_numbers.sql

do $$ begin
 if (select image_url from public.products where name='Existing') <> 'https://legacy.example.test/existing.png' then raise exception 'Migration changed an existing image'; end if;
 if has_table_privilege('anon', 'public.product_admin_numbers', 'select') then raise exception 'Anonymous number access'; end if;
 if has_function_privilege('anon', 'public.save_admin_product(uuid,text,text,numeric,numeric,text,uuid,boolean,integer,text)', 'execute') then raise exception 'Anonymous product save'; end if;
 if not exists (select 1 from storage.buckets where id='product-images' and public and file_size_limit=10485760 and allowed_mime_types @> array['image/jpeg','image/png','image/webp']) then raise exception 'Product bucket is incorrectly configured'; end if;
end $$;
set role anon;
do $$ begin
 begin
  insert into storage.objects (bucket_id) values ('product-images');
  raise exception 'Anonymous image upload permitted';
 exception when insufficient_privilege then null; end;
end $$;
reset role;
set role authenticated;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000002', false);
select set_config('request.jwt.claims', '{"aal":"aal1"}', false);
do $$ begin
 if (select count(*) from public.product_admin_numbers) <> 0 then raise exception 'Non-admin reads product numbers'; end if;
 begin
  perform public.save_admin_product(null,'Unauthorised','',1,null,null,null,true,null,'SKU-1');
  raise exception 'Non-admin product save permitted';
 exception when insufficient_privilege then null; end;
 begin
  insert into storage.objects (bucket_id) values ('product-images');
  raise exception 'Non-admin image upload permitted';
 exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claim.sub', '00000000-0000-0000-0000-000000000001', false);
do $$ begin
 begin
  perform public.save_admin_product(null,'AAL1','',1,null,null,null,true,null,'SKU-1');
  raise exception 'AAL1 product save permitted';
 exception when insufficient_privilege then null; end;
 begin
  insert into storage.objects (bucket_id) values ('product-images');
  raise exception 'AAL1 image upload permitted';
 exception when insufficient_privilege then null; end;
end $$;
select set_config('request.jwt.claims', '{"aal":"aal2"}', false);
do $$ declare new_id uuid; begin
 insert into storage.objects (bucket_id) values ('product-images');
 begin
  insert into storage.objects (bucket_id) values ('unapproved');
  raise exception 'Unexpected bucket upload permitted';
 exception when insufficient_privilege then null; end;
 new_id := public.save_admin_product(null,'New Product','Description',100,120,'https://example.test/new.png',null,true,5,' SKU-12 ');
 if (select product_number from public.product_admin_numbers where product_id=new_id) <> 'SKU-12' then raise exception 'Product number not saved'; end if;
 if (select image_url from public.products where id=new_id) <> 'https://example.test/new.png' then raise exception 'Image not saved'; end if;
 perform public.save_admin_product('10000000-0000-0000-0000-000000000001','Existing','',10,null,'https://legacy.example.test/existing.png',null,true,5,'OLD-1');
 if (select image_url from public.products where name='Existing') <> 'https://legacy.example.test/existing.png' then raise exception 'Old image not preserved'; end if;
 update public.products set detail='Updated by an older admin client' where id='10000000-0000-0000-0000-000000000001';
 if (select product_number from public.product_admin_numbers where product_id='10000000-0000-0000-0000-000000000001') <> 'OLD-1' then raise exception 'Old admin client lost product number'; end if;
 begin
  perform public.save_admin_product(null,'Must Not Exist','',100,null,null,null,true,1,repeat('x',81));
  raise exception 'Invalid number accepted on insert';
 exception when check_violation then null; end;
 if exists (select 1 from public.products where name='Must Not Exist') then raise exception 'Product insert was not atomic'; end if;
 begin
  perform public.save_admin_product(new_id,'Must Roll Back','',100,null,null,null,true,1,repeat('x',81));
  raise exception 'Invalid number accepted';
 exception when check_violation then null; end;
 if (select name from public.products where id=new_id) <> 'New Product' then raise exception 'Product update was not atomic'; end if;
 perform public.save_admin_product(new_id,'New Product','',100,null,null,null,true,5,null);
 if exists (select 1 from public.product_admin_numbers where product_id=new_id) then raise exception 'Product number not removed'; end if;
 insert into public.product_admin_numbers values (new_id,'DELETE-ME');
 delete from public.products where id=new_id;
 if exists (select 1 from public.product_admin_numbers where product_id=new_id) then raise exception 'Product number was not removed on delete'; end if;
end $$;
reset role;
