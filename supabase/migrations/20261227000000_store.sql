-- Run once in the intended Supabase project. No example products are inserted.
create table public.products (
  id uuid primary key default gen_random_uuid(),
  name text not null check (char_length(trim(name)) between 1 and 150),
  detail text not null default '',
  price numeric(10,2) not null check (price >= 0),
  original_price numeric(10,2) check (original_price >= price),
  image_url text,
  active boolean not null default false
);
create table public.orders (
  id uuid primary key,
  created_at timestamptz not null default now(),
  customer jsonb not null,
  total numeric(12,2) not null default 0,
  status text not null default 'new'
);
create table public.order_items (
  order_id uuid not null references public.orders(id),
  product_id uuid not null references public.products(id),
  product_name text not null,
  product_detail text not null,
  unit_price numeric(10,2) not null,
  quantity integer not null check (quantity between 1 and 99),
  primary key (order_id, product_id)
);

alter table public.products enable row level security;
alter table public.orders enable row level security;
alter table public.order_items enable row level security;
revoke all on public.products, public.orders, public.order_items from anon, authenticated;
grant select (id, name, detail, price, original_price, image_url, active) on public.products to anon, authenticated;
create policy "Active products are public" on public.products for select to anon, authenticated using (active);

-- The caller supplies only a request ID, contact details, and product selections.
-- Product details and prices are copied from locked database rows in the same transaction.
create function public.place_order(p_id uuid, p_customer jsonb, p_items jsonb)
returns uuid language plpgsql security definer set search_path = '' as $$
declare
  item jsonb;
  product public.products%rowtype;
  quantity integer;
  total_amount numeric(12,2) := 0;
  inserted_id uuid;
  required_field text;
begin
  if p_id is null or jsonb_typeof(p_customer) is distinct from 'object'
     or jsonb_typeof(p_items) is distinct from 'array' then
    raise exception 'Invalid order';
  end if;
  if jsonb_array_length(p_items) not between 1 and 50 then raise exception 'Invalid order'; end if;
  if length(trim(coalesce(p_customer->>'fullName', ''))) not between 1 and 100
     or coalesce(p_customer->>'phone', '') !~ '^\+?[0-9][0-9 -]{8,18}[0-9]$'
     or coalesce(p_customer->>'deliveryMethod', '') not in ('Home Delivery', 'Store Pickup') then
    raise exception 'Invalid contact details';
  end if;
  if p_customer->>'deliveryMethod' = 'Home Delivery' then
    foreach required_field in array array['house','street','city','pincode','district','state'] loop
      if length(trim(coalesce(p_customer->>required_field, ''))) not between 1 and 150 then raise exception 'Invalid address'; end if;
    end loop;
    if p_customer->>'pincode' !~ '^[0-9]{6}$' then raise exception 'Invalid address'; end if;
  end if;
  if length(coalesce(p_customer->>'landmark', '')) > 150 then raise exception 'Invalid address'; end if;
  -- Only retain the fields the store needs, even if a caller submits extra data.
  insert into public.orders (id, customer) values (p_id, jsonb_build_object(
    'fullName', p_customer->>'fullName', 'phone', p_customer->>'phone',
    'deliveryMethod', p_customer->>'deliveryMethod', 'house', p_customer->>'house',
    'street', p_customer->>'street', 'landmark', p_customer->>'landmark',
    'city', p_customer->>'city', 'pincode', p_customer->>'pincode',
    'district', p_customer->>'district', 'state', p_customer->>'state'))
    on conflict (id) do nothing returning id into inserted_id;
  if inserted_id is null then return p_id; end if;
  for item in select value from jsonb_array_elements(p_items) loop
    if jsonb_typeof(item) <> 'object' or coalesce(item->>'quantity', '') !~ '^[1-9][0-9]?$' then raise exception 'Invalid item'; end if;
    quantity := (item->>'quantity')::integer;
    select * into product from public.products where id = (item->>'id')::uuid and active for share;
    if not found or product.price is distinct from (item->>'price')::numeric then raise exception 'Product unavailable or price changed'; end if;
    insert into public.order_items values (p_id, product.id, product.name, product.detail, product.price, quantity);
    total_amount := total_amount + product.price * quantity;
  end loop;
  update public.orders set total = total_amount where id = p_id;
  return p_id;
end;
$$;
revoke all on function public.place_order(uuid, jsonb, jsonb) from public;
grant execute on function public.place_order(uuid, jsonb, jsonb) to anon, authenticated;
