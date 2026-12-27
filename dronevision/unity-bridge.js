// Bridge between the camera/model (VisionFeed) and a Unity WebGL build — drone version.
//
// This page-side code contains NO game logic. It only:
//   1. runs the camera + MediaPipe model and writes the raw landmarks of up to
//      3 people into one float buffer that C# polls every frame
//      (DroneVisionInput.cs → Plugins/WebGL/DroneVision.jslib);
//   2. draws what C# tells it to: the player frame (white → gold → green on
//      lock), the wings, the camera preview, short Persian hints, and the
//      connection box (status + the four keys lit while pressed).
// The wings gesture, the lock, the keys and crowd handling all run in the C# core
// inside Unity (compiled to WebAssembly) — the same logic as the PC app.
//
// Camera choice: the browser remembers the last camera. Ctrl+Shift+C switches to
// the next camera (shown for 3 s); ?camera=2 in the URL picks camera #2 at start.
// All overlay elements use pointer-events:none: they never block Unity's UI.

import { VisionFeed } from './vision-feed.js';
import { drawOverlay, bodyBox, drawBodyFrame, drawStageZone } from './overlay.js';
import { BUFFER_LENGTH, packFeed } from './feed-buffer.js';

const PHASE = ['searching', 'detected', 'locked'];
// codes = DroneVision.Core.DroneHint (Dual mode: Sea Steering Wheel & Shahed-136 Drone Wings)
const HINT_TEXT_WHEEL = {
  1: 'کمی عقب‌تر بایستید تا هر دو دست در تصویر بماند',
  2: 'روبه‌روی دوربین بایستید',
  3: 'کمی نزدیک‌تر بیایید',
  4: 'به وسط تصویر بیایید',
  5: 'دست‌ها را مثل گرفتن فرمون جلوی سینه بالا بیاورید',
  6: 'هر دو دست را روی فرمون بالا بیاورید',
};
const HINT_TEXT_WINGS = {
  1: 'کمی عقب‌تر بایستید تا هر دو دست در تصویر بماند',
  2: 'روبه‌روی دوربین بایستید',
  3: 'کمی نزدیک‌تر بیایید',
  4: 'به وسط تصویر بیایید',
  5: 'دست‌ها را مثل بال پهپاد باز کرده و بالا بیاورید',
  6: 'هر دو دست را مثل بال پهپاد بالا نگه دارید',
};
const DARK_TEXT = 'نور محیط کم است؛ جای روشن‌تری بایستید یا چراغ را روشن کنید';
const PHASE_TEXT_WHEEL = {
  searching: 'روبه‌روی دوربین بایستید',
  detected: 'دست‌ها را مثل گرفتن فرمون نگه دارید…',
  locked: 'آماده! فرمون را به چپ یا راست بچرخانید',
};
const PHASE_TEXT_WINGS = {
  searching: 'روبه‌روی دوربین بایستید',
  detected: 'دست‌ها را مثل بال پهپاد نگه دارید…',
  locked: 'پرواز شاهد ۱۳۶! با بال‌ها بالا، پایین، چپ و راست بروید',
};
const ERROR_TEXT = {
  loading: 'در حال آماده‌سازی دوربین…',
  'permission-denied': 'برای بازی، اجازه‌ی دوربین را بدهید',
  'no-camera': 'دوربینی پیدا نشد',
  'camera-busy': 'دوربین در اختیار برنامه‌ی دیگری است',
  insecure: 'دوربین فقط روی HTTPS کار می‌کند',
  unsupported: 'این مرورگر از دوربین پشتیبانی نمی‌کند',
  error: 'خطا در راه‌اندازی دوربین',
  'model-failed': 'مدل تشخیص بارگذاری نشد؛ اینترنت یا سرور را بررسی کنید و صفحه را دوباره باز کنید',
};

