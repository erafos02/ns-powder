const assert = require('node:assert/strict');
const { test } = require('node:test');

const id = '12345678-1234-4123-8123-123456789012';
const valid = { action: 'lookup', reference: '12345678901', phone: '+91 98765-43210', challengeId: id, answer: '7' };
async function setup(rows = [{ status: 'shipped', customer: { phone: '+919876543210', fullName: 'Private' } }]) {
  const { createHandler } = await import('../supabase/functions/track-order/handler.mjs');
  const calls = [], challenges = new Map();
  const handler = createHandler({ url: 'https://store.example', serviceKey: 'server-only', cryptoImpl: { randomUUID: () => id, getRandomValues: values => { values[0] = 2; values[1] = 3; return values; } }, fetchImpl: async (url, options) => {
    calls.push({ url: String(url), options });
    const body = options.body && JSON.parse(options.body);
    if (String(url).endsWith('/create_tracking_challenge')) { challenges.set(body.p_id, body.p_answer); return new Response(null, { status: 204 }); }
    if (String(url).endsWith('/consume_tracking_challenge')) { const correct = challenges.get(body.p_id) === body.p_answer; challenges.delete(body.p_id); return Response.json(correct); }
    return Response.json(rows);
  } });
  const request = input => handler(new Request('https://store.example/functions/v1/track-order', { method: 'POST', body: JSON.stringify(input) }));
  return { calls, request, challenges };
}

test('new challenge and matching order return only the status; replay is rejected', async () => {
  const { request, calls } = await setup();
  const challenge = await request({ action: 'challenge' });
  assert.deepEqual(await challenge.json(), { id, question: '3 + 4 = ?' });
  const response = await request(valid);
  assert.equal(response.status, 200); assert.deepEqual(await response.json(), { status: 'shipped' });
  assert.equal(new URL(calls[2].url).searchParams.get('reference_id'), 'eq.12345678901');
  assert.equal((await request(valid)).status, 403);
});

test('missing order and mismatched phone have the same response', async () => {
  const missing = await setup([]), mismatch = await setup();
  await missing.request({ action: 'challenge' }); await mismatch.request({ action: 'challenge' });
  const one = await missing.request(valid), two = await mismatch.request({ ...valid, phone: '9999999999' });
  assert.equal(one.status, 404); assert.equal(two.status, 404);
  assert.deepEqual(await one.json(), await two.json());
});

test('incorrect answer consumes challenge and invalid input never queries orders', async () => {
  const { request, calls } = await setup();
  await request({ action: 'challenge' });
  assert.equal((await request({ ...valid, answer: '6' })).status, 403);
  assert.equal((await request(valid)).status, 403);
  assert.equal((await request({ ...valid, reference: '123' })).status, 400);
  assert.equal(calls.length, 3);
});

test('configuration and database errors do not reveal details', async () => {
  const { createHandler } = await import('../supabase/functions/track-order/handler.mjs');
  const req = () => new Request('https://store.example', { method: 'POST', body: JSON.stringify(valid) });
  assert.equal((await createHandler({})(req())).status, 503);
  const handler = createHandler({ url: 'https://store.example', serviceKey: 'key', fetchImpl: async () => { throw Error('sensitive'); } });
  const response = await handler(req());
  assert.equal(response.status, 503); assert.deepEqual(await response.json(), { error: 'Tracking unavailable' });
});

test('tracking form displays status and loads a fresh challenge', async () => {
  const fs = require('node:fs'), vm = require('node:vm');
  let submit, requests = 0;
  const button = { disabled: true }, refresh = { addEventListener() {} };
  const form = { querySelector: () => button, addEventListener: (_, fn) => { submit = fn; } };
  const notice = { textContent: '' }, label = { textContent: '' }, result = { hidden: true, querySelector: () => label }, question = {}, answer = {};
  const elements = { '#tracking-form': form, '.tracking-notice': notice, '.tracking-result': result, '#captcha-question': question, '#captcha-answer': answer, '#captcha-refresh': refresh };
  const context = { window: { SUPABASE_CONFIG: { url: 'https://store.example', anonKey: 'public' } }, document: { querySelector: selector => elements[selector] }, FormData: class { get(key) { return key === 'captchaAnswer' ? '7' : valid[key]; } }, fetch: async (_, opts) => { requests++; return Response.json(JSON.parse(opts.body).action === 'challenge' ? { id, question: '3 + 4 = ?' } : { status: 'processing' }); }, console };
  vm.runInNewContext(fs.readFileSync('track-order.js', 'utf8'), context);
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(question.textContent, '3 + 4 = ?'); assert.equal(button.disabled, false);
  await submit({ preventDefault() {} });
  assert.equal(result.hidden, false); assert.equal(label.textContent, 'processing');
  assert.equal(requests, 3); assert.equal(button.disabled, false);
});
