import { sampleEffect } from './lighting-preview.js';

const CANVAS_W = 730;
const CANVAS_H = 300;

// Average keycap expansion around the KB.ini LED rects so the caps fill the
// real K681 75% grid instead of floating as small tiles.
const CAP_GROW_X = 5;
const CAP_GROW_Y = 3.5;

const SHIFTED = {
  '`': '~', '1': '!', '2': '@', '3': '#', '4': '$', '5': '%', '6': '^',
  '7': '&', '8': '*', '9': '(', '0': ')', '-': '_', '=': '+',
  '[': '{', ']': '}', '\\': '|', ';': ':', "'": '"', ',': '<', '.': '>', '/': '?',
};

const LEGEND_LABELS = {
  Backspace: 'Backspace',
  CapsLock: 'Caps Lock',
  LShift: 'Shift',
  RShift: 'Shift',
  LCtrl: 'Ctrl',
  RCtrl: 'Ctrl',
  LWin: 'Win',
  RWin: 'Win',
  LAlt: 'Alt',
  RAlt: 'Alt',
  Left: '←',
  Right: '→',
  Down: '↓',
  Up: '↑',
  Delete: 'Del',
  Insert: 'Ins',
  PgUp: 'PgUp',
  PgDn: 'PgDn',
  Space: '',
};

function displayLabel(label) {
  return LEGEND_LABELS[label] ?? label;
}

export class Keyboard {
  constructor(host, options = {}) {
    this.host = host;
    this.options = options;
    this.interactive = !!options.interactive;
    this.profile = options.profile;
    this.bindings = {};
    this.selected = -1;
    this.mode = 'none';
    this.opts = null;
    this.staticColors = null;
    this.staticIntensity = 1;
    this.raf = 0;
    this.lastDraw = 0;
    this.effectStart = performance.now();
    this.lastFrameColors = null;
    this.lastIntensity = 0;
    this.reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    this._resizeHandler = () => this._redraw();
    this.keyEls = new Map();
    this.caps = [];
    this.engineKeys = [];
    this._build();
  }

  _build() {
    const profile = this.profile;
    const root = document.createElement('div');
    root.className = 'kb';
    root.setAttribute('role', 'group');
    root.setAttribute('aria-label', this.options.label || 'K681 keyboard');

    const canvas = document.createElement('div');
    canvas.className = 'kb-canvas';

    const kbCase = document.createElement('div');
    kbCase.className = 'kb-case';
    canvas.appendChild(kbCase);

    const ledClip = document.createElement('div');
    ledClip.className = 'kb-led-clip';
    const ledCanvas = document.createElement('canvas');
    ledCanvas.className = 'kb-led-layer';
    ledCanvas.setAttribute('aria-hidden', 'true');
    ledClip.appendChild(ledCanvas);
    canvas.appendChild(ledClip);
    this.ledCanvas = ledCanvas;
    this.ctx = ledCanvas.getContext('2d');

    const indicators = document.createElement('div');
    indicators.className = 'kb-indicators';
    indicators.setAttribute('aria-hidden', 'true');
    indicators.innerHTML = '<i></i><i></i><i></i>';
    canvas.appendChild(indicators);

    const keys = (profile?.keys || []).filter((k) => k.w > 0 && k.h > 0);
    for (const key of keys) {
      const cx = key.x - CAP_GROW_X;
      const cy = key.y - CAP_GROW_Y;
      const cw = key.w + CAP_GROW_X * 2;
      const ch = key.h + CAP_GROW_Y * 2;
      const cap = { index: key.index, label: key.label, x: cx, y: cy, w: cw, h: ch, cx: key.x + key.w / 2, cy: key.y + key.h / 2 };
      this.caps.push(cap);
      this.engineKeys.push({ index: key.index, x: key.x, y: key.y, w: key.w, h: key.h });

      const el = document.createElement(this.interactive ? 'button' : 'div');
      if (this.interactive) el.type = 'button';
      el.className = 'kb-key';
      el.dataset.index = String(key.index);
      el.style.left = `${(cx / CANVAS_W) * 100}%`;
      el.style.top = `${(cy / CANVAS_H) * 100}%`;
      el.style.width = `${(cw / CANVAS_W) * 100}%`;
      el.style.height = `${(ch / CANVAS_H) * 100}%`;
      el.setAttribute('aria-label', `${key.label} · slot ${key.index}`);
      el.title = `${key.label} · slot ${key.index}`;

      const label = displayLabel(key.label);
      if (key.label === 'Space') {
        el.classList.add('kb-key--space');
        const mark = document.createElement('span');
        mark.className = 'kb-space-mark';
        mark.setAttribute('aria-hidden', 'true');
        el.appendChild(mark);
      } else {
        if (SHIFTED[key.label]) {
          el.classList.add('has-shift');
          const shift = document.createElement('span');
          shift.className = 'kb-shift';
          shift.textContent = SHIFTED[key.label];
          el.appendChild(shift);
        }
        const legend = document.createElement('span');
        legend.className = 'kb-legend';
        legend.textContent = label;
        if (label.length === 1) el.dataset.len = 'short';
        else if (label.length >= 4) el.dataset.len = 'long';
        el.appendChild(legend);
      }
      const sub = document.createElement('span');
      sub.className = 'kb-sub';
      el.appendChild(sub);

      this.keyEls.set(key.index, el);
      canvas.appendChild(el);
    }

    if (this.options.knob !== false) {
      const knobTag = this.interactive ? 'button' : 'div';
      const knob = document.createElement(knobTag);
      if (this.interactive) knob.type = 'button';
      knob.className = 'kb-knob';
      knob.dataset.index = '90';
      knob.setAttribute('aria-label', 'Knob · slot 90');
      knob.title = 'Knob · slot 90';
      knob.innerHTML = '<span class="kb-knob-inner"><span class="kb-knob-dot"></span></span>';
      this.knobEl = knob;
      canvas.appendChild(knob);
    }

    root.appendChild(canvas);
    this.root = root;
    this.canvas = canvas;
    this.host.textContent = '';
    this.host.appendChild(root);

    window.addEventListener('resize', this._resizeHandler);
    if (typeof ResizeObserver !== 'undefined') {
      this.resizeObserver = new ResizeObserver(this._resizeHandler);
      this.resizeObserver.observe(canvas);
    }

    if (this.interactive) {
      canvas.addEventListener('pointerdown', (e) => {
        const target = e.target.closest('.kb-key, .kb-knob');
        if (!target) return;
        const index = Number(target.dataset.index);
        if (target.classList.contains('kb-knob')) {
          this.options.onKnob?.(index, e);
          return;
        }
        const key = this._keyByIndex(index);
        this.options.onKeyDown?.(index, key, e);
      });
      for (const [index, el] of this.keyEls) {
        el.addEventListener('pointerenter', (e) => {
          if (e.buttons === 0 && e.pointerType === 'mouse') return;
          const key = this._keyByIndex(index);
          this.options.onKeyEnter?.(index, key, e);
        });
      }
      canvas.addEventListener('click', (e) => {
        if (e.detail !== 0) return; // pointer clicks are handled on pointerdown
        const target = e.target.closest('.kb-key, .kb-knob');
        if (!target) return;
        const index = Number(target.dataset.index);
        if (target.classList.contains('kb-knob')) this.options.onKnob?.(index, e);
        else this.options.onKeyDown?.(index, this._keyByIndex(index), e);
      });
    }
  }