const buf = new Float32Array(BUFFER_LENGTH);
let feed = null;
let view = null;
let pendingCmd = 0; // bit 1 = Recalibrate / reset player lock from browser hotkey
// Live exhibition booth calibration overrides (persisted in localStorage, editable via Alt+[ ] / Alt+- = / URL params)
// Versioned (.v3) so exhibition single-player foreground lock defaults (zone=0.50, minSize=0.135) apply cleanly immediately.
const BOOTH_ZONE_KEY = 'dronevision.boothZone.v3';
const BOOTH_MINSIZE_KEY = 'dronevision.boothMinSize.v3';
const booth = { zone: 0.50, minSize: 0.135, defaultZone: 0.50, defaultMinSize: 0.135 };
// what C# decided on the last frame (drives the drawing only)
const ui = { op: -1, phase: 'searching', progress: 0, hint: 0, side: 0, vert: 0, held: false, keys: 0, lockedAt: 0, rev: 0 };

function loadBoothConfig(cfg) {
  const defZone = typeof cfg.stageZone === 'number' && cfg.stageZone >= 0.25 ? cfg.stageZone : 0.50;
  const defMin = typeof cfg.minPlayerSize === 'number' && cfg.minPlayerSize >= 0.02 ? cfg.minPlayerSize : 0.135;
  booth.defaultZone = defZone;
  booth.defaultMinSize = defMin;

  let z = defZone;
  let ms = defMin;
  try {
    const sz = parseFloat(localStorage.getItem(BOOTH_ZONE_KEY));
    if (Number.isFinite(sz) && sz >= 0.28 && sz <= 0.95) z = sz;
    const sm = parseFloat(localStorage.getItem(BOOTH_MINSIZE_KEY));
    if (Number.isFinite(sm) && sm >= 0.02 && sm <= 0.30) ms = sm;
  } catch { /* private mode */ }

  const params = new URLSearchParams(location.search);
  const uz = parseFloat(params.get('zone'));
  if (Number.isFinite(uz) && uz >= 0.28 && uz <= 0.95) z = uz;
  const um = parseFloat(params.get('minsize'));
  if (Number.isFinite(um) && um >= 0.02 && um <= 0.30) ms = um;

  booth.zone = z;
  booth.minSize = ms;
}

function saveBoothConfig() {
  try {
    localStorage.setItem(BOOTH_ZONE_KEY, booth.zone.toFixed(3));
    localStorage.setItem(BOOTH_MINSIZE_KEY, booth.minSize.toFixed(3));
  } catch { /* private mode */ }
}

