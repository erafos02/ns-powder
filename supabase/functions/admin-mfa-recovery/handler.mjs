const reply = (status, body) => new Response(JSON.stringify(body), {
  status, headers: { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }
});
const invalid = () => reply(403, { message: 'Recovery verification failed. Check your details and try again.' });

// The service key stays on the server. Password, email OTP and the admin allowlist
// are checked independently before an existing TOTP factor can be removed.
export function createHandler({ url, anonKey, serviceKey, fetchImpl = fetch }) {
  const base = url?.replace(/\/$/, '');
  const request = (path, { method = 'GET', body, token = anonKey, key = anonKey } = {}) =>
    fetchImpl(`${base}${path}`, {
      method, headers: { apikey: key, Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      ...(body === undefined ? {} : { body: JSON.stringify(body) }), signal: AbortSignal.timeout(10000)
    });
  const service = (path, options = {}) => request(path, { ...options, key: serviceKey, token: serviceKey });
  return async req => {
    if (req.method !== 'POST') return reply(405, { message: 'Method not allowed.' });
    if (!base || !anonKey || !serviceKey) return reply(503, { message: 'Recovery is unavailable.' });
    let input;
    try {
      if (Number(req.headers.get('content-length')) > 4096) return invalid();
      const text = await req.text();
      if (text.length > 4096) return invalid();
      input = JSON.parse(text);
    } catch { return invalid(); }
    if (!input || !['send', 'verify'].includes(input.action) || typeof input.email !== 'string' ||
        input.email.length > 254 || !input.email.trim() || typeof input.password !== 'string' ||
        !input.password || input.password.length > 1024 ||
        (input.action === 'verify' && (typeof input.code !== 'string' || !/^\d{6,10}$/.test(input.code)))) return invalid();

    try {
      const email = input.email.trim();
      const passwordResponse = await request('/auth/v1/token?grant_type=password', {
        method: 'POST', body: { email, password: input.password }
      });
      if (!passwordResponse.ok) return invalid();
      const passwordSession = await passwordResponse.json();
      const userId = passwordSession?.user?.id;
      if (typeof userId !== 'string' || !/^[0-9a-f-]{36}$/i.test(userId) || !passwordSession.user.email_confirmed_at) return invalid();

      const admins = await service(`/rest/v1/store_admins?select=user_id&user_id=eq.${encodeURIComponent(userId)}&limit=1`);
      if (!admins.ok) return reply(503, { message: 'Recovery is unavailable.' });
      const rows = await admins.json();
      if (!Array.isArray(rows) || rows.length !== 1 || rows[0].user_id !== userId) return invalid();
      const limit = await service('/rest/v1/rpc/reserve_admin_mfa_recovery_attempt', { method: 'POST', body: { p_user_id: userId } });
      if (!limit.ok) return reply(503, { message: 'Recovery is unavailable.' });
      if (await limit.json() !== true) return reply(429, { message: 'Too many recovery attempts. Try again later.' });

      if (input.action === 'send') {
        const sent = await request('/auth/v1/otp', { method: 'POST', body: { email, create_user: false } });
        return sent.ok ? reply(200, { message: 'Recovery code sent.' }) : invalid();
      }
      const otp = await request('/auth/v1/verify', { method: 'POST', body: { email, token: input.code, type: 'email' } });
      if (!otp.ok) return invalid();
      const otpSession = await otp.json();
      if (otpSession?.user?.id !== userId || typeof otpSession.access_token !== 'string') return invalid();
      const factorsResponse = await service(`/auth/v1/admin/users/${userId}/factors`);
      if (!factorsResponse.ok) return reply(503, { message: 'Recovery is unavailable.' });
      const factors = await factorsResponse.json();
      if (!Array.isArray(factors)) return reply(503, { message: 'Recovery is unavailable.' });
      const totp = factors.filter(f => f.factor_type === 'totp');
      if (totp.some(f => typeof f.id !== 'string' || !/^[0-9a-f-]{36}$/i.test(f.id))) return reply(503, { message: 'Recovery is unavailable.' });

      // Invalidate all existing sessions before removing a factor.
      const logout = await request('/auth/v1/logout?scope=global', { method: 'POST', token: otpSession.access_token });
      if (!logout.ok) return reply(503, { message: 'Recovery is unavailable.' });
      for (const factor of totp) {
        const removed = await service(`/auth/v1/admin/users/${userId}/factors/${factor.id}`, { method: 'DELETE' });
        if (!removed.ok) return reply(503, { message: 'Recovery is incomplete. Try again later.' });
      }
      return reply(200, { message: 'Authenticator removed.' });
    } catch { return reply(503, { message: 'Recovery is unavailable.' }); }
  };
}
