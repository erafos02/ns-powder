-- Apply after the order reference migration. Challenges are private and single-use.
create table public.tracking_challenges (
  id uuid primary key,
  answer text not null,
  expires_at timestamptz not null default (now() + interval '5 minutes')
);
create index tracking_challenges_expires_at_idx on public.tracking_challenges (expires_at);
alter table public.tracking_challenges enable row level security;
revoke all on public.tracking_challenges from public, anon, authenticated;

create function public.create_tracking_challenge(p_id uuid, p_answer text)
returns void language plpgsql security definer set search_path = '' as $$
begin
  delete from public.tracking_challenges where expires_at < now();
  insert into public.tracking_challenges (id, answer) values (p_id, p_answer);
end;
$$;
revoke all on function public.create_tracking_challenge(uuid, text) from public, anon, authenticated;
grant execute on function public.create_tracking_challenge(uuid, text) to service_role;

create function public.consume_tracking_challenge(p_id uuid, p_answer text)
returns boolean language plpgsql security definer set search_path = '' as $$
declare challenge public.tracking_challenges%rowtype;
begin
  -- DELETE makes even an incorrect answer consume the challenge atomically.
  delete from public.tracking_challenges where id = p_id returning * into challenge;
  return coalesce(challenge.expires_at > now() and challenge.answer = p_answer, false);
end;
$$;
revoke all on function public.consume_tracking_challenge(uuid, text) from public, anon, authenticated;
grant execute on function public.consume_tracking_challenge(uuid, text) to service_role;