function createView(cfg) {
  const style = document.createElement('style');
  style.textContent = `
  #dv-root{position:fixed;inset:0;z-index:10;pointer-events:none;font-family:ISans,Vazirmatn,Tahoma,sans-serif;direction:rtl}
  #dv-root *{pointer-events:none;box-sizing:border-box}
  #dv-cam{position:absolute;overflow:hidden;background:#000;transition:all .35s ease}
  #dv-cam video,#dv-cam canvas{position:absolute;inset:0;width:100%;height:100%;object-fit:cover;transform:scaleX(-1)}
  #dv-root.lobby{background:rgba(4,12,22,.62);backdrop-filter:blur(4px)}
  #dv-root.lobby #dv-cam{left:50%;top:46%;transform:translate(-50%,-50%);
    width:min(90vw,calc(70vh*var(--dv-ar,1.778)));aspect-ratio:var(--dv-ar,1.778);max-height:70vh;
    border-radius:16px;box-shadow:0 16px 48px rgba(0,0,0,.62),inset 0 0 0 1px rgba(186,232,255,.18);border:2px solid rgba(125,211,252,.36)}
  #dv-root.corner #dv-cam{width:min(20vw,196px);aspect-ratio:var(--dv-ar,1.778);border-radius:10px;
    border:1.5px solid rgba(125,211,252,.34);box-shadow:0 8px 24px rgba(3,10,18,.52)}
  #dv-root.corner.dv-bottom-left #dv-cam{left:24px;bottom:58px}
  #dv-root.corner.dv-bottom-right #dv-cam{right:24px;bottom:58px}
  #dv-root.corner.dv-top-left #dv-cam{left:24px;top:106px}
  #dv-root.corner.dv-top-right #dv-cam{right:24px;top:106px}
  #dv-root.locked #dv-cam{border-color:rgba(52,211,153,.88);box-shadow:0 8px 24px rgba(3,10,18,.55),0 0 18px rgba(52,211,153,.32)}
  #dv-root.hidden{display:none}
  #dv-msg{position:absolute;left:50%;bottom:max(4vh,18px);transform:translateX(-50%);max-width:92vw;
    padding:10px 24px;border-radius:10px;background:rgba(8,21,34,.88);backdrop-filter:blur(8px);
    border:1px solid rgba(125,211,252,.28);color:#f0f9ff;font-size:clamp(14px,2.2vw,20px);
    font-weight:700;text-align:center;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;transition:all .25s}
  #dv-root.locked #dv-msg{background:rgba(6,58,44,.90);border-color:rgba(52,211,153,.72)}
  #dv-root.corner #dv-msg,#dv-root.nolabels #dv-msg{display:none}
  #dv-box{position:absolute;display:none;align-items:center;gap:8px;padding:5px 11px;border-radius:8px;
    background:rgba(8,21,34,.86);backdrop-filter:blur(8px);border:1px solid rgba(125,211,252,.24);
    box-shadow:0 6px 18px rgba(3,10,18,.42);color:#e6f4fb;font-size:12.5px;font-weight:700;white-space:nowrap;direction:rtl}
  #dv-root.corner.box #dv-box{display:flex}
  #dv-root.dv-bottom-left #dv-box{left:24px;bottom:14px}
  #dv-root.dv-bottom-right #dv-box{right:24px;bottom:14px}
  #dv-root.dv-top-left #dv-box{left:24px;top:calc(106px + min(20vw,196px) / var(--dv-ar,1.778) + 6px)}
  #dv-root.dv-top-right #dv-box{right:24px;top:calc(106px + min(20vw,196px) / var(--dv-ar,1.778) + 6px)}
  #dv-dot{width:9px;height:9px;border-radius:50%;background:#7c90a6;flex:none}
  #dv-box.on #dv-dot{background:#34d399;box-shadow:0 0 8px rgba(52,211,153,.8)}
  #dv-box.wait #dv-dot{background:#f5b82e;box-shadow:0 0 8px rgba(245,184,46,.65)}
  #dv-keys{display:flex;gap:4px;direction:ltr}
  #dv-keys span{min-width:20px;height:20px;padding:0 4px;border-radius:5px;background:rgba(125,211,252,.10);
    border:1px solid rgba(125,211,252,.16);color:rgba(224,242,254,.60);font:700 11px/18px Tahoma,sans-serif;text-align:center}
  #dv-keys span.on{background:#38bdf8;border-color:#7dd3fc;color:#051420}
  #dv-toast{position:absolute;left:50%;top:18px;transform:translateX(-50%);padding:7px 18px;border-radius:8px;
    background:rgba(8,21,34,.92);border:1px solid rgba(125,211,252,.32);color:#f0f9ff;font-size:15px;font-weight:700;display:none}`;
  document.head.appendChild(style);
  const root = document.createElement('div');
  root.id = 'dv-root';
  root.innerHTML = '<div id="dv-cam"><video muted playsinline></video><canvas></canvas></div><div id="dv-msg"></div>'
    + '<div id="dv-box"><span id="dv-dot"></span><span id="dv-state"></span><span id="dv-keys"></span></div><div id="dv-toast"></div>';
  document.body.appendChild(root);
  const labels = String(cfg.keyLabels || 'D,A,W,S').split(',');
  const wheelMode = cfg.steeringWheelMode !== false;
  const v = { root, cam: root.querySelector('#dv-cam'), video: root.querySelector('video'),
    canvas: root.querySelector('canvas'), msg: root.querySelector('#dv-msg'), box: null,
    statusBox: root.querySelector('#dv-box'), state: root.querySelector('#dv-state'), keysEl: root.querySelector('#dv-keys'),
    toast: root.querySelector('#dv-toast'), toastTimer: 0, wheelMode, labels,
    stageZone: booth.zone,
    mode: 'lobby', corner: cfg.previewCorner || 'top-left', labelsOn: cfg.previewLabels !== false,
    showBox: cfg.statusBox !== false, lastText: '', lastBox: '' };
  rebuildKeySpans(v);
  v.ctx = v.canvas.getContext('2d');
  setMode(v, cfg.previewMode || 'lobby');
  requestAnimationFrame(t => draw(v, t));
  return v;
}

