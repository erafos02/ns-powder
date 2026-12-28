-- Apply after all previous store, page-content and contact-method migrations.
-- A NULL quantity means the administrator has not recorded stock. It does not
-- change checkout or reserve inventory.
alter table public.products add column stock_quantity integer
  check (stock_quantity is null or stock_quantity >= 0);
grant select (stock_quantity) on public.products to authenticated;

-- Move an item before or after another item in the same directory. The whole reorder is
-- one transaction and the existing admin/MFA and row-level policies still apply.
create function public.move_directory_item(p_directory text, p_item uuid, p_before uuid, p_page text default null, p_after boolean default false)
returns void language plpgsql security invoker set search_path = '' as $$
declare
  ids uuid[];
  position integer;
  updated integer;
  predicate text;
  ordering text;
begin
  if not coalesce(public.is_store_admin(), false) then
    raise exception 'Administrator access required' using errcode = '42501';
  end if;
  if p_directory not in ('categories', 'slides', 'page_content', 'contact_methods')
     or p_item is null or p_before is null then
    raise exception 'Invalid directory or item';
  end if;
  if p_directory = 'page_content' then
    if p_page not in ('about', 'contact') or p_page is null then raise exception 'Choose a page'; end if;
    predicate := 'page = $1';
  else
    if p_page is not null then raise exception 'Unexpected page'; end if;
    predicate := '$1::text is null';
  end if;
  if p_item = p_before then return; end if;
  perform pg_catalog.pg_advisory_xact_lock(pg_catalog.hashtext('nutrin-directory:' || p_directory || ':' || coalesce(p_page, '')));
  ordering := case when p_directory = 'categories' then 'sort_order, name, id' else 'sort_order, id' end;
  execute format('select id from public.%I where %s order by %s for update', p_directory, predicate, ordering) using p_page;
  execute format('select array_agg(id order by %s) from public.%I where %s', ordering, p_directory, predicate)
    into ids using p_page;
  if not (p_item = any(ids)) or not (p_before = any(ids)) or ids is null then
    raise exception 'Items no longer exist in this directory. Refresh and try again.';
  end if;
  ids := array_remove(ids, p_item);
  position := array_position(ids, p_before);
  if coalesce(p_after, false) then position := position + 1; end if;
  ids := ids[1:position-1] || array[p_item] || ids[position:cardinality(ids)];
  execute format('update public.%I as entry set sort_order = ordered.position::integer - 1 from unnest($1::uuid[]) with ordinality as ordered(id, position) where entry.id = ordered.id', p_directory)
    using ids;
  get diagnostics updated = row_count;
  if updated <> cardinality(ids) then raise exception 'Could not reorder all items'; end if;
end;
$$;
revoke all on function public.move_directory_item(text, uuid, uuid, text, boolean) from public, anon;
grant execute on function public.move_directory_item(text, uuid, uuid, text, boolean) to authenticated;
