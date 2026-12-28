import test from 'node:test';
import assert from 'node:assert/strict';
import { createHandler } from '../supabase/functions/admin-mfa-recovery/handler.mjs';

const user = '12345678-1234-4123-8123-123456789012';
const other = '87654321-1234-4123-8123-123456789012';
const factor = '12345678-1234-4123-8123-123456789099';

function fixture(options = {}) {
  const calls = [];
  const fetchImpl = async (url, init) => {
    const path = new URL(url).pathname + new URL(url).search;
    const body = init.body && JSON.parse(init.body);
    calls.push({ path, body, headers: init.headers, method: init.method });
    const json = (value, status = 200) => new Response(JSON.stringify(value), { status });
    if (path.includes('grant_type=password')) return options.badPassword ? json({}, 400) : json({ user: { id: user, email_confirmed_at: '2026-01-01' } });
    if (path.startsWith('/rest/v1/store_admins')) return json(options.notAdmin ? [] : [{ user_id: user }]);
    if (path.includes('reserve_admin_mfa_recovery_attempt')) return json(!options.limited);
    if (path === '/auth/v1/otp') return json({});
    if (path === '/auth/v1/verify') return options.badOtp ? json({}, 403) : json({ user: { id: options.otherUser ? other : user }, access_token: 'otp-session' });
    if (path.endsWith('/factors')) return json([{ id: factor, factor_type: 'totp' }, { id: other, factor_type: 'phone' }]);
    if (path.startsWith('/auth/v1/logout')) return json({}, options.logoutFailed ? 500 : 200);
    if (path.includes('/factors/')) return json({});
    throw new Error(`Unexpected request: ${path}`);
  };
  const handler = createHandler({ url: 'https://example.test', anonKey: 'public-key', serviceKey: 'server-key', fetchImpl });
  const call = input => handler(new Request('https://example.test/function', { method: 'POST', body: JSON.stringify({ email: 'admin@example.test', password: 'password', ...input }) }));
  return { call, calls };
}

test('send requires password and admin membership and never creates an account', async () => {
  for (const options of [{ badPassword: true }, { notAdmin: true }, { limited: true }]) {
    const f = fixture(options);
    const response = await f.call({ action: 'send' });
    assert.notEqual(response.status, 200);
    assert.equal(f.calls.some(c => c.path === '/auth/v1/otp'), false);
  }
  const f = fixture();
  assert.equal((await f.call({ action: 'send' })).status, 200);
  assert.equal(f.calls.find(c => c.path === '/auth/v1/otp').body.create_user, false);
  assert.equal(f.calls.some(c => c.method === 'DELETE'), false);
});

test('invalid OTP, different user and failed logout never remove a factor', async () => {
  for (const options of [{ badOtp: true }, { otherUser: true }, { logoutFailed: true }, { limited: true }]) {
    const f = fixture(options);
    const response = await f.call({ action: 'verify', code: '123456' });
    assert.notEqual(response.status, 200);
    assert.equal(f.calls.some(c => c.method === 'DELETE'), false);
  }
});

test('valid recovery revokes sessions before removing only that admin’s TOTP factors', async () => {
  const f = fixture();
  const response = await f.call({ action: 'verify', code: '123456' });
  assert.equal(response.status, 200);
  const logout = f.calls.findIndex(c => c.path === '/auth/v1/logout?scope=global');
  const deleted = f.calls.filter(c => c.method === 'DELETE');
  assert.equal(deleted.length, 1);
  assert.equal(deleted[0].path, `/auth/v1/admin/users/${user}/factors/${factor}`);
  assert.ok(logout >= 0 && logout < f.calls.indexOf(deleted[0]));
  assert.equal(deleted[0].headers.Authorization, 'Bearer server-key');
  assert.equal(f.calls[logout].headers.Authorization, 'Bearer otp-session');
  assert.equal(JSON.stringify(await response.json()).includes('server-key'), false);
});

test('malformed requests cannot invoke provider APIs', async () => {
  const f = fixture();
  assert.notEqual((await f.call({ action: 'verify', code: 'a<script>' })).status, 200);
  assert.deepEqual(f.calls, []);
});
