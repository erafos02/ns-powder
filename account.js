// Customer authentication uses the public Supabase client and the project's Auth settings.
(() => {
  const status = document.querySelector('.account-status');
  const form = document.querySelector('#account-form');
  const signedIn = document.querySelector('.account-signed-in');
  const email = document.querySelector('#account-email');
  const password = document.querySelector('#account-password');
  const create = document.querySelector('.account-create');
  const submit = form.querySelector('button[type="submit"]');
  const signout = document.querySelector('.account-signout');
  const display = document.querySelector('.account-email-display');
  const config = window.SUPABASE_CONFIG;
  if (!window.supabase?.createClient || !config?.url || !config?.anonKey) {
    status.textContent = 'Account sign-in is unavailable right now.';
    return;
  }

  let client;
  try { client = window.supabase.createClient(config.url, config.anonKey); }
  catch { status.textContent = 'Account sign-in is unavailable right now.'; return; }

  function showSession(session) {
    form.hidden = Boolean(session);
    signedIn.hidden = !session;
    display.textContent = session?.user?.email || '';
    status.textContent = '';
    if (session) password.value = '';
  }
  function busy(value) {
    submit.disabled = create.disabled = signout.disabled = value;
  }
  client.auth.onAuthStateChange((_event, session) => showSession(session));
  form.addEventListener('submit', async event => {
    event.preventDefault();
    busy(true);
    status.textContent = 'Signing in…';
    try {
      const { data, error } = await client.auth.signInWithPassword({ email: email.value.trim(), password: password.value });
      if (error || !data.session) throw new Error('Sign-in failed');
      showSession(data.session);
    } catch { status.textContent = 'Unable to sign in. Check your details and try again.'; }
    finally { busy(false); }
  });
  create.addEventListener('click', async () => {
    if (!form.reportValidity()) return;
    busy(true);
    status.textContent = 'Creating account…';
    try {
      const { data, error } = await client.auth.signUp({
        email: email.value.trim(), password: password.value,
        options: { emailRedirectTo: new URL('account.html', window.location.href).href }
      });
      if (error) throw new Error('Sign-up failed');
      password.value = '';
      if (data.session) showSession(data.session);
      else status.textContent = 'Check your email for a confirmation link, then sign in.';
    } catch { status.textContent = 'Unable to create an account. Please try again later.'; }
    finally { busy(false); }
  });
  signout.addEventListener('click', async () => {
    busy(true);
    status.textContent = 'Signing out…';
    try {
      const { error } = await client.auth.signOut({ scope: 'local' });
      if (error) throw new Error('Sign-out failed');
      showSession(null);
    } catch { status.textContent = 'Unable to sign out. Please try again.'; }
    finally { busy(false); }
  });
})();
