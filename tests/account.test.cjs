const assert = require('node:assert/strict');
const { test } = require('node:test');
const fs = require('node:fs');
const vm = require('node:vm');

const source = fs.readFileSync('account.js', 'utf8');
class Element {
  constructor() { this.listeners = {}; this.value = ''; this.hidden = false; this.disabled = false; this.textContent = ''; }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  reportValidity() { return this.valid !== false; }
}
function setup(overrides = {}, configured = true) {
  const status = new Element(), form = new Element(), signedIn = new Element(), email = new Element(), password = new Element(), create = new Element(), submit = new Element(), signout = new Element(), display = new Element();
  const els = { '.account-status': status, '#account-form': form, '.account-signed-in': signedIn, '#account-email': email, '#account-password': password, '.account-create': create, '.account-signout': signout, '.account-email-display': display };
  form.querySelector = () => submit;
  let authCallback;
  const auth = {
    onAuthStateChange(fn) { authCallback = fn; fn('INITIAL_SESSION', null); },
    async signInWithPassword() { return { data: { session: { user: { email: 'user@example.test' } } }, error: null }; },
    async signUp() { return { data: { session: null }, error: null }; },
    async signOut() { return { error: null }; },
    ...overrides
  };
  const window = { location: { href: 'https://store.example/account.html' }, SUPABASE_CONFIG: { url: 'https://project.example', anonKey: 'public' }, supabase: configured ? { createClient: () => ({ auth }) } : null };
  vm.runInNewContext(source, { window, document: { querySelector: selector => els[selector] }, URL });
  return { status, form, signedIn, email, password, create, submit, signout, display, emit: session => authCallback('SIGNED_IN', session) };
}

test('sign in and sign out update the account view without exposing a password', async () => {
  let credentials, signoutOptions;
  const view = setup({
    async signInWithPassword(value) { credentials = value; return { data: { session: { user: { email: 'user@example.test' } } }, error: null }; },
    async signOut(value) { signoutOptions = value; return { error: null }; }
  });
  view.email.value = ' user@example.test '; view.password.value = 'test-password';
  await view.form.listeners.submit({ preventDefault() {} });
  assert.equal(credentials.email, 'user@example.test'); assert.equal(credentials.password, 'test-password');
  assert.equal(view.form.hidden, true); assert.equal(view.signedIn.hidden, false); assert.equal(view.display.textContent, 'user@example.test'); assert.equal(view.password.value, '');
  await view.signout.listeners.click();
  assert.equal(signoutOptions.scope, 'local'); assert.equal(view.form.hidden, false); assert.equal(view.signedIn.hidden, true);
});

test('account creation requests confirmation and errors remain actionable', async () => {
  let registration;
  const view = setup({ async signUp(value) { registration = value; return { data: { session: null }, error: null }; }, async signInWithPassword() { return { data: {}, error: new Error('bad credentials') }; } });
  view.email.value = 'user@example.test'; view.password.value = 'test-password';
  view.form.valid = false; await view.create.listeners.click(); assert.equal(registration, undefined);
  view.form.valid = true; await view.create.listeners.click();
  assert.equal(registration.options.emailRedirectTo, 'https://store.example/account.html');
  assert.match(view.status.textContent, /confirmation link/); assert.equal(view.password.value, '');
  await view.form.listeners.submit({ preventDefault() {} });
  assert.match(view.status.textContent, /Unable to sign in/); assert.equal(view.form.hidden, false);
});

test('account page reports unavailable configuration and handles restored sessions', () => {
  assert.match(setup({}, false).status.textContent, /unavailable/);
  const view = setup();
  view.emit({ user: { email: '<example>' } });
  assert.equal(view.display.textContent, '<example>'); assert.equal(view.signedIn.hidden, false);
});

test('Supabase client accepts the account flow against a synthetic Auth API', async () => {
  const { createClient } = require('@supabase/supabase-js');
  const requests = [];
  const client = createClient('https://project.example', 'public-key', {
    auth: { persistSession: false, autoRefreshToken: false, detectSessionInUrl: false },
    global: { fetch: async (url, options) => {
      requests.push({ url: String(url), method: options.method });
      if (String(url).includes('/token?grant_type=password')) return Response.json({ access_token: 'test-token', refresh_token: 'test-refresh', token_type: 'bearer', expires_in: 3600, user: { id: 'test-user', email: 'user@example.test' } });
      if (String(url).includes('/logout')) return new Response(null, { status: 204 });
      return Response.json({ msg: 'unexpected request' }, { status: 404 });
    } }
  });
  const { data, error } = await client.auth.signInWithPassword({ email: 'user@example.test', password: 'test-password' });
  assert.equal(error, null); assert.equal(data.user.email, 'user@example.test');
  const result = await client.auth.signOut({ scope: 'local' });
  assert.equal(result.error, null);
  assert.ok(requests.some(request => request.url.includes('/auth/v1/token?grant_type=password')));
  assert.ok(requests.some(request => request.url.includes('/auth/v1/logout')));
});
