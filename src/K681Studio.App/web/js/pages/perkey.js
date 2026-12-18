import { call } from '../bridge.js';
import { t, colorLabel } from '../i18n.js';
import { icon } from '../icons.js';
import { Keyboard } from '../keyboard.js';
import {
  $, $$, esc, toast, errorMessage, rgbToHex, hexToRgb, rgbToHsv, hsvToRgb, clamp,
} from '../util.js';

let root = null;
let current = null;
let els = {};
let kb = null;
let rendered = false;

// Module-level drafts survive shell rebuilds (e.g. switching language).
let colors = null;
let undoStack = [];
let redoStack = [];
let dirty = false;
let initialized = false;
let lastDeviceRgb = null;
let selectedKey = -1;
let selectedRgb = [255, 59, 48];
let hsv = { h: 0, s: 1, v: 1 };
let strokeActive = false;
let busyWrite = false;

const MAX_HISTORY = 40;

export function mount(outlet, ctx) {
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  kb = null;
  strokeActive = false;
  busyWrite = false;
  initialized = false;
  window.addEventListener('pointerup', endStroke);
  window.addEventListener('pointercancel', endStroke);
  window.addEventListener('blur', endStroke);
  Promise.resolve(call('app.refresh', { loadRgb: true })).catch(() => {});
  return { update, destroy, onRefresh };
}

function destroy() {
  window.removeEventListener('pointerup', endStroke);
  window.removeEventListener('pointercancel', endStroke);
  window.removeEventListener('blur', endStroke);
  kb?.destroy();
  kb = null;
  rendered = false;
  if (root) {
    root.remove();
    root = null;
  }
}

function endStroke() {
  strokeActive = false;
}

async function onRefresh() {
  if (current) paint(current);
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  const slots = Math.max(1, state.profile.rgbSlots || 126);
  const rgb = state.device.rgb;

  if (colors && colors.length !== slots) {
    colors = Array.from({ length: slots }, (_, i) => colors[i] ? [...colors[i]] : [0, 0, 0]);
  }
  if (!colors) {
    colors = Array.from({ length: slots }, () => [0, 0, 0]);
  }

  if (Array.isArray(rgb) && rgb !== lastDeviceRgb) {
    if (!initialized || !dirty) {
      adoptDeviceRgb(rgb, slots);
    }
    lastDeviceRgb = rgb;
  }
  initialized = true;
  paint(state);
}

function adoptDeviceRgb(rgb, slots) {
  colors = Array.from({ length: slots }, (_, i) => {
    const c = rgb[i];
    return c ? [clamp(c[0], 0, 255), clamp(c[1], 0, 255), clamp(c[2], 0, 255)] : [0, 0, 0];
  });
  undoStack = [];
  redoStack = [];
  dirty = false;
}

