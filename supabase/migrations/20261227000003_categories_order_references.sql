-- Apply after the store, admin and slides migrations.
create table public.categories (
  id uuid primary key default gen_random_uuid(),
  name text not null check (char_length(trim(name)) between 1 and 150),
  image_path text check (image_path is null or image_path ~ '^[a-f0-9-]+\.(jpg|png|webp)$'),
  sort_order integer not null default 0,
  active boolean not null default false
);
alter table public.categories enable row level security;
grant select on public.categories to anon, authenticated;
grant insert, update, delete on public.categories to authenticated;
create policy "Public reads active categories" on public.categories for select to anon, authenticated using (active);
create policy "Admins manage categories" on public.categories for all to authenticated
  using (public.is_store_admin()) with check (public.is_store_admin());
alter table public.products add column category_id uuid references public.categories(id) on delete set null;
grant select (category_id) on public.products to anon, authenticated;

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('categories', 'categories', true, 10485760, array['image/jpeg', 'image/png', 'image/webp']);
create policy "Admins upload categories" on storage.objects for insert to authenticated
  with check (bucket_id = 'categories' and public.is_store_admin());

-- References are separate from the request UUID so retries retain their original order.
create function public.new_order_reference() returns text language sql volatile set search_path = '' as $$
  select (10000000000::bigint + floor(random() * 90000000000)::bigint)::text;
$$;
alter table public.orders add column reference_id text;
alter table public.orders add constraint orders_reference_id_key unique (reference_id);
alter table public.orders add constraint orders_reference_id_format check (reference_id ~ '^[0-9]{11}$');
do $$
declare row_id uuid;
begin
  for row_id in select id from public.orders where reference_id is null loop
    loop
      begin
        update public.orders set reference_id = public.new_order_reference() where id = row_id;
        exit;
      exception when unique_violation then null;
      end;
    end loop;
  end loop;
end $$;
alter table public.orders alter column reference_id set default public.new_order_reference();
alter table public.orders alter column reference_id set not null;

-- Keep the existing transactional validation and UUID-based idempotency.
alter function public.place_order(uuid, jsonb, jsonb) rename to place_order_with_request_id;
revoke all on function public.place_order_with_request_id(uuid, jsonb, jsonb) from public, anon, authenticated;
create function public.place_order(p_id uuid, p_customer jsonb, p_items jsonb)
returns text language plpgsql security definer set search_path = '' as $$
declare constraint_name text; result text;
begin
  loop
    begin
      perform public.place_order_with_request_id(p_id, p_customer, p_items);
      select reference_id into result from public.orders where id = p_id;
      return result;
    exception when unique_violation then
      get stacked diagnostics constraint_name = CONSTRAINT_NAME;
      if constraint_name <> 'orders_reference_id_key' then raise; end if;
    end;
  end loop;
end $$;
revoke all on function public.place_order(uuid, jsonb, jsonb) from public;
grant execute on function public.place_order(uuid, jsonb, jsonb) to anon, authenticated;
