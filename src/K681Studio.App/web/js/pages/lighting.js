import { call } from '../bridge.js';
import { t, colorLabel } from '../i18n.js';
import { icon } from '../icons.js';
import { Keyboard } from '../keyboard.js';
import {
  $, $$, esc, toast, debounce, errorMessage, setRangeFill, effectUi, applyWash,
  linkKind, linkLabel, clamp, paletteColor,
} from '../util.js';

let root = null;
let ctxRef = null;
let current = null;
let els = {};
let kb = null;
let rendered = false;
let draftBrightness = null;
let draftSpeed = null;
let draftColor = null;
let busyEffect = false;

const EFFECT_NAMES = new Map();

export function mount(outlet, ctx) {
  ctxRef = ctx;
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  kb = null;
  draftBrightness = null;
  draftSpeed = null;
  draftColor = null;
  busyEffect = false;
  Promise.resolve(call('app.refresh', { loadRgb: true })).catch(() => {});
  return { update, destroy, onRefresh };
}

function destroy() {
  kb?.destroy();
  kb = null;
  rendered = false;
  if (root) {
    root.remove();
    root = null;
  }
}

async function onRefresh() {
  draftBrightness = null;
  draftSpeed = null;
  draftColor = null;
  if (current) paint(current);
}

function effectRowName(e) {
  if (e.custom) return t('lighting.effectCustom');
  if (e.off) return t('home.effectOff');
  return e.name;
}

function effectRowDesc(e) {
  if (e.custom) return t('lighting.effectCustomDesc');
  if (e.off) return t('lighting.effectOffDesc');
  return t('lighting.effectFirmware', { n: e.hw });
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  syncDrafts(state);
  paint(state);
}

function syncDrafts(state) {
  const page = state.device.page;
  if (draftBrightness !== null && (!page || page.brightness === draftBrightness)) draftBrightness = null;
  if (draftSpeed !== null && (!page || page.speed === draftSpeed)) draftSpeed = null;
  if (draftColor !== null && (!page || page.color === draftColor)) draftColor = null;
}

