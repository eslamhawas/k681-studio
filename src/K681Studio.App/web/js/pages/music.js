import { call, on } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { Keyboard } from '../keyboard.js';
import {
  $, $$, esc, toast, errorMessage, setRangeFill, applyWash, linkLabel, linkKind, clamp,
  rgbToHex, mixHex, effectUi,
} from '../util.js';

const STYLE_NAMES = [
  'Audio dance - soft',
  'Dazzling - rock',
  'Clouds rise and snow fly',
  'Light field change - voice',
  'The gurgling stream',
  'Blooming - passion',
  'Pearl falling jade plate',
  'Clouds follow the moon',
  'Mountains and flowing waters',
  'Raining like silk',
];

const ACCENTS = [
  { hue: null, label: 'music.defaultAccent', bg: 'conic-gradient(from 20deg, #ff3b30, #ffd60a, #34c759, #32d5f5, #0a84ff, #ff2d92, #ff3b30)' },
  { hue: 0, bg: '#FF3B30' },
  { hue: 120, bg: '#34C759' },
  { hue: 220, bg: '#0A84FF' },
  { hue: 40, bg: '#FFD60A' },
  { hue: 300, bg: '#FF2D92' },
  { hue: 180, bg: '#32D5F5' },
];

let root = null;
let current = null;
let els = {};
let kb = null;
let rendered = false;
let frameColors = null;
let unsubscribeFrame = null;
let busyToggle = false;
let stopRequested = false;
let draft = { style: 1, gain: 1, smoothness: 2, baseHue: null };
let draftReady = false;

export function mount(outlet, ctx) {
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  kb = null;
  frameColors = null;
  busyToggle = false;
  stopRequested = false;
  unsubscribeFrame?.();
  unsubscribeFrame = on('musicFrame', (data) => {
    if (!data || !Array.isArray(data.colors)) return;
    frameColors = data.colors;
    if (!kb) return;
    kb.setLedColors(frameColors, 1);
    if (current) paintWashFromFrame();
  });
  return { update, destroy };
}

function destroy() {
  unsubscribeFrame?.();
  unsubscribeFrame = null;
  kb?.destroy();
  kb = null;
  rendered = false;
  frameColors = null;
  if (root) {
    root.remove();
    root = null;
  }
}

function dominant(colors) {
  if (!Array.isArray(colors)) return [];
  const lit = colors.filter((c) => Array.isArray(c) && c[0] + c[1] + c[2] > 36);
  if (!lit.length) return [];
  const sorted = [...lit].sort((a, b) => (b[0] + b[1] + b[2]) - (a[0] + a[1] + a[2]));
  const a = sorted[0];
  const b = sorted[Math.floor(sorted.length / 3)] || a;
  const c = sorted[Math.floor((sorted.length * 2) / 3)] || b;
  return [rgbToHex(a), rgbToHex(b), rgbToHex(c)];
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  paint(state);
}

function syncDraftFromState(state) {
  if (draftReady) return;
  draft = {
    style: clamp(Number(state.music.style) || 1, 1, 10),
    gain: clamp(Number(state.music.gain) ?? 1, 0, 2),
    smoothness: clamp(Number(state.music.smoothness) ?? 2, 0, 4),
    baseHue: state.music.baseHue === null || state.music.baseHue === undefined ? null : Number(state.music.baseHue),
  };
  draftReady = true;
}