function render(state) {
  rendered = true;
  const palette = (state.profile.colors || []).filter((c) => c.index <= 6);
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="perkey.title">${esc(t('perkey.title'))}</h1>
        <p class="page-sub" data-i18n="perkey.subtitle">${esc(t('perkey.subtitle'))}</p>
      </div>
    </div>
    <div id="perkey-notice"></div>
    <div class="perkey-grid">
      <section class="panel keyboard-panel">
        <div class="panel-head">
          <div>
            <div class="panel-title" data-i18n="perkey.keyboard">${esc(t('perkey.keyboard'))}</div>
            <div class="selected-key-line" id="pk-selected"></div>
          </div>
          <div class="panel-actions">
            <button type="button" class="btn btn--secondary btn--sm" id="pk-undo">${icon('undo', 'icon')}<span data-i18n="common.undo">${esc(t('common.undo'))}</span></button>
            <button type="button" class="btn btn--secondary btn--sm" id="pk-redo"><span data-i18n="common.redo">${esc(t('common.redo'))}</span>${icon('redo', 'icon')}</button>
          </div>
        </div>
        <div class="keyboard-scroll" id="pk-kb-host"></div>
        <p class="hint" style="text-align:center;" data-i18n="perkey.paintHint">${esc(t('perkey.paintHint'))}</p>
      </section>

      <aside class="perkey-side">
        <section class="panel">
          <div class="panel-head">
            <div class="panel-title" data-i18n="common.color">${esc(t('common.color'))}</div>
            <span class="field-value" id="pk-color-label"></span>
          </div>
          <div class="stack-sm">
            <div class="swatch-grid" id="pk-swatches" role="group" aria-label="${esc(t('perkey.palette'))}">
              ${palette.map((c) => `<button type="button" class="swatch" data-index="${c.index}" style="--swatch: ${esc(c.hex)}" title="${esc(colorLabel(c.index))}" aria-label="${esc(colorLabel(c.index))}"></button>`).join('')}
            </div>
            <div class="color-preview-row">
              <div class="color-preview-chip" id="pk-chip" aria-hidden="true"></div>
              <div class="hex-row grow">
                <span class="faint" data-i18n="perkey.hex">${esc(t('perkey.hex'))}</span>
                <input class="input ltr" id="pk-hex" type="text" maxlength="7" spellcheck="false" autocomplete="off" aria-label="Hex" />
              </div>
            </div>
            <div class="sv-area" id="pk-sv" tabindex="0" role="slider" aria-label="${esc(t('perkey.palette'))}" aria-valuemin="0" aria-valuemax="100">
              <div class="sv-thumb" id="pk-sv-thumb"></div>
            </div>
            <input class="hue-range" id="pk-hue" type="range" min="0" max="360" step="1" aria-label="${esc(t('perkey.hue'))}" />
          </div>
        </section>

        <section class="panel">
          <div class="perkey-actions">
            <button type="button" class="btn btn--primary" id="pk-apply">${icon('upload')}<span id="pk-apply-label">${esc(t('perkey.apply'))}</span></button>
            <button type="button" class="btn btn--secondary" id="pk-clear">${icon('trash')}<span data-i18n="perkey.clear">${esc(t('perkey.clear'))}</span></button>
          </div>
          <p class="hint" id="pk-status" style="margin-top:12px;"></p>
          <p class="hint" style="margin-top:8px;" data-i18n="perkey.hintCustom">${esc(t('perkey.hintCustom'))}</p>
        </section>
      </aside>
    </div>
  `;

  els = {
    notice: $('#perkey-notice', root),
    selected: $('#pk-selected', root),
    kbHost: $('#pk-kb-host', root),
    undo: $('#pk-undo', root),
    redo: $('#pk-redo', root),
    swatches: $('#pk-swatches', root),
    colorLabel: $('#pk-color-label', root),
    chip: $('#pk-chip', root),
    hex: $('#pk-hex', root),
    sv: $('#pk-sv', root),
    svThumb: $('#pk-sv-thumb', root),
    hue: $('#pk-hue', root),
    apply: $('#pk-apply', root),
    applyLabel: $('#pk-apply-label', root),
    clear: $('#pk-clear', root),
    status: $('#pk-status', root),
  };

  kb = new Keyboard(els.kbHost, {
    profile: state.profile,
    interactive: true,
    label: t('perkey.keyboard'),
    onKeyDown: onKeyDown,
    onKeyEnter: onKeyEnter,
    onKnob: onKnob,
  });

  bindEvents();
}

function bindEvents() {
  els.undo.addEventListener('click', undo);
  els.redo.addEventListener('click', redo);
  els.apply.addEventListener('click', send);
  els.clear.addEventListener('click', clearAll);
  els.swatches.addEventListener('click', (e) => {
    const btn = e.target.closest('.swatch');
    if (!btn) return;
    const color = (current?.profile.colors || []).find((c) => c.index === Number(btn.dataset.index));
    if (!color) return;
    const rgb = hexToRgb(color.hex);
    if (!rgb) return;
    setSelectedRgb(rgb);
  });
  els.hex.addEventListener('change', commitHex);
  els.hex.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') { e.preventDefault(); commitHex(); els.hex.blur(); }
  });
  els.hue.addEventListener('input', () => {
    hsv = { ...hsv, h: clamp(Number(els.hue.value), 0, 360) };
    setSelectedRgb(hsvToRgb(hsv.h, hsv.s, hsv.v));
  });
  els.sv.addEventListener('pointerdown', onSvPointerDown);
  els.sv.addEventListener('pointermove', onSvPointerMove);
  els.sv.addEventListener('pointerup', onSvPointerUp);
  els.sv.addEventListener('pointercancel', onSvPointerUp);
  els.sv.addEventListener('keydown', onSvKeyDown);
}

let svDragging = false;
let svPointerId = null;

function onSvPointerDown(e) {
  svDragging = true;
  svPointerId = e.pointerId;
  try { els.sv.setPointerCapture(e.pointerId); } catch { }
  updateSvFromEvent(e);
  e.preventDefault();
}

function onSvPointerMove(e) {
  if (!svDragging || e.pointerId !== svPointerId) return;
  updateSvFromEvent(e);
}

function onSvPointerUp(e) {
  if (e.pointerId !== svPointerId) return;
  svDragging = false;
  svPointerId = null;
}

function onSvKeyDown(e) {
  const step = e.shiftKey ? 0.1 : 0.04;
  let handled = true;
  if (e.key === 'ArrowLeft') hsv = { ...hsv, s: clamp(hsv.s - step, 0, 1) };
  else if (e.key === 'ArrowRight') hsv = { ...hsv, s: clamp(hsv.s + step, 0, 1) };
  else if (e.key === 'ArrowUp') hsv = { ...hsv, v: clamp(hsv.v + step, 0, 1) };
  else if (e.key === 'ArrowDown') hsv = { ...hsv, v: clamp(hsv.v - step, 0, 1) };
  else handled = false;
  if (handled) {
    e.preventDefault();
    setSelectedRgb(hsvToRgb(hsv.h, hsv.s, hsv.v));
  }
}

function updateSvFromEvent(e) {
  const rect = els.sv.getBoundingClientRect();
  const s = clamp((e.clientX - rect.left) / rect.width, 0, 1);
  const v = clamp(1 - (e.clientY - rect.top) / rect.height, 0, 1);
  hsv = { ...hsv, s, v };
  setSelectedRgb(hsvToRgb(hsv.h, hsv.s, hsv.v));
}

function commitHex() {
  const parsed = hexToRgb(els.hex.value);
  if (!parsed) {
    toast(t('perkey.invalidHex'), 'warning');
    els.hex.value = rgbToHex(selectedRgb);
    return;
  }
  setSelectedRgb(parsed);
}

function setSelectedRgb(rgb) {
  selectedRgb = [clamp(rgb[0], 0, 255), clamp(rgb[1], 0, 255), clamp(rgb[2], 0, 255)];
  const [h, s, v] = rgbToHsv(selectedRgb);
  hsv = { h, s, v };
  updatePickerUi();
}

function updatePickerUi() {
  if (!els.chip) return;
  const hex = rgbToHex(selectedRgb);
  els.chip.style.background = hex;
  els.colorLabel.textContent = hex;
  if (document.activeElement !== els.hex) els.hex.value = hex;
  els.sv.style.setProperty('--hue', String(Math.round(hsv.h)));
  els.svThumb.style.left = `${hsv.s * 100}%`;
  els.svThumb.style.top = `${(1 - hsv.v) * 100}%`;
  els.sv.setAttribute('aria-valuenow', String(Math.round(hsv.s * 100)));
  els.hue.value = String(Math.round(hsv.h));
  $$('.swatch', els.swatches).forEach((btn) => {
    const color = (current?.profile.colors || []).find((c) => c.index === Number(btn.dataset.index));
    const selected = color && color.hex.toUpperCase() === hex.toUpperCase();
    btn.classList.toggle('is-selected', !!selected);
  });
}

function keyLabel(index) {
  return (current?.profile.keys || []).find((k) => k.index === index)?.label || (index === 90 ? 'Knob' : `Key ${index}`);
}

function updateSelectedLine() {
  els.selected.textContent = selectedKey >= 0
    ? t('perkey.keySlot', { key: keyLabel(selectedKey), slot: selectedKey })
    : t('perkey.noKey');
}

function updateHistoryButtons() {
  els.undo.disabled = undoStack.length === 0;
  els.redo.disabled = redoStack.length === 0;
}

function pushUndo() {
  undoStack.push(colors.map((c) => [...c]));
  if (undoStack.length > MAX_HISTORY) undoStack.shift();
  redoStack = [];
}

function paintKey(index) {
  if (!colors || index < 0 || index >= colors.length) return;
  colors[index] = [...selectedRgb];
  dirty = true;
  kb.setLedColors(colors, 1);
  updateSelectedLine();
  updateHistoryButtons();
}

function onKeyDown(index, key, e) {
  selectedKey = index;
  if (key && key.w === 0) {
    kb.setSelected(index);
    updateSelectedLine();
    return;
  }
  pushUndo();
  paintKey(index);
  kb.setSelected(index);
  if (e && e.detail !== 0) strokeActive = true;
  else strokeActive = false;
}

function onKeyEnter(index, key, e) {
  if (!strokeActive) return;
  if (key && key.w === 0) return;
  selectedKey = index;
  paintKey(index);
  kb.setSelected(index);
}

function onKnob(index) {
  selectedKey = 90;
  kb.setSelected(90);
  updateSelectedLine();
}

function undo() {
  if (!undoStack.length) return;
  redoStack.push(colors.map((c) => [...c]));
  colors = undoStack.pop();
  dirty = true;
  kb.setLedColors(colors, 1);
  updateHistoryButtons();
}

function redo() {
  if (!redoStack.length) return;
  undoStack.push(colors.map((c) => [...c]));
  colors = redoStack.pop();
  dirty = true;
  kb.setLedColors(colors, 1);
  updateHistoryButtons();
}

async function send() {
  if (!current || busyWrite || !current.device.canWrite) return;
  busyWrite = true;
  paint(current);
  try {
    await call('perkey.write', { colors: colors.map((c) => [c[0], c[1], c[2]]) });
    dirty = false;
    toast(t('perkey.sent'), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyWrite = false;
    if (current) paint(current);
  }
}

async function clearAll() {
  if (!current) return;
  pushUndo();
  colors = coloursZero();
  dirty = true;
  kb.setLedColors(colors, 1);
  updateHistoryButtons();
  if (current.device.canWrite) {
    try {
      await call('perkey.write', { colors: colors.map(() => [0, 0, 0]) });
      dirty = false;
      toast(t('perkey.cleared'), 'success');
    } catch (err) {
      toast(errorMessage(err), 'error');
    }
  } else {
    toast(t('perkey.cleared'), 'success');
  }
  if (current) paint(current);
}

function coloursZero() {
  const slots = Math.max(1, current?.profile.rgbSlots || 126);
  return Array.from({ length: slots }, () => [0, 0, 0]);
}

function paint(state) {
  if (!root) return;
  const d = state.device;
  const canWrite = !!d.canWrite;
  const slots = Math.max(1, state.profile.rgbSlots || 126);
  if (!colors || colors.length !== slots) colors = Array.from({ length: slots }, (_, i) => colors?.[i] ? [...colors[i]] : [0, 0, 0]);

  // Local USB notice
  if (!d.isDemo && d.connected && !canWrite) {
    els.notice.innerHTML = `<div class="notice notice--warning" role="status">${icon('usb', 'notice-icon')}<div class="notice-body">${esc(t('perkey.needUsbNotice'))}</div></div>`;
  } else {
    els.notice.innerHTML = '';
  }

  kb.setLedColors(colors, 1);
  if (selectedKey >= 0) kb.setSelected(selectedKey);
  updateSelectedLine();
  updateHistoryButtons();
  updatePickerUi();

  els.apply.disabled = !canWrite || busyWrite;
  els.applyLabel.textContent = busyWrite ? t('perkey.writing') : t('perkey.apply');
  els.clear.disabled = busyWrite;

  let status;
  if (d.isDemo) status = t('perkey.demo');
  else if (!d.connected) status = t('keymap.notConnected');
  else if (d.bluetooth) status = t('perkey.bluetooth');
  else if (d.wireless) status = t('perkey.wireless');
  else status = t('perkey.ready');
  els.status.textContent = status;
}
