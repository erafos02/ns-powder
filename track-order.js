const trackingForm = document.querySelector('#tracking-form');
const trackingNotice = document.querySelector('.tracking-notice');
const trackingButton = trackingForm.querySelector('button[type="submit"]');
const trackingResult = document.querySelector('.tracking-result');
const captchaQuestion = document.querySelector('#captcha-question');
const captchaAnswer = document.querySelector('#captcha-answer');
const captchaRefresh = document.querySelector('#captcha-refresh');
const trackingConfig = window.SUPABASE_CONFIG;
let challengeId = '';
let trackingBusy = false;

async function trackingRequest(body) {
  if (!trackingConfig?.url || !trackingConfig?.anonKey) throw new Error('Tracking unavailable');
  return fetch(`${trackingConfig.url.replace(/\/$/, '')}/functions/v1/track-order`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', apikey: trackingConfig.anonKey, Authorization: `Bearer ${trackingConfig.anonKey}` },
    body: JSON.stringify(body)
  });
}

async function loadChallenge(preserveNotice = false) {
  challengeId = '';
  trackingButton.disabled = true;
  captchaRefresh.disabled = true;
  captchaAnswer.value = '';
  captchaQuestion.textContent = 'Loading…';
  try {
    const response = await trackingRequest({ action: 'challenge' });
    if (!response.ok) throw new Error('Challenge unavailable');
    const challenge = await response.json();
    if (typeof challenge.id !== 'string' || typeof challenge.question !== 'string') throw new Error('Invalid challenge');
    challengeId = challenge.id;
    captchaQuestion.textContent = challenge.question;
    trackingButton.disabled = false;
    if (!preserveNotice) trackingNotice.textContent = '';
  } catch {
    captchaQuestion.textContent = 'Unavailable';
    trackingNotice.textContent = 'Verification is unavailable. Please try a new question.';
  } finally {
    captchaRefresh.disabled = false;
  }
}

captchaRefresh.addEventListener('click', () => { if (!trackingBusy) loadChallenge(); });
trackingForm.addEventListener('submit', async event => {
  event.preventDefault();
  if (!challengeId || trackingBusy) return;
  trackingBusy = true;
  trackingButton.disabled = true;
  captchaRefresh.disabled = true;
  trackingResult.hidden = true;
  trackingNotice.textContent = 'Checking your order…';
  try {
    const fields = new FormData(trackingForm);
    const response = await trackingRequest({ action: 'lookup', reference: fields.get('reference'), phone: fields.get('phone'), challengeId, answer: fields.get('captchaAnswer') });
    if (response.status === 404) {
      trackingNotice.textContent = 'No order matched those details. Please check your reference and phone number.';
    } else if (response.status === 403) {
      trackingNotice.textContent = 'Incorrect or expired answer. Please try the new question.';
    } else {
      if (!response.ok) throw new Error('Tracking unavailable');
      const result = await response.json();
      if (typeof result.status !== 'string' || !result.status) throw new Error('Invalid response');
      trackingResult.querySelector('strong').textContent = result.status;
      trackingResult.hidden = false;
      trackingNotice.textContent = '';
    }
  } catch {
    trackingNotice.textContent = 'Order tracking is temporarily unavailable. Please try again later.';
  } finally {
    trackingBusy = false;
    await loadChallenge(true);
  }
});
loadChallenge();
