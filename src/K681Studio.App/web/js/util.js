import { icon } from './icons.js';
import { t, getLanguage } from './i18n.js';

export const $ = (sel, root = document) => root.querySelector(sel);
export const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

export const PAGES = [
  { id: 'Home', key: 'nav.home', icon: 'home' },
  { id: 'Lighting', key: 'nav.lighting', icon: 'sun' },
  { id: 'PerKey', key: 'nav.perkey', icon: 'keyboard' },
  { id: 'Keymap', key: 'nav.keymap', icon: 'layers' },
  { id: 'Macros', key: 'nav.macros', icon: 'macro' },
  { id: 'Knob', key: 'nav.knob', icon: 'knob' },
  { id: 'Music', key: 'nav.music', icon: 'music' },
  { id: 'Profiles', key: 'nav.profiles', icon: 'folder' },
  { id: 'Settings', key: 'nav.settings', icon: 'sliders' },
];

export function normalizePage(page) {
  if (!page) return 'Home';
  if (String(page).toLowerCase() === 'dashboard') return 'Home';
  return PAGES.some((p) => p.id.toLowerCase() === String(page).toLowerCase())
    ? PAGES.find((p) => p.id.toLowerCase() === String(page).toLowerCase()).id
    : 'Home';
}

export function esc(value) {
  return String(value ?? '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

export function clamp(value, min, max) {
  return Math.max(min, Math.min(max, value));
}

export function debounce(fn, ms) {
  let timer = null;
  let lastArgs = null;
  const wrapped = (...args) => {
    lastArgs = args;
    clearTimeout(timer);
    timer = setTimeout(() => {
      timer = null;
      const a = lastArgs;
      lastArgs = null;
      fn(...a);
    }, ms);
  };
  wrapped.cancel = () => { clearTimeout(timer); timer = null; };
  wrapped.flush = () => {
    if (timer) {
      clearTimeout(timer);
      timer = null;
      const a = lastArgs;
      lastArgs = null;
      fn(...(a ?? []));
    }
  };
  return wrapped;
}

export function shortLabel(label) {
  switch (label) {
    case 'Backspace': return 'Bksp';
    case 'CapsLock': return 'Caps';
    case 'Insert': return 'Ins';
    case 'Delete': return 'Del';
    case 'PageUp':
    case 'PgUp': return 'PgUp';
    case 'PageDown':
    case 'PgDn': return 'PgDn';
    case 'LShift':
    case 'RShift': return 'Shift';
    case 'LCtrl':
    case 'RCtrl': return 'Ctrl';
    case 'LWin':
    case 'RWin': return 'Win';
    case 'LAlt':
    case 'RAlt': return 'Alt';
    case 'Left': return '←';
    case 'Right': return '→';
    case 'Down': return '↓';
    case 'Up': return '↑';
    default: return label;
  }
}

export function setRangeFill(input) {
  const min = Number(input.min || 0);
  const max = Number(input.max || 100);
  const value = Number(input.value || 0);
  const pct = max > min ? ((value - min) / (max - min)) * 100 : 0;
  input.style.setProperty('--fill', `${clamp(pct, 0, 100)}%`);
}

/* ------------------------------------------------------------------ */
/* Colors                                                              */
/* ------------------------------------------------------------------ */

export function rgbToHex(rgb) {
  if (!rgb) return '#000000';
  const [r, g, b] = Array.isArray(rgb)
    ? rgb
    : [(rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255];
  return '#' + [r, g, b].map((v) => clamp(Math.round(v), 0, 255).toString(16).padStart(2, '0')).join('').toUpperCase();
}

export function hexToRgb(hex) {
  let clean = String(hex ?? '').trim().replace(/^#/, '');
  if (clean.length === 3) clean = clean.split('').map((c) => c + c).join('');
  if (!/^[0-9a-fA-F]{6}$/.test(clean)) return null;
  return [
    parseInt(clean.slice(0, 2), 16),
    parseInt(clean.slice(2, 4), 16),
    parseInt(clean.slice(4, 6), 16),
  ];
}

export function rgbToHsv([r, g, b]) {
  r /= 255; g /= 255; b /= 255;
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const d = max - min;
  let h = 0;
  if (d !== 0) {
    if (max === r) h = 60 * (((g - b) / d) % 6);
    else if (max === g) h = 60 * ((b - r) / d + 2);
    else h = 60 * ((r - g) / d + 4);
  }
  if (h < 0) h += 360;
  return [h, max === 0 ? 0 : d / max, max];
}

export function hsvToRgb(h, s, v) {
  h = ((h % 360) + 360) % 360;
  const c = v * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = v - c;
  let r = 0, g = 0, b = 0;
  if (h < 60) [r, g, b] = [c, x, 0];
  else if (h < 120) [r, g, b] = [x, c, 0];
  else if (h < 180) [r, g, b] = [0, c, x];
  else if (h < 240) [r, g, b] = [0, x, c];
  else if (h < 300) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  return [Math.round((r + m) * 255), Math.round((g + m) * 255), Math.round((b + m) * 255)];
}

export function mixHex(a, b, amount) {
  const ca = hexToRgb(a) ?? [0, 0, 0];
  const cb = hexToRgb(b) ?? [0, 0, 0];
  return rgbToHex(ca.map((v, i) => v + (cb[i] - v) * amount));
}

/* ------------------------------------------------------------------ */
/* State helpers                                                       */
/* ------------------------------------------------------------------ */

export function linkKind(state) {
  const d = state?.device;
  if (!d) return 'demo';
  if (d.isDemo) return 'demo';
  if (!d.connected) return 'offline';
  return d.linkKind || (d.wired ? 'wired' : d.wireless ? 'wireless' : d.bluetooth ? 'bluetooth' : 'offline');
}

export function linkLabel(state) {
  const d = state?.device;
  if (!d) return t('status.disconnected');
  if (d.isDemo) return t('status.demo');
  if (!d.connected) return t('status.disconnected');
  switch (linkKind(state)) {
    case 'wired': return t('status.usb');
    case 'wireless': return t('status.wireless');
    case 'bluetooth': return d.hasDevice ? t('status.bluetooth') : t('status.sleeping');
    default: return t('status.disconnected');
  }
}

export function linkShort(state) {
  const d = state?.device;
  if (!d) return t('flyout.offline');
  if (d.isDemo) return t('flyout.demo');
  if (!d.connected) return t('flyout.offline');
  switch (linkKind(state)) {
    case 'wired': return 'USB';
    case 'wireless': return '2.4G';
    case 'bluetooth': return t('status.bluetooth');
    default: return t('flyout.offline');
  }
}

export function activeProfile(state) {
  const id = state?.activeProfileId;
  if (!id) return null;
  return (state.profiles || []).find((p) => p.id === id) ?? null;
}

export function effectUi(page) {
  if (!page) return 20;
  if (page.custom || page.effectUi === 19) return 19;
  if (page.effectUi === 20 || page.effect === 0) return 20;
  return page.effectUi ?? page.effect;
}

export function isSupportedEffect(ui) {
  return ui === 19 || ui === 20 || [1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 12, 13, 15, 16, 17].includes(ui);
}

export function effectDisplay(state, ui) {
  if (ui === 19) return t('home.effectCustom');
  if (ui === 20 || ui === 0) return t('home.effectOff');
  const effects = state?.profile?.effects || [];
  const found = effects.find((e) => e.ui === ui);
  return found ? found.name : `Effect ${ui}`;
}

export function effectAccent(state, ui) {
  const found = (state?.profile?.effects || []).find((e) => e.ui === ui);
  return found?.accent || '#F05252';
}

export function paletteColor(state, index) {
  if (index === 7 || index == null) return effectAccent(state, 19);
  const found = (state?.profile?.colors || []).find((c) => c.index === index);
  return found?.hex || '#F05252';
}

export function profileName(state) {
  const active = activeProfile(state);
  return active ? active.name : null;
}

export function sleepLabel(seconds) {
  const mins = Number(seconds) / 60;
  const arabic = getLanguage() === 'ar';
  const num = new Intl.NumberFormat(arabic ? 'ar-EG' : 'en-US', { maximumFractionDigits: 1 }).format(mins);
  return arabic ? `${num} دقيقة` : `${num} min`;
}

export function deviceTitle(state) {
  return state?.profile?.displayName || state?.profile?.model || 'K681';
}

export function statusNotice(state) {
  if (!state) return null;
  const d = state.device;
  if (d.error) {
    return { kind: 'error', icon: 'error', text: d.error, action: null };
  }
  if (!d.isDemo && !d.connected) {
    return { kind: 'error', icon: 'error', text: t('notice.notFound'), action: 'reconnect', actionLabel: t('notice.reconnect') };
  }
  if (d.connected && !d.pageLoaded) {
    if (d.isReading) {
      return { kind: 'info', icon: 'refresh', text: t('notice.reading'), action: null };
    }
    if (d.hasDevice) {
      return { kind: 'error', icon: 'alert', text: t('notice.notLoaded'), action: 'refresh', actionLabel: t('notice.refresh') };
    }
    return { kind: 'warning', icon: 'alert', text: t('notice.idle'), action: 'reconnect', actionLabel: t('notice.reconnect') };
  }
  if (d.connected && d.pageLoaded && !d.pageFresh) {
    return { kind: 'warning', icon: 'alert', text: t('notice.cached'), action: 'refresh', actionLabel: t('notice.refresh') };
  }
  if (d.isDemo) {
    return { kind: 'info', icon: 'info', text: t('notice.demo'), action: null };
  }
  return null;
}

export function noticeHtml(notice) {
  if (!notice) return '';
  const actions = notice.action
    ? `<div class="notice-actions"><button type="button" class="btn btn--secondary btn--sm" data-notice-action="${notice.action}">${icon(notice.icon === 'refresh' ? 'refresh' : 'reconnect')}${esc(notice.actionLabel)}</button></div>`
    : '';
  return `<div class="notice notice--${notice.kind}" role="status">
    ${icon(notice.icon, 'notice-icon')}
    <div class="notice-body">${esc(notice.text)}</div>
    ${actions}
  </div>`;
}

/* ------------------------------------------------------------------ */
/* Lighting wash                                                       */
/* ------------------------------------------------------------------ */

function pickWashColors(rgb) {
  if (!Array.isArray(rgb)) return [];
  const lit = rgb.filter((c) => Array.isArray(c) && c[0] + c[1] + c[2] > 36);
  if (!lit.length) return [];
  if (lit.length <= 3) return lit.map((c) => rgbToHex(c));
  const a = lit[0];
  const b = lit[Math.floor(lit.length / 3)];
  const c = lit[Math.floor((lit.length * 2) / 3)];
  return [a, b, c].map((x) => rgbToHex(x));
}

export function applyWash(root, state, overrideColors) {
  const wash = root?.querySelector?.('.mat-wash');
  if (!wash) return;
  const page = state?.device?.page;
  if (!page) {
    wash.style.setProperty('--wash-opacity', '0');
    wash.classList.remove('is-animated');
    return;
  }
  const ui = effectUi(page);
  const custom = ui === 19;
  const light = clamp(Number(page.brightness) || 0, 0, 4);
  if (light === 0 || ui === 20) {
    wash.style.setProperty('--wash-opacity', '0');
    wash.classList.remove('is-animated');
    return;
  }

  let colors;
  if (overrideColors && overrideColors.length) {
    colors = overrideColors;
  } else if (custom) {
    colors = pickWashColors(state.device.rgb);
    if (!colors.length) colors = [effectAccent(state, 19)];
  } else {
    const accent = effectAccent(state, ui);
    const palette = paletteColor(state, page.color);
    colors = [accent, mixHex(accent, palette, 0.55), palette];
  }
  wash.style.setProperty('--wash-a', colors[0] || '#F05252');
  wash.style.setProperty('--wash-b', colors[1] || colors[0] || '#F05252');
  wash.style.setProperty('--wash-c', colors[2] || colors[1] || colors[0] || '#F05252');
  const opacity = [0, 0.15, 0.25, 0.35, 0.46][light];
  wash.style.setProperty('--wash-opacity', String(opacity));
  const speed = custom ? 2 : clamp(Number(page.speed) || 0, 0, 4);
  wash.style.setProperty('--wash-duration', `${Math.max(7, 22 - speed * 3)}s`);
  wash.classList.toggle('is-animated', !custom);
}

/* ------------------------------------------------------------------ */
/* Toasts & dialogs                                                    */
/* ------------------------------------------------------------------ */

let toastHost = null;

export function toast(message, kind = 'info', duration) {
  if (!message) return;
  if (!toastHost) {
    toastHost = document.getElementById('toasts');
    if (!toastHost) {
      toastHost = document.createElement('div');
      toastHost.id = 'toasts';
      toastHost.className = 'toasts';
      toastHost.setAttribute('aria-live', 'polite');
      document.body.appendChild(toastHost);
    }
  }
  const map = { success: 'success', error: 'error', warning: 'alert', info: 'info' };
  const node = document.createElement('div');
  node.className = `toast toast--${kind}`;
  node.setAttribute('role', kind === 'error' ? 'alert' : 'status');
  node.innerHTML = `${icon(map[kind] || 'info')}<div>${esc(message)}</div>`;
  toastHost.appendChild(node);
  const ms = duration ?? (kind === 'error' ? 5200 : 3600);
  setTimeout(() => {
    node.style.transition = 'opacity 180ms ease, transform 180ms ease';
    node.style.opacity = '0';
    node.style.transform = 'translateY(4px)';
    setTimeout(() => node.remove(), 200);
  }, ms);
}

export function openDialog(html, { onMount } = {}) {
  return new Promise((resolve) => {
    const dialog = document.createElement('dialog');
    dialog.className = 'modal';
    dialog.innerHTML = `<div class="modal-card">${html}</div>`;
    document.body.appendChild(dialog);
    let settled = false;
    const finish = (value) => {
      if (settled) return;
      settled = true;
      try { dialog.close(); } catch { }
      dialog.remove();
      resolve(value);
    };
    dialog.addEventListener('cancel', (e) => {
      e.preventDefault();
      finish(null);
    });
    dialog.addEventListener('click', (e) => {
      if (e.target === dialog) finish(null);
    });
    dialog.querySelectorAll('[data-modal-cancel]').forEach((btn) => {
      btn.addEventListener('click', () => finish(null));
    });
    if (onMount) onMount(dialog, finish);
    document.body.appendChild(dialog);
    // Move to end again in case onMount appended anything.
    if (!dialog.isConnected) document.body.appendChild(dialog);
    try { dialog.showModal(); } catch { dialog.setAttribute('open', ''); }
    const first = dialog.querySelector('input, select, textarea, [data-modal-autofocus]');
    if (first) {
      setTimeout(() => {
        try { first.focus(); if (first.select) first.select(); } catch { }
      }, 20);
    }
  });
}

export async function askText({
  title,
  text,
  defaultValue = '',
  placeholder = '',
  confirmLabel = t('common.save'),
  cancelLabel = t('common.cancel'),
  danger = false,
}) {
  const value = await openDialog(`
    <form data-modal-form novalidate>
      <div class="modal-title">${esc(title)}</div>
      ${text ? `<div class="modal-text">${esc(text)}</div>` : ''}
      <input class="input" type="text" data-modal-input value="${esc(defaultValue)}" placeholder="${esc(placeholder)}" autocomplete="off" />
      <div class="modal-actions">
        <button type="button" class="btn btn--ghost" data-modal-cancel>${esc(cancelLabel)}</button>
        <button type="submit" class="btn ${danger ? 'btn--danger' : 'btn--primary'}" data-modal-autofocus>${esc(confirmLabel)}</button>
      </div>
    </form>`, {
    onMount(dialog, finish) {
      const form = dialog.querySelector('[data-modal-form]');
      const input = dialog.querySelector('[data-modal-input]');
      form.addEventListener('submit', (e) => {
        e.preventDefault();
        const v = input.value.trim();
        if (!v) { input.focus(); return; }
        finish(v);
      });
    },
  });
  return value;
}

export async function confirmDialog({
  title,
  text,
  confirmLabel = t('common.ok'),
  cancelLabel = t('common.cancel'),
  danger = false,
}) {
  const result = await openDialog(`
    <div>
      <div class="modal-title">${esc(title)}</div>
      <div class="modal-text">${esc(text)}</div>
      <div class="modal-actions">
        <button type="button" class="btn btn--ghost" data-modal-cancel>${esc(cancelLabel)}</button>
        <button type="button" class="btn ${danger ? 'btn--danger' : 'btn--primary'}" data-modal-confirm data-modal-autofocus>${esc(confirmLabel)}</button>
      </div>
    </div>`, {
    onMount(dialog, finish) {
      dialog.querySelector('[data-modal-confirm]').addEventListener('click', () => finish(true));
    },
  });
  return result === true;
}

/* ------------------------------------------------------------------ */
/* Misc                                                                */
/* ------------------------------------------------------------------ */

export function hasArabic(text) {
  return /[\u0600-\u06FF]/.test(String(text ?? ''));
}

export function currentLocale() {
  return getLanguage() === 'ar' ? 'ar-EG' : 'en-US';
}

export function formatDate(iso) {
  try {
    return new Intl.DateTimeFormat(currentLocale(), {
      year: 'numeric', month: 'short', day: 'numeric',
    }).format(new Date(iso));
  } catch {
    return String(iso ?? '');
  }
}

export function isRtlNow() {
  return document.documentElement.dir === 'rtl';
}

export function errorMessage(error) {
  if (!error) return getLanguage() === 'ar' ? 'حدث خطأ.' : 'Something went wrong.';
  if (typeof error === 'string') return error;
  return error.message || String(error);
}
