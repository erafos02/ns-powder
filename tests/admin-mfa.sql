\set ON_ERROR_STOP on
-- Test database only: the harness creates synthetic auth roles, users, and factors.
insert into auth.users(id) values ('12345678-1234-4123-8123-123456789012'), ('87654321-1234-4123-8123-123456789012');
insert into public.store_admins(user_id) values ('12345678-1234-4123-8123-123456789012');
insert into public.products(id,name,price,active) values
  ('11111111-1111-4111-8111-111111111111','Public',1,true),
  ('22222222-2222-4222-8222-222222222222','Hidden',1,false);
set role authenticated;
select set_config('request.jwt.claim.sub','12345678-1234-4123-8123-123456789012',false);
select set_config('request.jwt.claims','{"aal":"aal1"}',false);
do $$ begin
  if not public.admin_mfa_policy_ready() or not public.is_store_admin() then raise exception 'Unenrolled admin must retain access'; end if;
  if (select count(*) from public.products) <> 2 then raise exception 'Unenrolled admin cannot see hidden products'; end if;
end $$;
reset role;
insert into auth.mfa_factors(user_id,status,factor_type) values ('12345678-1234-4123-8123-123456789012','verified','totp');
set role authenticated;
do $$ declare changed integer; begin
  if public.is_store_admin() then raise exception 'AAL1 admin bypassed MFA'; end if;
  if (select count(*) from public.products) <> 1 then raise exception 'AAL1 admin can see hidden products'; end if;
  update public.products set price=2 where id='22222222-2222-4222-8222-222222222222';
  get diagnostics changed = row_count;
  if changed <> 0 then raise exception 'AAL1 admin updated product'; end if;
end $$;
select set_config('request.jwt.claims','{"aal":"aal2"}',false);
do $$ declare changed integer; begin
  if not public.is_store_admin() then raise exception 'AAL2 admin denied'; end if;
  update public.products set price=2 where id='22222222-2222-4222-8222-222222222222';
  get diagnostics changed = row_count;
  if changed <> 1 then raise exception 'AAL2 admin cannot update product'; end if;
end $$;
select set_config('request.jwt.claim.sub','87654321-1234-4123-8123-123456789012',false);
do $$ begin
  if public.is_store_admin() then raise exception 'Non-admin gained access'; end if;
end $$;
reset role;
do $$ begin
  if has_function_privilege('authenticated','public.reserve_admin_mfa_recovery_attempt(uuid)','EXECUTE') or has_function_privilege('anon','public.reserve_admin_mfa_recovery_attempt(uuid)','EXECUTE') then raise exception 'Recovery limiter exposed to client'; end if;
  if not has_function_privilege('service_role','public.reserve_admin_mfa_recovery_attempt(uuid)','EXECUTE') then raise exception 'Service cannot reserve recovery attempt'; end if;
end $$;
set role service_role;
do $$ begin
  for n in 1..5 loop
    if not public.reserve_admin_mfa_recovery_attempt('12345678-1234-4123-8123-123456789012') then raise exception 'Valid recovery attempt denied'; end if;
  end loop;
  if public.reserve_admin_mfa_recovery_attempt('12345678-1234-4123-8123-123456789012') then raise exception 'Recovery limit bypassed'; end if;
end $$;
reset role;
update public.admin_mfa_recovery_limits set window_started_at = now() - interval '16 minutes';
set role service_role;
do $$ begin
  if not public.reserve_admin_mfa_recovery_attempt('12345678-1234-4123-8123-123456789012') then raise exception 'Expired recovery window did not reset'; end if;
end $$;
reset role;
