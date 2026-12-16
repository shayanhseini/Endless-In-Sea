(function () {
  'use strict';
  const SESSION_KEY = 'endless-flying-license-session';
  const DEVICE_KEY = 'topvision-browser-device-id';
  function elements() { return { gate: document.getElementById('license-gate'), form: document.getElementById('license-card'), customerId: document.getElementById('license-username'), licenseKey: document.getElementById('license-password'), submit: document.getElementById('license-submit'), error: document.getElementById('license-error'), session: document.getElementById('license-session'), user: document.getElementById('license-user'), logout: document.getElementById('license-logout') }; }
  function deviceId() {
    let value = localStorage.getItem(DEVICE_KEY);
    if (!value) { value = (self.crypto && crypto.randomUUID) ? crypto.randomUUID() : 'web-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2); localStorage.setItem(DEVICE_KEY, value); }
    return value;
  }
  function endpoint(config) { return (config.apiBase || '').replace(/\/$/, '') + '/?rest_route=/topvision-license/v1/validate'; }
  async function validate(config, customerId, licenseKey) {
    let response;
    try { response = await fetch(endpoint(config), { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ customerId: customerId, licenseKey: licenseKey, productSlug: config.productSlug, deviceId: deviceId() }) }); }
    catch (error) { error.networkFailure = true; throw error; }
    let data = {}; try { data = await response.json(); } catch (_) {}
    if (!response.ok || !data.authorized) { const error = new Error(data.message || 'اطلاعات مجوز معتبر نیست.'); error.status = response.status; error.code = data.code; throw error; }
    return data;
  }
  function save(result) { sessionStorage.setItem(SESSION_KEY, JSON.stringify({ customerId: result.customerId, sessionToken: result.sessionToken, expiresAt: Date.now() + ((result.expiresIn || 300) * 1000) })); }
  function clear() { sessionStorage.removeItem(SESSION_KEY); }
  function reveal(ui, result) { ui.gate.style.display = 'none'; ui.session.style.display = 'flex'; ui.user.textContent = result.customerId || 'مجوز فعال'; }
  function friendlyMessage(error) {
    if (error && error.networkFailure) return 'ارتباط با سرور برقرار نشد. اینترنت را بررسی کنید.';
    if (error && error.status === 429) return 'تعداد تلاش‌ها زیاد است؛ چند دقیقه بعد دوباره امتحان کنید.';
    if (error && error.code === 'device_limit') return 'این مجوز روی حداکثر تعداد دستگاه مجاز فعال شده است.';
    if (error && error.code === 'expired') return 'اعتبار این مجوز به پایان رسیده است.';
    if (error && error.code === 'inactive') return 'این مجوز غیرفعال شده است.';
    return (error && error.message) || 'ورود انجام نشد. دوباره تلاش کنید.';
  }
  function authorize(config) {
    const ui = elements(); ui.logout.addEventListener('click', function () { clear(); location.reload(); });
    return new Promise(function (resolve) { ui.form.addEventListener('submit', async function (event) {
      event.preventDefault(); ui.submit.disabled = true; ui.submit.textContent = 'در حال بررسی…'; ui.error.textContent = '';
      try { const result = await validate(config, ui.customerId.value.trim(), ui.licenseKey.value.trim()); save(result); ui.licenseKey.value = ''; reveal(ui, result); resolve(result); }
      catch (error) { clear(); ui.error.textContent = friendlyMessage(error); }
      finally { ui.submit.disabled = false; ui.submit.textContent = 'تأیید مجوز و اجرای بازی'; }
    }); });
  }
  window.LicenseGate = { authorize: authorize, clear: clear };
})();
