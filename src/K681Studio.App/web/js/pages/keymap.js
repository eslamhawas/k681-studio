import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { Keyboard } from '../keyboard.js';
import { $, $$, esc, toast, errorMessage } from '../util.js';

const CATEGORY_KEYS = {
  key: 'keymap.catKey',
  media: 'keymap.catMedia',
  command: 'keymap.catCommand',
  builtin: 'keymap.catBuiltin',
  mouse: 'keymap.catMouse',
  macro: 'keymap.catMacro',
  empty: 'keymap.catEmpty',
};

const LAYER_KEYS = ['keymap.layerDefault', 'keymap.layerFn1', 'keymap.layerFn2', 'keymap.layerTap'];

let root = null;
let current = null;
let els = {};
let kb = null;
let rendered = false;
let catalog = null;
let catalogPromise = null;
let keymap = null;
let layer = 0;
let selectedKey = -1;
let loading = false;
let busy = false;
let loadSeq = 0;

export function mount(outlet, ctx) {
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  kb = null;
  keymap = null;
  loading = false;
  busy = false;
  loadSeq++;
  Promise.resolve(ensureCatalog()).then(() => { if (current) paint(current); }).catch(() => { });
  Promise.resolve(loadLayer(layer)).catch(() => { });
  return { update, destroy, onRefresh };
}

function destroy() {
  kb?.destroy();
  kb = null;
  rendered = false;
  loadSeq++;
  if (root) {
    root.remove();
    root = null;
  }
}

async function onRefresh() {
  await loadLayer(layer);
}

async function ensureCatalog() {
  if (catalog) return catalog;
  if (!catalogPromise) {
    catalogPromise = call('keymap.catalog').then((res) => {
      catalog = res;
      return res;
    }).catch((err) => {
      catalogPromise = null;
      throw err;
    });
  }
  return catalogPromise;
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  paint(state);
}

function keyLabel(state, index) {
  if (index === 90) return 'Knob';
  return (state.profile.keys || []).find((k) => k.index === index)?.label || `Key ${index}`;
}