function render(state) {
  rendered = true;
  syncDraftFromState(state);
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="music.title">${esc(t('music.title'))}</h1>
        <p class="page-sub" data-i18n="music.subtitle">${esc(t('music.subtitle'))}</p>
      </div>
    </div>
    <div id="mu-notice"></div>
    <div class="music-grid">
      <section class="panel panel--desk music-preview">
        <div class="stage-head">
          <div class="stage-title-group">
            <span class="stage-title" data-i18n="music.preview">${esc(t('music.preview'))}</span>
            <span class="status-line" id="mu-status-line"></span>
          </div>
          <span class="tag" id="mu-tag"></span>
        </div>
        <div class="mat" id="mu-mat">
          <div class="mat-wash" aria-hidden="true"></div>
          <div class="mat-meta"><span class="dot" id="mu-mat-dot"></span><span id="mu-mat-link" class="ltr"></span></div>
          <div class="mat-label">${icon('music')}</div>
          <div class="mat-inner"><div id="mu-kb"></div></div>
        </div>
      </section>

      <div class="music-side">
        <section class="panel">
          <div class="section-head">
            <span class="section-title" data-i18n="music.toggle">${esc(t('music.toggle'))}</span>
            <label class="switch">
              <input type="checkbox" id="mu-toggle" aria-label="${esc(t('music.toggle'))}" />
              <span class="switch-ui"></span>
            </label>
          </div>
          <div class="music-controls">
            <div class="field">
              <label class="field-label" for="mu-style" data-i18n="music.style">${esc(t('music.style'))}</label>
              <div class="select-wrap">
                <select class="select" id="mu-style">
                  ${STYLE_NAMES.map((name, i) => `<option value="${i + 1}" dir="auto">${esc(name)}</option>`).join('')}
                </select>
                ${icon('chevronDown', 'select-chevron')}
              </div>
            </div>
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="mu-gain" data-i18n="music.gain">${esc(t('music.gain'))}</label>
                <span class="field-value num" id="mu-gain-value">${draft.gain.toFixed(2)}</span>
              </div>
              <input class="range" type="range" id="mu-gain" min="0" max="2" step="0.05" aria-label="${esc(t('music.gain'))}" />
            </div>
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="mu-smooth" data-i18n="music.smoothness">${esc(t('music.smoothness'))}</label>
                <span class="field-value num" id="mu-smooth-value">${draft.smoothness}</span>
              </div>
              <input class="range" type="range" id="mu-smooth" min="0" max="4" step="1" aria-label="${esc(t('music.smoothness'))}" />
            </div>
          </div>
          <p class="hint" id="mu-status" style="margin-top: 12px;"></p>
        </section>

        <section class="panel">
          <div class="panel-head">
            <div class="panel-title" data-i18n="music.accent">${esc(t('music.accent'))}</div>
          </div>
          <div class="swatch-grid" id="mu-swatches" role="group" aria-label="${esc(t('music.accent'))}">
            ${ACCENTS.map((a, i) => `<button type="button" class="swatch" data-accent="${i}" style="--swatch: ${a.bg}; background: ${a.bg};" title="${esc(a.label ? t(a.label) : `Hue ${a.hue}°`)}" aria-label="${esc(a.label ? t(a.label) : `Hue ${a.hue}°`)}"></button>`).join('')}
          </div>
          <p class="hint" style="margin-top: 12px;" data-i18n="music.note">${esc(t('music.note'))}</p>
        </section>
      </div>
    </div>
  `;

  els = {
    notice: $('#mu-notice', root),
    statusLine: $('#mu-status-line', root),
    tag: $('#mu-tag', root),
    mat: $('#mu-mat', root),
    matDot: $('#mu-mat-dot', root),
    matLink: $('#mu-mat-link', root),
    kbHost: $('#mu-kb', root),
    toggle: $('#mu-toggle', root),
    style: $('#mu-style', root),
    gain: $('#mu-gain', root),
    gainValue: $('#mu-gain-value', root),
    smooth: $('#mu-smooth', root),
    smoothValue: $('#mu-smooth-value', root),
    status: $('#mu-status', root),
    swatches: $('#mu-swatches', root),
  };

  kb = new Keyboard(els.kbHost, { profile: state.profile, label: t('music.preview') });
  // Apply draft to controls
  els.style.value = String(draft.style);
  els.gain.value = String(draft.gain);
  els.smooth.value = String(draft.smoothness);
  setRangeFill(els.gain);
  setRangeFill(els.smooth);
  updateSwatches();

  bindEvents();
}

function bindEvents() {
  els.toggle.addEventListener('change', () => {
    if (els.toggle.checked) startMusic();
    else stopMusic();
  });
  els.style.addEventListener('change', () => {
    draft.style = clamp(Number(els.style.value) || 1, 1, 10);
    sendUpdate({ style: draft.style });
  });
  els.gain.addEventListener('input', () => {
    draft.gain = clamp(Number(els.gain.value), 0, 2);
    els.gainValue.textContent = draft.gain.toFixed(2);
    setRangeFill(els.gain);
    sendGainDebounced(draft.gain);
  });
  els.smooth.addEventListener('input', () => {
    draft.smoothness = clamp(Math.round(Number(els.smooth.value)), 0, 4);
    els.smoothValue.textContent = String(draft.smoothness);
    setRangeFill(els.smooth);
    sendUpdate({ smoothness: draft.smoothness });
  });
  els.swatches.addEventListener('click', (e) => {
    const btn = e.target.closest('.swatch');
    if (!btn) return;
    const accent = ACCENTS[Number(btn.dataset.accent)];
    if (!accent) return;
    draft.baseHue = accent.hue;
    updateSwatches();
    sendUpdate({ baseHue: accent.hue });
  });
}

function updateSwatches() {
  if (!els.swatches) return;
  $$('.swatch', els.swatches).forEach((btn) => {
    const accent = ACCENTS[Number(btn.dataset.accent)];
    const selected = accent && ((accent.hue === null && draft.baseHue === null) || (accent.hue !== null && draft.baseHue !== null && Number(draft.baseHue) === accent.hue));
    btn.classList.toggle('is-selected', !!selected);
  });
}

async function sendUpdate(patch) {
  try {
    await call('music.update', patch);
  } catch (err) {
    toast(errorMessage(err), 'error');
  }
}

const sendGainDebounced = (() => {
  let timer = null;
  let last = 1;
  return (gain) => {
    last = gain;
    clearTimeout(timer);
    timer = setTimeout(() => sendUpdate({ gain: last }), 110);
  };
})();

async function startMusic() {
  if (!current || busyToggle) return;
  if (!current.music.canRun) {
    toast(t('music.needUsb'), 'warning');
    if (current) paint(current);
    return;
  }
  busyToggle = true;
  paint(current);
  try {
    await call('music.start');
  } catch (err) {
    toast(errorMessage(err), 'error');
    if (current) paint(current);
  } finally {
    busyToggle = false;
    if (current) paint(current);
  }
}

async function stopMusic() {
  if (busyToggle) return;
  busyToggle = true;
  if (current) paint(current);
  try {
    await call('music.stop', { restore: true });
    frameColors = null;
    if (kb) kb.clearLighting();
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyToggle = false;
    if (current) paint(current);
  }
}

function paintWashFromFrame() {
  if (!current || !els.mat) return;
  const colors = dominant(frameColors);
  applyWash(els.mat, current, colors);
}

function paint(state) {
  if (!root) return;
  syncDraftFromState(state);
  const d = state.device;
  const music = state.music;
  const running = !!music.running;
  const canRun = !!music.canRun;

  // Local USB notice
  if (!canRun) {
    els.notice.innerHTML = `<div class="notice notice--warning" role="status">${icon('usb', 'notice-icon')}<div class="notice-body">${esc(t('music.needUsb'))}</div></div>`;
  } else {
    els.notice.innerHTML = '';
  }

  // If the link dropped while running, stop and let the host restore.
  if (running && !canRun && !stopRequested) {
    stopRequested = true;
    Promise.resolve(call('music.stop', { restore: true })).catch(() => { }).finally(() => { stopRequested = false; });
  }

  const dotCls = running ? 'dot--accent' : (d.isDemo ? 'dot--warning' : d.connected ? 'dot--success' : 'dot--danger');
  els.statusLine.innerHTML = `<span class="dot ${dotCls}"></span><span>${esc(running ? t('music.running') : t('music.stopped'))}</span>`;
  els.tag.textContent = linkLabel(state);
  els.tag.classList.toggle('tag--accent', running);
  els.matDot.className = `dot ${d.isDemo ? 'dot--warning' : d.connected ? (d.hasDevice ? 'dot--success' : 'dot--warning') : 'dot--danger'}`;
  els.matLink.textContent = `${state.profile.model} · ${linkLabel(state)}`;

  if (!busyToggle) els.toggle.checked = running;
  els.toggle.disabled = !canRun || busyToggle;
  els.status.textContent = running ? t('music.running') : t('music.stopped');
  els.style.disabled = busyToggle;

  // Controls reflect draft
  if (Number(els.style.value) !== draft.style) els.style.value = String(draft.style);
  if (document.activeElement !== els.gain) els.gain.value = String(draft.gain);
  if (document.activeElement !== els.smooth) els.smooth.value = String(draft.smoothness);
  els.gainValue.textContent = draft.gain.toFixed(2);
  els.smoothValue.textContent = String(draft.smoothness);
  setRangeFill(els.gain);
  setRangeFill(els.smooth);
  updateSwatches();

  // Keyboard preview
  if (running) {
    if (frameColors) {
      kb.setLedColors(frameColors, 1);
    } else {
      kb.clearLighting();
    }
  } else {
    const page = d.page;
    if (page) {
      kb.setLightingEffect({
        effect: effectUi(page),
        brightness: clamp(page.brightness ?? 0, 0, 4),
        speed: clamp(page.speed ?? 0, 0, 4),
        color: page.color ?? 7,
        rgb: d.rgb,
        palette: state.profile.colors,
      });
    } else {
      kb.clearLighting();
    }
  }

  // Wash
  if (running && frameColors) {
    paintWashFromFrame();
  } else {
    applyWash(els.mat, state);
  }
}
