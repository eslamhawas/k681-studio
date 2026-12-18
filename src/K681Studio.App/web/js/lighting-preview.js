import { hexToRgb, hsvToRgb } from './util.js';

const DEFAULT_COLOR = [240, 82, 82];
const U = 0.0001;

function clamp01(v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
function frac(v) { return v - Math.floor(v); }
function hash(n) {
  const s = Math.sin(n * 127.1 + 311.7) * 43758.5453;
  return frac(s);
}
function hsv(h, s, v) {
  const rgb = hsvToRgb(((h % 360) + 360) % 360, clamp01(s), clamp01(v));
  return [rgb[0], rgb[1], rgb[2]];
}
function scale(c, k) {
  return [Math.round(c[0] * k), Math.round(c[1] * k), Math.round(c[2] * k)];
}

function paletteRgb(opts, fallbackIndex = 0) {
  const list = opts.palette || [];
  const idx = Number.isInteger(opts.color) && opts.color >= 0 && opts.color <= 6 ? opts.color : (opts.color === 7 ? -1 : fallbackIndex);
  if (idx < 0) return null; // random/colourful handled per effect
  const found = list.find((c) => c.index === idx) || list[idx];
  const rgb = found ? hexToRgb(found.hex) : null;
  return rgb || DEFAULT_COLOR;
}

function chosenColor(opts, key, t, nx = 0, ny = 0) {
  if (opts.color === 7) {
    // "Random" in the OEM palette: colours drift across the keys.
    const hue = (key.index * 37 + t * 26 * (opts.speedFactor || 1)) % 360;
    return hsv(hue, 0.82, 1);
  }
  return paletteRgb(opts);
}

const BRIGHTNESS = [0, 0.36, 0.62, 0.84, 1];
// Preview time scale per speed step 0..4. The firmware animations are much
// slower than real-time loops: even at speed 4 a sweep takes a couple of
// seconds, so the preview runs on this reduced, non-linear speed ramp.
export const SPEED_FACTORS = [0.14, 0.24, 0.36, 0.52, 0.72];

/**
 * Synthesizes a representative frame of LED colors for the supported OEM
 * effects. Colors are indexed by RGB slot (0..125). This is purely a UI
 * preview; the firmware generates the real effect on the keyboard.
 */
export function sampleEffect(opts, keys, timeMs) {
  const frame = Array.from({ length: 126 }, () => [0, 0, 0]);
  const ui = Number(opts.effect) || 20;
  const bLevel = Math.max(0, Math.min(4, Math.round(Number(opts.brightness) || 0)));
  const master = BRIGHTNESS[bLevel] ?? 0;
  if (master <= 0 || ui === 20) return frame;

  if (ui === 19) {
    const rgb = Array.isArray(opts.rgb) ? opts.rgb : [];
    for (const key of keys) {
      const c = rgb[key.index];
      if (c) frame[key.index] = scale(c, master);
    }
    return frame;
  }

  const speed = Math.max(0, Math.min(4, Math.round(Number(opts.speed) || 0)));
  const sf = SPEED_FACTORS[speed] ?? SPEED_FACTORS[2];
  const t = (timeMs / 1000) * sf;
  const base = paletteRgb(opts) || DEFAULT_COLOR;

  for (const key of keys) {
    const i = key.index;
    const cx = key.x + key.w / 2;
    const cy = key.y + key.h / 2;
    const u = clamp01((cx - 29) / 600);
    const v = clamp01((cy - 27) / 226);
    const nx = u - 0.5;
    const ny = v - 0.5;
    const dx = nx * 1.9;
    const dy = ny;
    const d = Math.sqrt(dx * dx + dy * dy);
    const angle = Math.atan2(ny, nx);
    const h1 = hash(i * 1.37 + 4.2);
    const h2 = hash(i * 2.71 + 9.1);
    let color = base;
    let k = 0;

    switch (ui) {
      case 1: { // Fixed_on
        color = chosenColor(opts, key, t);
        k = 1;
        break;
      }
      case 2: { // Respire
        color = chosenColor(opts, key, t);
        k = 0.22 + 0.78 * (0.5 + 0.5 * Math.sin(t * 1.45));
        break;
      }
      case 3: { // Rainbow
        color = hsv(u * 280 + v * 70 + t * 48, 0.92, 1);
        k = 0.9;
        break;
      }
      case 4: { // Flash_away
        color = chosenColor(opts, key, t);
        const phase = frac(t * 0.55 + u * 0.55 + v * 0.2);
        const band = Math.exp(-Math.pow((phase - 0.5) / 0.11, 2));
        k = 0.07 + 0.93 * band;
        break;
      }
      case 5: { // Raindrops
        const col = Math.round(u * 16);
        const rowPhase = frac(t * 0.36 + hash(col * 3.7 + 1.3));
        const drop = Math.exp(-Math.pow((v - (1 - rowPhase)) / 0.12, 2));
        const flicker = 0.55 + 0.45 * Math.sin(t * 2.2 + h1 * 12);
        color = opts.color === 7 ? hsv((col * 42 + t * 22) % 360, 0.8, 1) : base;
        k = 0.08 + 0.92 * drop * flicker;
        break;
      }
      case 7: { // Ripples_shining
        color = chosenColor(opts, key, t);
        const ring = Math.max(0, Math.sin(d * 24 - t * 2.8));
        k = 0.1 + 0.9 * Math.pow(ring, 2.6);
        break;
      }
      case 8: { // Stars_twinkle
        color = opts.color === 7 ? hsv((h1 * 360 + t * 18) % 360, 0.7, 1) : base;
        const tw = Math.pow(0.5 + 0.5 * Math.sin(t * (1.1 + h1 * 2.4) + h2 * 20), 7);
        k = 0.05 + 0.95 * tw;
        break;
      }
      case 9: { // Shadow_disappear
        color = chosenColor(opts, key, t);
        const shadow = Math.pow(Math.max(0, Math.sin(u * 5.4 - t * 1.9 + v * 1.6)), 8);
        k = 0.04 + 0.96 * (1 - shadow);
        break;
      }
      case 10: { // Retro_snake
        color = opts.color === 7 ? hsv((h1 * 70 + t * 30) % 360, 0.82, 1) : base;
        const pos = frac((u * 2.6 + v * 1.1) - t * 0.85);
        const seg = pos * 4;
        k = (seg % 1) < 0.56 ? 1 : 0.05;
        break;
      }
      case 11: { // Neon_stream
        const wave = 0.5 + 0.5 * Math.sin((u * 2.4 + v * 1.8 - t * 0.9) * Math.PI * 2);
        color = hsv((u * 170 + v * 70 + t * 55) % 360, 0.92, 1);
        k = 0.1 + 0.9 * Math.pow(wave, 1.5);
        break;
      }
      case 12: { // Reaction
        const c1x = 0.33 + 0.22 * Math.cos(t * 0.65);
        const c1y = 0.36 + 0.2 * Math.sin(t * 0.8);
        const c2x = 0.68 + 0.18 * Math.cos(t * 0.52 + 2);
        const c2y = 0.64 + 0.22 * Math.sin(t * 0.72 + 1);
        const d1 = Math.sqrt(Math.pow((u - c1x) * 1.7, 2) + Math.pow(v - c1y, 2));
        const d2 = Math.sqrt(Math.pow((u - c2x) * 1.7, 2) + Math.pow(v - c2y, 2));
        const r1 = Math.pow(Math.max(0, Math.sin(d1 * 22 - t * 3.6)), 3);
        const r2 = Math.pow(Math.max(0, Math.sin(d2 * 22 - t * 3.1)), 3);
        color = opts.color === 7 ? hsv((d1 < d2 ? 8 : 205) + t * 25, 0.82, 1) : base;
        k = 0.09 + 0.91 * Math.max(r1, r2);
        break;
      }
      case 13: { // Sine_wave
        color = chosenColor(opts, key, t);
        const wave = 0.5 + 0.5 * Math.sin(u * 9.5 - t * 2.2 + v * 2.2);
        k = 0.12 + 0.88 * wave;
        break;
      }
      case 15: { // Rotating windmill
        color = chosenColor(opts, key, t);
        const ray = Math.pow(Math.max(0, Math.sin(angle * 5 - t * 1.8)), 2.2);
        k = 0.08 + 0.92 * ray;
        break;
      }
      case 16: { // Colorful waterfall
        const col = Math.round(u * 16);
        const p = frac(t * 0.4 + hash(col * 2.3 + 0.7));
        const fall = Math.exp(-Math.pow((v - (1 - p)) / 0.16, 2));
        color = hsv((u * 300 + t * 35) % 360, 0.9, 1);
        k = 0.1 + 0.9 * fall;
        break;
      }
      case 17: { // Blossoming
        const petals = 0.5 + 0.5 * Math.sin(angle * 5 + t * 0.65);
        const bloom = Math.pow(Math.max(0, Math.sin(d * 17 - t * 2.2 + petals * 1.6)), 1.7);
        color = opts.color === 7 ? hsv((angle * 57 + t * 30) % 360, 0.82, 1) : base;
        k = 0.1 + 0.9 * bloom * (0.55 + 0.45 * petals);
        break;
      }
      default:
        k = 0;
    }

    const kk = clamp01(k) * master;
    frame[i] = scale(color, kk);
  }
  return frame;
}