function rebuildKeySpans(v) {
  if (!v || !v.keysEl) return;
  v.keysEl.innerHTML = '';
  // Steering wheel mode shows Left/Right (bits 2, 1); Shahed Wings mode shows all 4 directions (bits 2, 8, 4, 1)
  const keyDefs = v.wheelMode
    ? [[2, '←'], [1, '→']]
    : [[2, '←'], [8, '↓'], [4, '↑'], [1, '→']];
  v.keySpans = keyDefs.map(([bit, text]) => {
    const s = document.createElement('span');
    s.textContent = text || '?';
    s.dataset.bit = bit;
    v.keysEl.appendChild(s);
    return s;
  });
}

function setMode(v, mode) {
  v.mode = mode === 'corner' || mode === 'hidden' ? mode : 'lobby';
  paintClasses(v);
}

function paintClasses(v) {
  const c = ['dv-' + v.corner, v.mode];
  if (ui.phase === 'locked') c.push('locked');
  if (!v.labelsOn) c.push('nolabels');
  if (v.showBox) c.push('box');
  v.root.className = c.join(' ');
}

function paintBox(v) {
  const state = ui.phase === 'locked' ? 'on' : ui.phase === 'detected' ? 'wait' : 'off';
  const crowd = feed && feed.poses && feed.poses.length > 1;
  const connectedLabel = v.wheelMode
    ? (crowd ? 'قفل روی بازیکن اصلی ✓' : 'فرمون متصل ✓')
    : (crowd ? 'قفل روی خلبان شاهد ✓' : 'بال‌های شاهد متصل ✓');
  const raiseLabel = v.wheelMode
    ? 'دست‌ها را مثل فرمون بالا بیاورید'
    : 'دست‌ها را مثل بال پهپاد باز کنید';
  const text = ui.phase === 'locked'
    ? (ui.held ? connectedLabel : raiseLabel)
    : ui.phase === 'detected' ? (ui.held ? 'در حال قفل روی بازیکن اصلی…' : raiseLabel)
    : (ERROR_TEXT[feed && feed.status] ? 'دوربین قطع'
      : ui.hint === 3 ? 'کمی نزدیک‌تر بیایید'
      : ui.hint === 4 ? 'در کادر وسط بایستید'
      : 'روبه‌روی دوربین بایستید');
  const key = state + text + ui.keys + (crowd ? 'c' : '') + (v.wheelMode ? 'w' : 'd');
  if (key === v.lastBox) return;
  v.lastBox = key;
  v.statusBox.className = state;
  v.state.textContent = text;
  for (const s of v.keySpans) s.className = ui.keys & Number(s.dataset.bit) ? 'on' : '';
}

function toast(text) {
  if (!view) return;
  view.toast.textContent = text;
  view.toast.style.display = 'block';
  clearTimeout(view.toastTimer);
  view.toastTimer = setTimeout(() => { view.toast.style.display = 'none'; }, 3000);
}

function draw(v, now) {
  requestAnimationFrame(t => draw(v, t));
  if (v.mode === 'hidden' || !feed) return;
  // redraw only when something changed: a new camera result, a new C# state, or the
  // short glow right after the lock (it used to redraw on every screen refresh)
  const pulsing = ui.lockedAt && now - ui.lockedAt < 950;
  const key = feed.frameSeq + ':' + ui.rev + ':' + v.mode + ':' + feed.status;
  if (key === v.lastKey && !pulsing) return;
  v.lastKey = key;
  const vid = feed.video;
  if (vid.videoWidth && (v.canvas.width !== vid.videoWidth || v.canvas.height !== vid.videoHeight)) {
    v.canvas.width = vid.videoWidth;
    v.canvas.height = vid.videoHeight;
    v.root.style.setProperty('--dv-ar', String(vid.videoWidth / vid.videoHeight));
  }
  const ctx = v.ctx;
  ctx.clearRect(0, 0, v.canvas.width, v.canvas.height);
  const hasBystanders = feed.poses && feed.poses.length > 1;
  if (booth.zone < 0.78) {
    if (ui.phase === 'searching') {
      drawStageZone(ctx, booth.zone, false);
    } else if (hasBystanders) {
      drawStageZone(ctx, booth.zone, true);
    }
  }
  // Draw ONLY the single locked foreground player (never draw ghost skeletons on bystanders!)
  const player = ui.op >= 0 ? feed.poses[ui.op] : null;
  v.box = bodyBox(player, v.box);
  if (!player) v.box = null;
  if (v.mode === 'lobby') {
    drawOverlay(ctx, player, { side: ui.side, vert: ui.vert, held: ui.held }, { clear: false, wheelMode: v.wheelMode });
    const pulse = ui.lockedAt ? Math.max(0, 1 - (now - ui.lockedAt) / 900) : 0;
    drawBodyFrame(ctx, v.box, ui.phase, ui.progress, pulse);
  } else {
    drawOverlay(ctx, player, { side: ui.side, vert: ui.vert, held: ui.held }, { clear: false, light: true, wheelMode: v.wheelMode });
    if (v.box) drawBodyFrame(ctx, v.box, ui.phase, ui.progress, 0);
  }
  if (v.showBox) paintBox(v);
  // message line (lobby only)
  const hintMap = v.wheelMode ? HINT_TEXT_WHEEL : HINT_TEXT_WINGS;
  const phaseMap = v.wheelMode ? PHASE_TEXT_WHEEL : PHASE_TEXT_WINGS;
  let text = ERROR_TEXT[feed.status] || '';
  if (!text && ui.phase === 'searching' && feed.stats.lum > 0 && feed.stats.lum < 0.12) text = DARK_TEXT;
  if (!text) text = (ui.phase !== 'locked' && hintMap[ui.hint]) || phaseMap[ui.phase];
  if (text !== v.lastText) { v.msg.textContent = text; v.lastText = text; }
}