  _keyByIndex(index) {
    return (this.profile?.keys || []).find((k) => k.index === index) || { index, label: `Key ${index}` };
  }

  /* ------------------------------------------------------------------ */
  /* Under-key LED layer                                                 */
  /* ------------------------------------------------------------------ */

  _roundRect(ctx, x, y, w, h, r) {
    const rr = Math.min(r, w / 2, h / 2);
    ctx.beginPath();
    ctx.moveTo(x + rr, y);
    ctx.lineTo(x + w - rr, y);
    ctx.quadraticCurveTo(x + w, y, x + w, y + rr);
    ctx.lineTo(x + w, y + h - rr);
    ctx.quadraticCurveTo(x + w, y + h, x + w - rr, y + h);
    ctx.lineTo(x + rr, y + h);
    ctx.quadraticCurveTo(x, y + h, x, y + h - rr);
    ctx.lineTo(x, y + rr);
    ctx.quadraticCurveTo(x, y, x + rr, y);
    ctx.closePath();
  }

  _drawColors(colors, intensity) {
    if (!this.ctx || !this.ledCanvas) return;
    const cw = this.ledCanvas.clientWidth;
    const ch = this.ledCanvas.clientHeight;
    if (!cw || !ch) return;
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    const bw = Math.round(cw * dpr);
    const bh = Math.round(ch * dpr);
    if (this.ledCanvas.width !== bw || this.ledCanvas.height !== bh) {
      this.ledCanvas.width = bw;
      this.ledCanvas.height = bh;
    }
    const ctx = this.ctx;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.clearRect(0, 0, bw, bh);
    ctx.setTransform(bw / CANVAS_W, 0, 0, bh / CANVAS_H, 0, 0);

    let sumR = 0, sumG = 0, sumB = 0, sumA = 0;
    if (colors && intensity > 0) {
      for (const cap of this.caps) {
        const c = colors[cap.index];
        if (!c) continue;
        const max = Math.max(c[0], c[1], c[2]);
        if (max <= 4) continue;
        const a = Math.min(1, intensity) * Math.min(1, (max / 255) * 1.12);
        if (a <= 0.02) continue;
        const r = Math.round(c[0]), g = Math.round(c[1]), b = Math.round(c[2]);
        // Bright slot light just outside the cap edges, plus a softer wider halo.
        ctx.fillStyle = `rgba(${r},${g},${b},${Math.min(1, a * .95).toFixed(3)})`;
        this._roundRect(ctx, cap.x - 3.2, cap.y - 2.8, cap.w + 6.4, cap.h + 5.6, 7);
        ctx.fill();
        ctx.fillStyle = `rgba(${r},${g},${b},${Math.min(1, a * .42).toFixed(3)})`;
        this._roundRect(ctx, cap.x - 6.4, cap.y - 5.4, cap.w + 12.8, cap.h + 10.8, 8.5);
        ctx.fill();
        sumR += r * a; sumG += g * a; sumB += b * a; sumA += a;
      }
    }

    this.lastFrameColors = colors;
    this.lastIntensity = intensity;

    if (this.knobEl) {
      if (sumA > 0.08) {
        const r = Math.round(sumR / sumA), g = Math.round(sumG / sumA), b = Math.round(sumB / sumA);
        this.knobEl.style.setProperty('--knob-led', `rgb(${r},${g},${b})`);
        this.knobEl.style.setProperty('--knob-glow', `rgba(${r},${g},${b},.5)`);
      } else {
        this.knobEl.style.removeProperty('--knob-led');
        this.knobEl.style.removeProperty('--knob-glow');
      }
    }
  }

