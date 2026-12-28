-- Apply after the store admin migration. Enrolled administrators must use MFA.
create or replace function public.is_store_admin()
returns boolean language sql stable security definer set search_path = '' as $$
  select exists (select 1 from public.store_admins where user_id = auth.uid())
    and (
      not exists (select 1 from auth.mfa_factors where user_id = auth.uid() and status = 'verified')
      or coalesce(auth.jwt() ->> 'aal', '') = 'aal2'
    );
$$;

create function public.admin_mfa_policy_ready()
returns boolean language sql immutable set search_path = '' as $$ select true; $$;
revoke all on function public.admin_mfa_policy_ready() from public, anon;
grant execute on function public.admin_mfa_policy_ready() to authenticated;
grant select on public.store_admins to service_role;

-- Recovery attempts are limited per verified password account, across all clients.
create table public.admin_mfa_recovery_limits (
  user_id uuid primary key references auth.users(id) on delete cascade,
  window_started_at timestamptz not null,
  attempts integer not null
);
alter table public.admin_mfa_recovery_limits enable row level security;
revoke all on public.admin_mfa_recovery_limits from public, anon, authenticated;

create function public.reserve_admin_mfa_recovery_attempt(p_user_id uuid)
returns boolean language plpgsql security definer set search_path = '' as $$
declare n integer;
begin
  insert into public.admin_mfa_recovery_limits (user_id, window_started_at, attempts)
  values (p_user_id, pg_catalog.now(), 1)
  on conflict (user_id) do update set
    attempts = case when admin_mfa_recovery_limits.window_started_at < pg_catalog.now() - interval '15 minutes'
      then 1 else admin_mfa_recovery_limits.attempts + 1 end,
    window_started_at = case when admin_mfa_recovery_limits.window_started_at < pg_catalog.now() - interval '15 minutes'
      then pg_catalog.now() else admin_mfa_recovery_limits.window_started_at end
  returning attempts into n;
  return n <= 5;
end;
$$;
revoke all on function public.reserve_admin_mfa_recovery_attempt(uuid) from public, anon, authenticated;
grant execute on function public.reserve_admin_mfa_recovery_attempt(uuid) to service_role;
