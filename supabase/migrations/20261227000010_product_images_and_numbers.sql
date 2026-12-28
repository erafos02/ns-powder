-- Apply once after all earlier store and admin migrations.
-- Keep product numbers private to store administrators, including MFA checks.
create table public.product_admin_numbers (
  product_id uuid primary key references public.products(id) on delete cascade,
  product_number text not null check (
    char_length(trim(product_number)) between 1 and 80
    and product_number !~ '[[:cntrl:]]'
  )
);
alter table public.product_admin_numbers enable row level security;
revoke all on public.product_admin_numbers from public, anon, authenticated;
grant select, insert, update, delete on public.product_admin_numbers to authenticated;
create policy "Admins manage product numbers" on public.product_admin_numbers
  for all to authenticated using (public.is_store_admin()) with check (public.is_store_admin());

-- Save a product and its optional number in one transaction. Existing image_url
-- values remain valid and other clients may continue to use the products table.
create function public.save_admin_product(
  p_id uuid, p_name text, p_detail text, p_price numeric, p_original_price numeric,
  p_image_url text, p_category_id uuid, p_active boolean, p_stock_quantity integer,
  p_product_number text
) returns uuid language plpgsql security invoker set search_path = '' as $$
declare saved_id uuid;
begin
  if not coalesce(public.is_store_admin(), false) then
    raise exception 'Administrator access required' using errcode = '42501';
  end if;
  if p_id is null then
    insert into public.products (name, detail, price, original_price, image_url, category_id, active, stock_quantity)
    values (p_name, p_detail, p_price, p_original_price, p_image_url, p_category_id, p_active, p_stock_quantity)
    returning id into saved_id;
  else
    update public.products set name = p_name, detail = p_detail, price = p_price,
      original_price = p_original_price, image_url = p_image_url, category_id = p_category_id,
      active = p_active, stock_quantity = p_stock_quantity
      where id = p_id returning id into saved_id;
    if saved_id is null then raise exception 'Product not found. Refresh and try again.'; end if;
  end if;
  if p_product_number is null or trim(p_product_number) = '' then
    delete from public.product_admin_numbers where product_id = saved_id;
  else
    insert into public.product_admin_numbers (product_id, product_number)
      values (saved_id, trim(p_product_number))
      on conflict (product_id) do update set product_number = excluded.product_number;
  end if;
  return saved_id;
end;
$$;
revoke all on function public.save_admin_product(uuid,text,text,numeric,numeric,text,uuid,boolean,integer,text) from public, anon;
grant execute on function public.save_admin_product(uuid,text,text,numeric,numeric,text,uuid,boolean,integer,text) to authenticated;

-- Images are public so the storefront can display them. Only admins may upload.
insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('product-images', 'product-images', true, 10485760, array['image/jpeg', 'image/png', 'image/webp']);
create policy "Admins upload product images" on storage.objects for insert to authenticated
  with check (bucket_id = 'product-images' and public.is_store_admin());