  _redraw() {
    if (this.mode === 'effect' && this.opts) {
      if (!this.reducedMotion.matches) {
        this._drawEffectAt(performance.now() - this.effectStart);
      } else {
        this._drawEffectAt(0);
      }
    } else {
      this._drawColors(this.lastFrameColors, this.lastIntensity);
    }
  }

  _drawEffectAt(elapsedMs) {
    if (!this.opts) return;
    const colors = sampleEffect(this.opts, this.engineKeys, elapsedMs);
    this._drawColors(colors, 1);
  }

  _startLoop() {
    if (this.raf) return;
    if (this.reducedMotion.matches) return;
    const tick = (now) => {
      this.raf = 0;
      if (this.mode !== 'effect' || !this.opts) return;
      if (!document.hidden) {
        const elapsed = now - this.effectStart;
        if (elapsed - this.lastDraw >= 31) {
          this.lastDraw = elapsed;
          this._drawEffectAt(elapsed);
        }
      }
      this.raf = requestAnimationFrame(tick);
    };
    this.raf = requestAnimationFrame(tick);
  }

  _stopLoop() {
    if (this.raf) {
      cancelAnimationFrame(this.raf);
      this.raf = 0;
    }
  }

  /** Animated lighting preview for a firmware effect. */
  setLightingEffect(options = {}) {
    const ui = Number(options.effect) || 20;
    const brightness = Math.max(0, Math.min(4, Number(options.brightness) || 0));
    const next = {
      effect: ui,
      brightness,
      speed: Math.max(0, Math.min(4, Number(options.speed) || 0)),
      color: Number.isInteger(options.color) ? options.color : 7,
      rgb: options.rgb || null,
      palette: options.palette || [],
    };
    const effectChanged = this.mode !== 'effect' || !this.opts || this.opts.effect !== next.effect;
    this.mode = 'effect';
    this.opts = next;
    if (effectChanged) {
      this.effectStart = performance.now();
      this.lastDraw = 0;
    }
    if (ui === 20 || brightness <= 0 || (ui === 19 && !Array.isArray(next.rgb))) {
      this._stopLoop();
      this._drawColors(null, 0);
      return;
    }
    if (this.reducedMotion.matches) {
      this._stopLoop();
      this._drawEffectAt(0);
      return;
    }
    this._drawEffectAt(performance.now() - this.effectStart);
    this._startLoop();
  }

  /** Static colors such as the per-key RGB table or live music frames. */
  setLedColors(colors, intensity = 1) {
    this.mode = 'static';
    this.opts = null;
    this._stopLoop();
    this._drawColors(colors, intensity);
  }

  clearLighting() {
    this.mode = 'none';
    this.opts = null;
    this._stopLoop();
    this._drawColors(null, 0);
  }

  setBindings(labels) {
    this.bindings = labels || {};
    for (const [index, el] of this.keyEls) {
      const sub = el.querySelector('.kb-sub');
      const text = this.bindings[index] || '';
      sub.textContent = text;
      el.classList.toggle('has-sub', !!text);
      const key = this._keyByIndex(index);
      el.title = text ? `${key.label} · ${text} · slot ${index}` : `${key.label} · slot ${index}`;
    }
  }

  setSelected(index) {
    this.selected = index;
    for (const [i, el] of this.keyEls) el.classList.toggle('is-selected', i === index);
    this.knobEl?.classList.toggle('is-selected', index === 90);
  }

  destroy() {
    this._stopLoop();
    this.resizeObserver?.disconnect();
    window.removeEventListener('resize', this._resizeHandler);
    this.host.textContent = '';
    this.keyEls.clear();
    this.caps = [];
    this.root = null;
    this.ctx = null;
  }
}

export function applyKeyboardColors(kb, colors, showColors = true) {
  if (!kb) return;
  if (!showColors || !Array.isArray(colors)) {
    kb.clearLighting();
    return;
  }
  kb.setLedColors(colors, 1);
}