// Ctrl+Shift+C: next camera (the browser remembers it for the next visit)
async function nextCamera() {
  if (!feed) return;
  const cams = await feed.refreshCameras();
  if (!cams.length) { toast('دوربینی پیدا نشد'); return; }
  const i = cams.findIndex(c => c.id === feed.cameraId);
  const next = cams[(i + 1) % cams.length];
  toast('دوربین ' + ((i + 1) % cams.length + 1) + ' از ' + cams.length + ': ' + next.label);
  await feed.useCamera(next.id);
}

window.addEventListener('keydown', e => {
  const tag = (document.activeElement && document.activeElement.tagName || '').toLowerCase();
  if (tag === 'input' || tag === 'textarea') return;

  if (e.ctrlKey && e.shiftKey && e.code === 'KeyC') {
    e.preventDefault();
    nextCamera();
  } else if (!e.ctrlKey && !e.altKey && !e.metaKey && e.code === 'KeyR') {
    pendingCmd |= 1;
    toast('قفل بازیکن ریست شد · آماده نفر بعدی');
  } else if (e.altKey && !e.ctrlKey && !e.metaKey && (e.code === 'BracketLeft' || e.code === 'BracketRight')) {
    e.preventDefault();
    const step = e.code === 'BracketRight' ? 0.04 : -0.04;
    booth.zone = Math.max(0.28, Math.min(0.78, Math.round((booth.zone + step) * 100) / 100));
    if (view) { view.stageZone = booth.zone; view.lastKey = ''; }
    saveBoothConfig();
    toast('پهنای کادر بازیکن: ' + Math.round(booth.zone * 100) + '٪');
  } else if (e.altKey && !e.ctrlKey && !e.metaKey && (e.code === 'Minus' || e.code === 'Equal')) {
    e.preventDefault();
    const step = e.code === 'Equal' ? 0.015 : -0.015;
    booth.minSize = Math.max(0.07, Math.min(0.28, Math.round((booth.minSize + step) * 1000) / 1000));
    saveBoothConfig();
    toast('حداقل اندازه بازیکن جلو: ' + Math.round(booth.minSize * 100) + '٪');
  } else if (e.altKey && !e.ctrlKey && !e.metaKey && e.code === 'Digit0') {
    e.preventDefault();
    booth.zone = booth.defaultZone;
    booth.minSize = booth.defaultMinSize;
    if (view) { view.stageZone = booth.zone; view.lastKey = ''; }
    try { localStorage.removeItem(BOOTH_ZONE_KEY); localStorage.removeItem(BOOTH_MINSIZE_KEY); } catch {}
    pendingCmd |= 1;
    toast('تنظیمات غرفه به حالت استاندارد برگشت');
  }
}, true);

async function cameraFromUrl() {
  const n = parseInt(new URLSearchParams(location.search).get('camera') || '', 10);
  if (!(n >= 1)) return null;
  // labels and ids need the permission first: open any camera, then pick #n
  return n;
}

