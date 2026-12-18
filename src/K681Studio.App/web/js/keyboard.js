import { rgbToHex, shortLabel, clamp } from './util.js';

const CANVAS_W = 730;
const CANVAS_H = 300;

export class Keyboard {
  constructor(host, options = {}) {
    this.host = host;
    this.options = options;
    this.interactive = !!options.interactive;
    this.colors = null;
    this.showColors = false;
    this.bindings = {};
    this.selected = -1;
    this.keyEls = new Map();
    this.profile = options.profile;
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

    const keys = (profile?.keys || []).filter((k) => k.w > 0 && k.h > 0);
    for (const key of keys) {
      const tag = this.interactive ? 'button' : 'div';
      const el = document.createElement(tag);
      if (this.interactive) el.type = 'button';
      el.className = 'kb-key';
      el.dataset.index = String(key.index);
      el.style.left = `${(key.x / CANVAS_W) * 100}%`;
      el.style.top = `${(key.y / CANVAS_H) * 100}%`;
      el.style.width = `${(key.w / CANVAS_W) * 100}%`;
      el.style.height = `${(key.h / CANVAS_H) * 100}%`;
      if (key.w >= 45) el.dataset.w = 'wide';
      else if (key.w <= 28) el.dataset.w = 'narrow';
      const legend = document.createElement('span');
      legend.className = 'kb-legend';
      legend.textContent = shortLabel(key.label);
      const sub = document.createElement('span');
      sub.className = 'kb-sub';
      el.append(legend, sub);
      el.setAttribute('aria-label', `${key.label} · slot ${key.index}`);
      el.title = `${key.label} · slot ${key.index}`;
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

  setColors(colors, showColors = true) {
    this.colors = colors;
    this.showColors = showColors;
    for (const [index, el] of this.keyEls) {
      const c = showColors && colors && index < colors.length ? colors[index] : null;
      const lit = c && (c[0] + c[1] + c[2] > 0);
      if (lit) {
        const luma = (c[0] * 299 + c[1] * 587 + c[2] * 114) / 1000;
        el.classList.add('is-colored');
        el.style.setProperty('--kc', rgbToHex(c));
        el.style.setProperty('--kt', luma > 150 ? '#10140e' : '#f6f3ea');
      } else {
        el.classList.remove('is-colored');
        el.style.removeProperty('--kc');
        el.style.removeProperty('--kt');
      }
    }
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
    this.host.textContent = '';
    this.keyEls.clear();
    this.root = null;
  }
}

export function applyKeyboardColors(kb, colors, showColors = true) {
  if (!kb) return;
  const normalized = Array.isArray(colors)
    ? colors.map((c) => (Array.isArray(c) ? [clamp(c[0], 0, 255), clamp(c[1], 0, 255), clamp(c[2], 0, 255)] : [0, 0, 0]))
    : null;
  kb.setColors(normalized, showColors);
}