function render(state) {
  rendered = true;
  const effects = [...(state.profile.effects || [])].sort((a, b) => a.ui - b.ui);
  EFFECT_NAMES.clear();
  effects.forEach((e) => EFFECT_NAMES.set(e.ui, e.name));

  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="lighting.title">${esc(t('lighting.title'))}</h1>
        <p class="page-sub" data-i18n="lighting.subtitle">${esc(t('lighting.subtitle'))}</p>
      </div>
      <div class="page-actions">
        <button type="button" class="btn btn--secondary" id="lighting-perkey">${icon('keyboard')}<span data-i18n="lighting.openPerKey">${esc(t('lighting.openPerKey'))}</span></button>
      </div>
    </div>

    <div class="lighting-grid">
      <section class="panel effects-panel" aria-label="${esc(t('lighting.effects'))}">
        <div class="effects-panel-head">
          <div class="panel-title" data-i18n="lighting.effects">${esc(t('lighting.effects'))}</div>
          <span class="faint num" style="font-size: var(--fs-11)">${effects.length}</span>
        </div>
        <div class="effects-list" id="lighting-effects" role="listbox" aria-label="${esc(t('lighting.effects'))}">
          ${effects.map((e) => `
            <button type="button" class="effect-row" role="option" data-ui="${e.ui}" aria-selected="false">
              <span class="effect-swatch" style="background: ${esc(e.accent)}"></span>
              <span class="effect-row-main">
                <span class="effect-row-name" dir="auto">${esc(effectRowName(e))}</span>
                <span class="effect-row-desc">${esc(effectRowDesc(e))}</span>
              </span>
              <span class="effect-row-check">${icon('check')}</span>
            </button>`).join('')}
        </div>
      </section>

      <div class="lighting-main">
        <section class="panel panel--desk lighting-preview-panel">
          <div class="stage-head">
            <div class="stage-title-group">
              <span class="stage-title" data-i18n="lighting.preview">${esc(t('lighting.preview'))}</span>
              <span class="tag" id="lighting-preview-tag"></span>
            </div>
            <div class="stage-meta">
              <span class="meta-item"><span class="meta-label" data-i18n="common.brightness">${esc(t('common.brightness'))}</span><span class="meta-value num" id="lighting-meta-brightness"></span></span>
              <span class="meta-item"><span class="meta-label" data-i18n="common.speed">${esc(t('common.speed'))}</span><span class="meta-value num" id="lighting-meta-speed"></span></span>
            </div>
          </div>
          <div class="mat" id="lighting-mat">
            <div class="mat-wash" aria-hidden="true"></div>
            <div class="mat-meta"><span class="dot" id="lighting-mat-dot"></span><span id="lighting-mat-link" class="ltr"></span></div>
            <div class="mat-label" id="lighting-mat-label" dir="auto"></div>
            <div class="mat-inner"><div id="lighting-kb"></div></div>
          </div>
        </section>

        <div class="lighting-controls">
          <section class="panel lighting-sliders">
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="lighting-brightness" data-i18n="common.brightness">${esc(t('common.brightness'))}</label>
                <span class="field-value num" id="lighting-brightness-value"></span>
              </div>
              <input class="range" type="range" id="lighting-brightness" min="0" max="4" step="1" aria-label="${esc(t('common.brightness'))}" />
            </div>
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="lighting-speed" data-i18n="common.speed">${esc(t('common.speed'))}</label>
                <span class="field-value num" id="lighting-speed-value"></span>
              </div>
              <input class="range" type="range" id="lighting-speed" min="0" max="4" step="1" aria-label="${esc(t('common.speed'))}" />
              <p class="hint" id="lighting-speed-hint" hidden></p>
            </div>
            <p class="hint" id="lighting-hint" hidden></p>
          </section>

          <section class="panel lighting-colors">
            <div class="field-head">
              <span class="field-label" data-i18n="lighting.color">${esc(t('lighting.color'))}</span>
              <span class="field-value" id="lighting-color-name"></span>
            </div>
            <div class="swatch-grid" id="lighting-swatches" role="group" aria-label="${esc(t('lighting.color'))}">
              ${(state.profile.colors || []).map((c) => `
                <button type="button" class="swatch" data-color="${c.index}" style="--swatch: ${esc(c.hex)}" aria-label="${esc(colorLabel(c.index))}" title="${esc(colorLabel(c.index))}"></button>`).join('')}
            </div>
            <p class="hint" id="lighting-color-hint"></p>
          </section>
        </div>
      </div>
    </div>
  `;

  els = {
    perkey: $('#lighting-perkey', root),
    effects: $('#lighting-effects', root),
    previewTag: $('#lighting-preview-tag', root),
    metaBrightness: $('#lighting-meta-brightness', root),
    metaSpeed: $('#lighting-meta-speed', root),
    mat: $('#lighting-mat', root),
    matDot: $('#lighting-mat-dot', root),
    matLink: $('#lighting-mat-link', root),
    matLabel: $('#lighting-mat-label', root),
    kbHost: $('#lighting-kb', root),
    brightness: $('#lighting-brightness', root),
    brightnessValue: $('#lighting-brightness-value', root),
    speed: $('#lighting-speed', root),
    speedValue: $('#lighting-speed-value', root),
    speedHint: $('#lighting-speed-hint', root),
    hint: $('#lighting-hint', root),
    swatches: $('#lighting-swatches', root),
    colorName: $('#lighting-color-name', root),
    colorHint: $('#lighting-color-hint', root),
  };

  kb = new Keyboard(els.kbHost, { profile: state.profile, label: t('lighting.preview') });
  bindEvents();
}

function bindEvents() {
  els.perkey.addEventListener('click', () => ctxRef.navigate('PerKey'));
  els.effects.addEventListener('click', (e) => {
    const row = e.target.closest('.effect-row');
    if (!row || row.disabled) return;
    selectEffect(Number(row.dataset.ui));
  });
  els.brightness.addEventListener('input', () => {
    draftBrightness = clamp(Number(els.brightness.value), 0, 4);
    paint(current);
    sendBrightnessDebounced(draftBrightness);
  });
  els.speed.addEventListener('input', () => {
    draftSpeed = clamp(Number(els.speed.value), 0, 4);
    paint(current);
    sendSpeedDebounced(draftSpeed);
  });
  els.swatches.addEventListener('click', (e) => {
    const btn = e.target.closest('.swatch');
    if (!btn || btn.disabled) return;
    chooseColor(Number(btn.dataset.color));
  });
}

const sendBrightnessDebounced = debounce(async (value) => {
  try {
    await call('device.setBrightness', { value });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    if (draftBrightness === value) {
      draftBrightness = null;
      if (current) paint(current);
    }
  }
}, 320);

const sendSpeedDebounced = debounce(async (value) => {
  try {
    await call('device.setSpeed', { value });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    if (draftSpeed === value) {
      draftSpeed = null;
      if (current) paint(current);
    }
  }
}, 320);

function ready(state) {
  return !!state.device.page && !!state.device.canWriteLighting;
}

function paint(state) {
  if (!root) return;
  const d = state.device;
  const page = d.page;
  const canEdit = ready(state);
  const custom = !!page?.custom;
  const off = !page || (page.effect === 0 && !custom);
  const light = page ? clamp(draftBrightness ?? page.brightness ?? 0, 0, 4) : 0;
  const speed = page ? clamp(draftSpeed ?? page.speed ?? 0, 0, 4) : 0;
  const color = page ? clamp(draftColor ?? page.color ?? 0, 0, 7) : 0;
  const ui = page ? effectUi({ ...page, color }) : 20;

  // Effects
  $$('.effect-row', els.effects).forEach((row) => {
    const rowUi = Number(row.dataset.ui);
    const sel = rowUi === ui;
    row.classList.toggle('is-selected', sel);
    row.setAttribute('aria-selected', sel ? 'true' : 'false');
    row.disabled = !canEdit || busyEffect;
  });

  // Stage
  const effectName = !page ? t('lighting.notReady')
    : ui === 19 ? t('lighting.effectCustom')
      : ui === 20 ? t('home.effectOff')
        : (state.profile.effects.find((e) => e.ui === page.effect)?.name || `Effect ${page.effect}`);
  els.previewTag.textContent = !page ? '—' : linkLabel(state);
  els.previewTag.classList.toggle('tag--accent', !!page && !off);
  els.metaBrightness.textContent = page ? `${light} / 4` : '—';
  els.metaSpeed.textContent = page ? (custom || off ? '—' : `${speed} / 4`) : '—';
  const dotCls = d.isDemo ? 'dot--warning' : d.connected ? (d.hasDevice ? 'dot--success' : 'dot--warning') : 'dot--danger';
  els.matDot.className = `dot ${dotCls}`;
  els.matLink.textContent = `${state.profile.model} · ${linkLabel(state)}`;
  els.matLabel.textContent = effectName;

  // Controls
  els.brightness.disabled = !canEdit;
  els.brightness.value = String(light);
  setRangeFill(els.brightness);
  els.brightnessValue.textContent = page ? t('home.brightnessValue', { value: light }) : '—';

  const canSpeed = canEdit && !custom && !off;
  els.speed.disabled = !canSpeed;
  els.speed.value = String(speed);
  setRangeFill(els.speed);
  els.speedValue.textContent = page ? (custom || off ? t('common.none') : `${speed} / 4`) : '—';
  if (page && custom) {
    els.speedHint.hidden = false;
    els.speedHint.textContent = t('lighting.speedCustomHint');
  } else if (page && off) {
    els.speedHint.hidden = false;
    els.speedHint.textContent = t('lighting.speedOffHint');
  } else {
    els.speedHint.hidden = true;
    els.speedHint.textContent = '';
  }
  if (!page || !canEdit) {
    els.hint.hidden = false;
    els.hint.textContent = page ? '' : t('lighting.notReady');
  } else {
    els.hint.hidden = true;
    els.hint.textContent = '';
  }

  // Colors
  $$('.swatch', els.swatches).forEach((btn) => {
    const idx = Number(btn.dataset.color);
    btn.classList.toggle('is-selected', idx === color && !!page);
    btn.disabled = !canEdit;
  });
  els.colorName.textContent = page ? colorLabel(color) : '—';
  els.colorHint.textContent = !page ? t('lighting.notReady') : custom ? t('lighting.customReady') : paletteColor(state, color);
  els.colorHint.classList.toggle('ltr', !!page && !custom);

  // Keyboard
  const showColors = custom && Array.isArray(d.rgb);
  kb.setColors(showColors ? d.rgb : null, showColors);
  const previewState = page ? {
    ...state,
    device: { ...d, page: { ...page, brightness: light, speed, color, custom } },
  } : state;
  applyWash(els.mat, previewState);
}

async function selectEffect(ui) {
  if (!current || busyEffect) return;
  busyEffect = true;
  paint(current);
  try {
    await call('device.setEffect', { ui });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyEffect = false;
    if (current) paint(current);
  }
}

async function chooseColor(index) {
  if (!current) return;
  draftColor = index;
  paint(current);
  try {
    await call('device.setColor', { index });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    if (draftColor === index) {
      draftColor = null;
      if (current) paint(current);
    }
  }
}
