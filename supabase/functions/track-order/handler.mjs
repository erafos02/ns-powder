const cors = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Headers': 'authorization, apikey, content-type, x-client-info',
  'Access-Control-Allow-Methods': 'POST, OPTIONS',
  'Cache-Control': 'no-store'
};
const reply = (status, body) => new Response(JSON.stringify(body), {
  status, headers: { ...cors, 'Content-Type': 'application/json' }
});
const normalizePhone = phone => phone.replace(/[ -]/g, '');

// The service role is used only on the server; challenge RPCs are not public.
export function createHandler({ url, serviceKey, fetchImpl = fetch, cryptoImpl = crypto }) {
  async function rpc(name, body) {
    return fetchImpl(`${url.replace(/\/$/, '')}/rest/v1/rpc/${name}`, {
      method: 'POST',
      headers: { apikey: serviceKey, Authorization: `Bearer ${serviceKey}`, 'Content-Type': 'application/json' },
      body: JSON.stringify(body), signal: AbortSignal.timeout(10000)
    });
  }
  return async request => {
    if (request.method === 'OPTIONS') return new Response(null, { status: 204, headers: cors });
    if (request.method !== 'POST') return reply(405, { error: 'Method not allowed' });
    if (!url || !serviceKey) return reply(503, { error: 'Tracking unavailable' });
    let input;
    try {
      if (Number(request.headers.get('content-length')) > 4096) return reply(400, { error: 'Invalid request' });
      const text = await request.text();
      if (text.length > 4096) return reply(400, { error: 'Invalid request' });
      input = JSON.parse(text);
    } catch { return reply(400, { error: 'Invalid request' }); }
    if (!input || typeof input !== 'object') return reply(400, { error: 'Invalid request' });
    try {
      if (input.action === 'challenge') {
        const numbers = cryptoImpl.getRandomValues(new Uint8Array(2));
        const first = numbers[0] % 9 + 1, second = numbers[1] % 9 + 1;
        const id = cryptoImpl.randomUUID();
        const created = await rpc('create_tracking_challenge', { p_id: id, p_answer: String(first + second) });
        if (!created.ok) return reply(503, { error: 'Tracking unavailable' });
        return reply(200, { id, question: `${first} + ${second} = ?` });
      }
      if (input.action !== 'lookup' || typeof input.reference !== 'string' || !/^[0-9]{11}$/.test(input.reference) ||
          typeof input.phone !== 'string' || !/^\+?[0-9][0-9 -]{8,18}[0-9]$/.test(input.phone) ||
          typeof input.challengeId !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(input.challengeId) ||
          typeof input.answer !== 'string' || !/^[0-9]{1,2}$/.test(input.answer)) {
        return reply(400, { error: 'Invalid request' });
      }
      const verification = await rpc('consume_tracking_challenge', { p_id: input.challengeId, p_answer: input.answer });
      if (!verification.ok) return reply(503, { error: 'Tracking unavailable' });
      if (await verification.json() !== true) return reply(403, { error: 'Verification failed' });
      const query = new URLSearchParams({ select: 'status,customer', reference_id: `eq.${input.reference}`, limit: '1' });
      const lookup = await fetchImpl(`${url.replace(/\/$/, '')}/rest/v1/orders?${query}`, {
        headers: { apikey: serviceKey, Authorization: `Bearer ${serviceKey}` }, signal: AbortSignal.timeout(10000)
      });
      if (!lookup.ok) return reply(503, { error: 'Tracking unavailable' });
      const rows = await lookup.json();
      const order = Array.isArray(rows) ? rows[0] : null;
      if (!order || typeof order.customer?.phone !== 'string' || normalizePhone(order.customer.phone) !== normalizePhone(input.phone)) {
        return reply(404, { error: 'Order not found' });
      }
      if (typeof order.status !== 'string' || !order.status) return reply(503, { error: 'Tracking unavailable' });
      return reply(200, { status: order.status });
    } catch { return reply(503, { error: 'Tracking unavailable' }); }
  };
}
