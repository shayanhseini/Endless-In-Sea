// Camera-preview drawing: skeleton, the two wrists that fly the drone (the wings), and the
// player frame that turns green on lock. Draws in RAW image coordinates; mirror
// the canvas with CSS (transform: scaleX(-1)) together with the <video>.

import { SKELETON, L_SHOULDER, R_SHOULDER, L_WRIST, R_WRIST, COUNT } from './core/landmarks.js';

const HAND_COLORS = { held: '#34d399', free: '#f7c930' };
const SIDE_COLORS = { '-1': '#38bdf8', '0': '#34d399', '1': '#f7c930' };
const VERT_COLORS = { '1': '#a78bfa', '-1': '#fb923c' };
export const FRAME_COLORS = { searching: 'rgba(255,255,255,0.85)', detected: '#f7c930', locked: '#34d399' };

/**
 * Draws a sleek steering wheel (فرمون) centered between both tracked wrists.
 * Widening wrist distance grows the wheel & sweeps a glowing throttle power arc around the rim!
 */
function drawSteeringWheel(ctx, lw, rw, ls, rs, w, h, wheelColor, scale) {
  // Spatial L/R wrist swap guard (matches DroneTracker.cs so the steering wheel graphic never flips upside-down)
  let lx = lw.x * w, ly = lw.y * h;
  let rx = rw.x * w, ry = rw.y * h;
  if (rx - lx > w * 0.04) {
    const tx = lx, ty = ly;
    lx = rx; ly = ry;
    rx = tx; ry = ty;
  }
  const cx = (lx + rx) * 0.5;
  const cy = (ly + ry) * 0.5;
  const vx = lx - rx;
  const vy = ly - ry;
  const dist = Math.hypot(vx, vy);
  const radius = Math.max(scale * 0.11, Math.min(scale * 0.44, dist * 0.52));
  const ang = Math.atan2(vy, vx);

  // Match DroneTracker.cs scale-invariant wrist-span throttle (1.32 .. 2.25 shoulder widths)
  let throttle = 0;
  if (ls && rs) {
    const sw = Math.hypot((ls.x - rs.x) * w, (ls.y - rs.y) * h);
    if (sw > 4) {
      const spanRatio = dist / sw;
      const u = Math.max(0, Math.min(1, (spanRatio - 1.32) / (2.25 - 1.32)));
      throttle = u * u * (3 - 2 * u);
    }
  }

  ctx.save();
  ctx.translate(cx, cy);
  ctx.rotate(ang);

  const rimColor = throttle > 0.45 ? '#fbbf24' : wheelColor;

  // Outer steering wheel rim
  ctx.lineWidth = Math.max(4, scale * 0.018);
  ctx.strokeStyle = rimColor;
  ctx.shadowColor = rimColor;
  ctx.shadowBlur = scale * (0.025 + throttle * 0.030);
  ctx.beginPath();
  ctx.arc(0, 0, radius, 0, Math.PI * 2);
  ctx.stroke();

  // Proportional outer throttle power arc (glows orange-gold as player widens the wheel to gas up!)
  if (throttle > 0.03) {
    const sweep = Math.PI * 1.45 * throttle;
    const startA = -Math.PI * 0.5 - sweep * 0.5;
    ctx.lineWidth = Math.max(4, scale * 0.016);
    ctx.strokeStyle = throttle > 0.72 ? '#ff6b1a' : '#f59e0b';
    ctx.shadowColor = '#f59e0b';
    ctx.shadowBlur = scale * 0.035;
    ctx.beginPath();
    ctx.arc(0, 0, radius + Math.max(6, scale * 0.024), startA, startA + sweep);
    ctx.stroke();
  }

  // Three ergonomic spokes (left, right, bottom) + center hub
  ctx.shadowBlur = 0;
  ctx.lineWidth = Math.max(3, scale * 0.012);
  ctx.strokeStyle = 'rgba(255,255,255,0.78)';
  ctx.beginPath();
  ctx.moveTo(-radius * 0.92, 0);
  ctx.lineTo(radius * 0.92, 0);
  ctx.moveTo(0, 0);
  ctx.lineTo(0, radius * 0.92);
  ctx.stroke();

  // Top 12-o'clock centering stripe (local -Y = top of wheel)
  ctx.lineWidth = Math.max(5, scale * 0.020);
  ctx.strokeStyle = '#ffffff';
  ctx.beginPath();
  ctx.moveTo(0, -radius * 1.07);
  ctx.lineTo(0, -radius * 0.78);
  ctx.stroke();

  // Center hub cap
  ctx.fillStyle = rimColor;
  ctx.beginPath();
  ctx.arc(0, 0, Math.max(5, radius * 0.18), 0, Math.PI * 2);
  ctx.fill();
  ctx.restore();
}

