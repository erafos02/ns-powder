-- Apply after 20261227000000_store.sql. Add administrators separately as described in README.
-- This table is intentionally inaccessible to client roles.
create table public.store_admins (
  user_id uuid primary key references auth.users(id) on delete cascade
);
alter table public.store_admins enable row level security;
revoke all on public.store_admins from public, anon, authenticated;

-- The owner reads the private allowlist; callers can only check their own identity.
create function public.is_store_admin()
returns boolean language sql stable security definer set search_path = '' as $$
  select exists (select 1 from public.store_admins where user_id = auth.uid());
$$;
revoke all on function public.is_store_admin() from public;
grant execute on function public.is_store_admin() to authenticated;

grant insert, update, delete on public.products to authenticated;
create policy "Admins manage products" on public.products for all to authenticated
  using (public.is_store_admin()) with check (public.is_store_admin());
grant select on public.orders, public.order_items to authenticated;
grant update (status) on public.orders to authenticated;
create policy "Admins read orders" on public.orders for select to authenticated
  using (public.is_store_admin());
create policy "Admins update order status" on public.orders for update to authenticated
  using (public.is_store_admin()) with check (public.is_store_admin());
create policy "Admins read order items" on public.order_items for select to authenticated
  using (public.is_store_admin());