const api = {
  /** config JSON: { model, delegate, numPoses, maxFps, width, height, previewMode, previewCorner, previewLabels, statusBox, keyLabels } */
  async start(json) {
    let cfg = {};
    try { cfg = json ? JSON.parse(json) : {}; } catch (e) { console.warn('[dronevision] bad config json', e); }
    if (feed) { feed.start(); return; }
    loadBoothConfig(cfg);
    view = createView(cfg);
    const urlModel = new URLSearchParams(location.search).get('model');
    const chosenModel = (urlModel === 'full' || urlModel === 'lite') ? urlModel : (cfg.model === 'full' ? 'full' : 'lite');
    feed = new VisionFeed({
      model: chosenModel,                              // lite: fast CPU worker, 256px direct input
      delegate: cfg.delegate || 'CPU',                 // CPU on desktops (never fights Unity WebGL GPU)
      numPoses: cfg.numPoses || 3, maxFps: cfg.maxFps || 18, adaptive: true, video: view.video,
      width: cfg.width || 320, height: cfg.height || 240, fps: 20,
    });
    window.DroneVisionFeed = feed; // for debugging from the console
    const ok = await feed.start();
    const n = await cameraFromUrl();
    if (ok && n) {
      const cams = await feed.refreshCameras();
      const cam = cams[n - 1];
      if (cam && cam.id !== feed.cameraId) await feed.useCamera(cam.id);
    }
  },

  /** Fills and returns the shared buffer (raw landmarks of up to 3 people). */
  read() {
    if (!feed) return packFeed(buf, { status: 'idle', seq: 0, t: 0, aspect: 16 / 9, poses: [], boothZone: booth.zone, boothMinSize: booth.minSize });
    const st = feed.stats;
    return packFeed(buf, {
      status: feed.status, seq: feed.frameSeq, t: feed.frameT, aspect: feed.aspect, poses: feed.poses, sigs: feed.sigs,
      fps: st.fps, inferMs: st.inferMs, latencyMs: st.latencyMs, paused: feed.paused,
      gain: st.gain, lum: st.lum, focus: st.focus,
      boothZone: booth.zone, boothMinSize: booth.minSize,
    });
  },

  pollCommand() {
    const c = pendingCmd;
    pendingCmd = 0;
    return c;
  },

  /** From C#, once per processed frame: who the player is and what the core decided. */
  setUi(op, phase, progress, hint, side, vert, held, keys) {
    const ph = PHASE[phase] || 'searching';
    if (ph === 'locked' && ui.phase !== 'locked') ui.lockedAt = performance.now();
    const changed = ph !== ui.phase;
    ui.op = op; ui.phase = ph; ui.progress = progress; ui.hint = hint;
    ui.side = side; ui.vert = vert; ui.held = !!held; ui.keys = keys | 0;
    ui.rev++;
    if (changed && view) paintClasses(view);
  },

  setPreviewMode(mode) { if (view) { setMode(view, mode); view.lastKey = ''; } },
  setControlMode(isWheel) {
    const want = !!isWheel;
    if (!view || view.wheelMode === want) return;
    view.wheelMode = want;
    rebuildKeySpans(view);
    view.lastKey = '';
    view.lastBox = '';
    view.lastText = '';
    paintBox(view);
    toast(want
      ? 'کنترل بینایی ماشین: فرمون شناور (چپ / راست)'
      : 'کنترل بینایی ماشین: بال‌های پهپاد شاهد ۱۳۶ (بالا / پایین / چپ / راست)');
  },
  setPaused(p) { if (feed) feed.setPaused(p); },
  camerasJson() {
    return JSON.stringify({ current: feed ? feed.cameraId : null, cameras: feed ? feed.cameras : [] });
  },
  useCamera(id) { if (feed) feed.useCamera(id || null); },
  nextCamera,
  setModel(model) { if (feed) feed.setModel(model); },
  stop() { if (feed) feed.stop(); },
  retry() { if (feed) feed.start(); },
};

window.DroneVisionUnity = api;
// Unity may have called Start before this module finished loading
if (window.__droneVisionPending !== undefined) {
  api.start(window.__droneVisionPending);
  delete window.__droneVisionPending;
}