function render(state) {
  rendered = true;
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="keymap.title">${esc(t('keymap.title'))}</h1>
        <p class="page-sub" data-i18n="keymap.subtitle">${esc(t('keymap.subtitle'))}</p>
      </div>
    </div>
    <div id="km-notice"></div>
    <div class="keymap-grid">
      <section class="panel keyboard-panel">
        <div class="panel-head">
          <div>
            <div class="panel-title" data-i18n="keymap.keyboard">${esc(t('keymap.keyboard'))}</div>
            <div class="selected-key-line" id="km-selected-line"></div>
          </div>
          <div class="segmented layer-tabs" id="km-layers" role="tablist" aria-label="${esc(t('keymap.layer'))}">
            ${[0, 1, 2, 3].map((i) => `<button type="button" class="segmented-btn" role="tab" data-layer="${i}" data-i18n="${LAYER_KEYS[i]}">${esc(t(LAYER_KEYS[i]))}</button>`).join('')}
          </div>
        </div>
        <div class="keyboard-scroll" id="km-kb-host"></div>
        <p class="hint" style="text-align:center;" data-i18n="keymap.paintHint">${esc(t('keymap.paintHint'))}</p>
      </section>

      <aside class="keymap-side">
        <section class="panel">
          <div class="panel-title" style="margin-bottom: 12px;" data-i18n="keymap.selectKey">${esc(t('keymap.selectKey'))}</div>
          <div class="binding-current">
            <div class="binding-current-value" id="km-key-name" dir="auto">—</div>
            <div class="binding-current-key" id="km-current" dir="auto"></div>
          </div>
          <div class="hint" id="km-layer-hint" style="margin-top: 10px;"></div>
        </section>

        <section class="panel">
          <div class="panel-title" style="margin-bottom: 12px;" data-i18n="keymap.assign">${esc(t('keymap.assign'))}</div>
          <div class="keymap-form">
            <div class="field">
              <label class="field-label" for="km-category" data-i18n="keymap.category">${esc(t('keymap.category'))}</label>
              <div class="select-wrap"><select class="select" id="km-category"></select>${icon('chevronDown', 'select-chevron')}</div>
            </div>
            <div class="field">
              <label class="field-label" for="km-action" data-i18n="keymap.action">${esc(t('keymap.action'))}</label>
              <div class="select-wrap"><select class="select" id="km-action"></select>${icon('chevronDown', 'select-chevron')}</div>
            </div>
            <button type="button" class="btn btn--primary btn--block" id="km-assign">${icon('check')}<span data-i18n="keymap.assign">${esc(t('keymap.assign'))}</span></button>
            <button type="button" class="btn btn--secondary btn--block" id="km-clear">${icon('x')}<span data-i18n="keymap.clear">${esc(t('keymap.clear'))}</span></button>
          </div>
        </section>
      </aside>
    </div>
  `;

  els = {
    notice: $('#km-notice', root),
    layers: $('#km-layers', root),
    selectedLine: $('#km-selected-line', root),
    kbHost: $('#km-kb-host', root),
    keyName: $('#km-key-name', root),
    currentBinding: $('#km-current', root),
    layerHint: $('#km-layer-hint', root),
    category: $('#km-category', root),
    action: $('#km-action', root),
    assign: $('#km-assign', root),
    clear: $('#km-clear', root),
  };

  kb = new Keyboard(els.kbHost, {
    profile: state.profile,
    interactive: true,
    label: t('keymap.keyboard'),
    onKeyDown: (index) => selectKey(index),
    onKnob: (index) => selectKey(index),
  });

  bindEvents();
  populateCategories();
  if (keymap) applyKeymapToKeyboard();
  if (selectedKey >= 0) kb.setSelected(selectedKey);
}

function bindEvents() {
  els.layers.addEventListener('click', (e) => {
    const btn = e.target.closest('[data-layer]');
    if (!btn) return;
    const next = Number(btn.dataset.layer);
    if (next === layer && keymap) return;
    layer = next;
    selectedKey = selectedKey;
    loadLayer(layer);
  });
  els.category.addEventListener('change', populateActions);
  els.action.addEventListener('change', () => updateAssignControls());
  els.assign.addEventListener('click', () => assignSelected(false));
  els.clear.addEventListener('click', () => assignSelected(true));
}

function populateCategories() {
  if (!els.category) return;
  const cats = catalog?.categories || [];
  const previous = els.category.value || 'key';
  els.category.innerHTML = cats.map((c) => `<option value="${esc(c.kind)}">${esc(t(CATEGORY_KEYS[c.kind] || c.kind))}</option>`).join('');
  if (cats.some((c) => c.kind === previous)) els.category.value = previous;
  populateActions();
}

function populateActions() {
  if (!els.action) return;
  const kind = els.category.value;
  const category = (catalog?.categories || []).find((c) => c.kind === kind);
  const options = category?.options || [];
  els.action.innerHTML = options.map((o) => `<option value="${esc(o.value)}" dir="auto">${esc(o.label)}</option>`).join('');
  updateAssignControls();
}

function selectKey(index) {
  selectedKey = index;
  kb.setSelected(index);
  updateSelectedPanel();
  updateAssignControls();
}

function applyKeymapToKeyboard() {
  if (!kb) return;
  if (keymap && keymap.available) {
    kb.setBindings(keymap.labels || {});
  } else {
    kb.setBindings({});
  }
}

function layerName(i) {
  return t(LAYER_KEYS[i] || 'keymap.layerDefault');
}

function updateSelectedPanel() {
  if (!els.keyName || !current) return;
  if (selectedKey < 0) {
    els.keyName.textContent = '—';
    els.currentBinding.textContent = '';
    els.selectedLine.textContent = t('keymap.selectKey');
    return;
  }
  const name = keyLabel(current, selectedKey);
  els.keyName.textContent = name;
  els.selectedLine.textContent = `${name} · slot ${selectedKey}`;
  const binding = keymap?.bindings ? keymap.bindings[selectedKey] : null;
  els.currentBinding.textContent = binding ? t('keymap.current', { name: binding }) : t('keymap.current', { name: '—' });
  els.currentBinding.dir = 'auto';
}

function updateAssignControls() {
  const canAssign = !!keymap?.canAssign && !loading && !busy;
  els.assign.disabled = !canAssign || selectedKey < 0;
  els.clear.disabled = !canAssign || selectedKey < 0;
  els.category.disabled = busy;
  els.action.disabled = busy;
  $$('.segmented-btn', els.layers).forEach((btn) => {
    const active = Number(btn.dataset.layer) === layer;
    btn.classList.toggle('is-active', active);
    btn.setAttribute('aria-selected', active ? 'true' : 'false');
  });
  if (els.layerHint) els.layerHint.textContent = `${t('keymap.layer')}: ${layerName(layer)}`;
}

function noticeFor(state) {
  if (loading && !keymap) return { kind: 'info', icon: 'refresh', text: t('keymap.loading') };
  if (!keymap) return null;
  if (keymap.reason) {
    switch (keymap.reason) {
      case 'bluetooth-unsupported': return { kind: 'warning', icon: 'alert', text: t('keymap.bluetoothNotice') };
      case 'layer-usb-only': return { kind: 'warning', icon: 'alert', text: t('keymap.layerUsbNotice') };
      case 'no-device': return null;
      default:
        if (keymap.reason.startsWith('read-failed:')) {
          return { kind: 'error', icon: 'error', text: keymap.reason.slice('read-failed:'.length) };
        }
        return { kind: 'warning', icon: 'alert', text: keymap.reason };
    }
  }
  if (keymap.available && !keymap.canAssign && !loading) {
    return { kind: 'warning', icon: 'info', text: t('keymap.readOnlyNotice') };
  }
  return null;
}

function paint(state) {
  if (!root) return;
  // Local notice
  const notice = noticeFor(state);
  const sig = notice ? JSON.stringify(notice) : '';
  if (els.notice.dataset.sig !== sig) {
    els.notice.dataset.sig = sig;
    els.notice.innerHTML = notice
      ? `<div class="notice notice--${notice.kind}" role="status">${icon(notice.icon, 'notice-icon')}<div class="notice-body">${esc(notice.text)}</div></div>`
      : '';
  }
  // Keep category in sync if catalog arrived after first paint
  if (catalog && els.category && els.category.options.length === 0) populateCategories();
  updateSelectedPanel();
  updateAssignControls();

  const ready = !!state.device.canWriteLighting || state.device.isDemo;
  els.layers.querySelectorAll('.segmented-btn').forEach((btn) => {
    btn.disabled = busy;
  });
}

async function loadLayer(nextLayer) {
  const seq = ++loadSeq;
  layer = nextLayer;
  loading = true;
  keymap = null;
  if (current) paint(current);
  if (els.layers) updateAssignControls();
  try {
    const res = await call('keymap.load', { layer });
    if (seq !== loadSeq) return;
    keymap = res;
  } catch (err) {
    if (seq !== loadSeq) return;
    keymap = { layer, available: false, canAssign: false, reason: 'read-failed:' + errorMessage(err), labels: {}, bindings: {} };
  } finally {
    if (seq === loadSeq) {
      loading = false;
      if (els.layers) {
        applyKeymapToKeyboard();
        if (selectedKey >= 0) kb.setSelected(selectedKey);
        if (current) {
          paint(current);
          // Force notice refresh after loading in case signature stayed same
          els.notice.dataset.sig = '';
          const n = noticeFor(current);
          if (n) {
            els.notice.dataset.sig = JSON.stringify(n);
            els.notice.innerHTML = `<div class="notice notice--${n.kind}" role="status">${icon(n.icon, 'notice-icon')}<div class="notice-body">${esc(n.text)}</div></div>`;
          }
        }
      }
    }
  }
}

async function assignSelected(clear) {
  if (!current || busy || !keymap?.canAssign || selectedKey < 0) return;
  const kind = clear ? 'empty' : els.category.value;
  const value = clear ? 0 : Number(els.action.value || 0);
  busy = true;
  updateAssignControls();
  try {
    const res = await call('keymap.assign', {
      layer,
      keyIndex: selectedKey,
      action: { kind, value },
    });
    keymap = res;
    applyKeymapToKeyboard();
    if (selectedKey >= 0) kb.setSelected(selectedKey);
    toast(clear ? t('keymap.cleared') : t('keymap.assigned'), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busy = false;
    if (current) paint(current);
  }
}