/**
 * @param state { held, side, vert } — from the C# core: hands held on wheel (green) or
 *              not (gold), steering zone -1/0/+1
 */
export function drawOverlay(ctx, landmarks, state, { minVisibility = 0.5, handVisibility = 0.35, clear = true, ghost = false, light = false, wheelMode = true } = {}) {
  const { width: w, height: h } = ctx.canvas;
  if (clear) ctx.clearRect(0, 0, w, h);
  if (!landmarks) return;
  if (ghost) {
    // a body the model sees but that is not the player
    ctx.save();
    ctx.lineWidth = Math.max(2, Math.min(w, h) * 0.006);
    ctx.strokeStyle = 'rgba(200,200,200,0.6)';
    ctx.setLineDash([6, 6]);
    for (const [a, b] of SKELETON) {
      const pa = landmarks[a], pb = landmarks[b];
      if (!pa || !pb || (pa.visibility ?? 1) < minVisibility || (pb.visibility ?? 1) < minVisibility) continue;
      ctx.beginPath(); ctx.moveTo(pa.x * w, pa.y * h); ctx.lineTo(pb.x * w, pb.y * h); ctx.stroke();
    }
    ctx.restore();
    return;
  }
  const P = (i, min = minVisibility) => landmarks[i] && (landmarks[i].visibility ?? 1) >= min ? landmarks[i] : null;
  const scale = Math.min(w, h);

  ctx.lineCap = 'round';
  ctx.lineWidth = Math.max(2, scale * 0.008);
  ctx.strokeStyle = 'rgba(255,255,255,0.45)';
  for (const [a, b] of light ? [] : SKELETON) {
    const pa = P(a, a === L_WRIST || a === R_WRIST ? handVisibility : minVisibility);
    const pb = P(b, b === L_WRIST || b === R_WRIST ? handVisibility : minVisibility);
    if (!pa || !pb) continue;
    ctx.beginPath();
    ctx.moveTo(pa.x * w, pa.y * h);
    ctx.lineTo(pb.x * w, pb.y * h);
    ctx.stroke();
  }

  const color = state.held ? (SIDE_COLORS[String(state.side)] || HAND_COLORS.held) : HAND_COLORS.free;
  const lw = P(L_WRIST, handVisibility), rw = P(R_WRIST, handVisibility);
  const ls = P(L_SHOULDER), rs = P(R_SHOULDER);

  if (wheelMode) {
    if (lw && rw && state.held) {
      drawSteeringWheel(ctx, lw, rw, ls, rs, w, h, color, scale);
    }
  } else {
    if (ls && rs && state.held) {
      const dx = ls.x - rs.x, dy = ls.y - rs.y;
      ctx.lineWidth = Math.max(2, scale * 0.005);
      ctx.setLineDash([8, 8]);
      ctx.strokeStyle = state.vert ? VERT_COLORS[String(state.vert)] : 'rgba(255,255,255,0.45)';
      ctx.beginPath();
      ctx.moveTo((rs.x - dx * 1.6) * w, (rs.y - dy * 1.6) * h);
      ctx.lineTo((ls.x + dx * 1.6) * w, (ls.y + dy * 1.6) * h);
      ctx.stroke();
      ctx.setLineDash([]);
    }
    if (lw && rw && state.held) {
      ctx.lineWidth = Math.max(4, scale * 0.014);
      ctx.strokeStyle = state.side ? SIDE_COLORS[String(state.side)] : state.vert ? VERT_COLORS[String(state.vert)] : color;
      ctx.beginPath();
      ctx.moveTo(lw.x * w, lw.y * h);
      ctx.lineTo(rw.x * w, rw.y * h);
      ctx.stroke();
    }
  }

  // Hand grip dots
  ctx.fillStyle = color;
  for (const p of [lw, rw]) {
    if (!p) continue;
    ctx.beginPath();
    ctx.arc(p.x * w, p.y * h, Math.max(5, scale * 0.024), 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.fillStyle = 'rgba(255,255,255,0.8)';
  for (const p of [ls, rs]) {
    if (!p) continue;
    ctx.beginPath();
    ctx.arc(p.x * w, p.y * h, Math.max(3, scale * 0.01), 0, Math.PI * 2);
    ctx.fill();
  }
}

/** Smoothed box around the visible body (0..1 image coords), or null. */
export function bodyBox(landmarks, prev, { minVisibility = 0.5, pad = 0.14, smooth = 0.35 } = {}) {
  if (!landmarks) return null;
  let x0 = 1, y0 = 1, x1 = 0, y1 = 0, n = 0;
  for (let i = 0; i < COUNT; i++) {
    const p = landmarks[i];
    if (!p || (p.visibility ?? 1) < minVisibility) continue;
    if (p.x < -0.1 || p.x > 1.1 || p.y < -0.1 || p.y > 1.1) continue;
    x0 = Math.min(x0, p.x); x1 = Math.max(x1, p.x);
    y0 = Math.min(y0, p.y); y1 = Math.max(y1, p.y);
    n++;
  }
  if (n < 4) return null;
  const bw = x1 - x0, bh = y1 - y0;
  const box = {
    x0: Math.max(0.01, x0 - bw * pad), x1: Math.min(0.99, x1 + bw * pad),
    y0: Math.max(0.01, y0 - bh * pad * 0.8), y1: Math.min(0.99, y1 + bh * pad * 0.5),
  };
  if (!prev) return box;
  for (const k of ['x0', 'x1', 'y0', 'y1']) box[k] = prev[k] + (box[k] - prev[k]) * smooth;
  return box;
}

/**
 * Central exhibition podium guide: dims bystander margins on the left/right flanks so only
 * the foreground player's center spot stands out cleanly.
 * @param subtleOnly  when true (player locked), dims flanks gently without dashed search brackets
 */
export function drawStageZone(ctx, stageZone = 0.46, subtleOnly = false) {
  const { width: w, height: h } = ctx.canvas;
  const z = Math.max(0.28, Math.min(0.90, stageZone));
  const x0 = (0.5 - z * 0.5) * w;
  const x1 = (0.5 + z * 0.5) * w;
  const y0 = h * 0.08;
  const y1 = h * 0.92;
  const s = Math.min(w, h);

  ctx.save();
  // Dim the outer bystander margins outside the central player podium
  ctx.fillStyle = subtleOnly ? 'rgba(4, 10, 20, 0.24)' : 'rgba(4, 10, 20, 0.36)';
  ctx.fillRect(0, 0, x0, h);
  ctx.fillRect(x1, 0, w - x1, h);

  if (!subtleOnly) {
    ctx.strokeStyle = 'rgba(247, 201, 48, 0.64)';
    ctx.lineWidth = Math.max(2, s * 0.007);
    ctx.setLineDash([Math.max(6, s * 0.02), Math.max(5, s * 0.016)]);
    ctx.strokeRect(x0, y0, x1 - x0, y1 - y0);
  }
  ctx.restore();
}

/**
 * Scanner-style corner frame around the player.
 * @param phase 'searching' | 'detected' | 'locked'
 * @param progress 0..1 lock progress (drawn along the frame while 'detected')
 * @param pulse 0..1 extra glow right after locking
 */
export function drawBodyFrame(ctx, box, phase, progress = 0, pulse = 0) {
  if (!box) return;
  const { width: w, height: h } = ctx.canvas;
  const x = box.x0 * w, y = box.y0 * h, bw = (box.x1 - box.x0) * w, bh = (box.y1 - box.y0) * h;
  const s = Math.min(w, h);
  const color = FRAME_COLORS[phase] || FRAME_COLORS.searching;
  const len = Math.min(bw, bh) * 0.22;
  ctx.save();
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  ctx.strokeStyle = color;
  ctx.lineWidth = Math.max(3, s * (phase === 'locked' ? 0.014 : 0.009));
  if (phase === 'locked') {
    ctx.shadowColor = color;
    ctx.shadowBlur = s * (0.03 + 0.05 * pulse);
    ctx.fillStyle = `rgba(52, 211, 153, ${0.10 + 0.12 * pulse})`;
    ctx.fillRect(x, y, bw, bh);
  }
  // four corner brackets
  const corners = [[x, y, 1, 1], [x + bw, y, -1, 1], [x, y + bh, 1, -1], [x + bw, y + bh, -1, -1]];
  ctx.beginPath();
  for (const [cx, cy, dx, dy] of corners) {
    ctx.moveTo(cx + dx * len, cy);
    ctx.lineTo(cx, cy);
    ctx.lineTo(cx, cy + dy * len);
  }
  ctx.stroke();
  // lock progress along the bottom edge
  if (phase === 'detected' && progress > 0) {
    ctx.shadowBlur = 0;
    ctx.strokeStyle = FRAME_COLORS.locked;
    ctx.lineWidth = Math.max(4, s * 0.012);
    ctx.beginPath();
    ctx.moveTo(x + len, y + bh);
    ctx.lineTo(x + len + (bw - 2 * len) * Math.min(1, progress), y + bh);
    ctx.stroke();
  }
  ctx.restore();
}
