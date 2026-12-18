import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { $, esc, toast, confirmDialog, errorMessage, clamp } from '../util.js';

let root = null;
let ctxRef = null;
let current = null;
let els = {};
let rendered = false;

// Module-level draft survives remounts (e.g. language switch).
let macros = null;
let available = false;
let selected = -1;
let dirty = false;
let loading = false;
let busy = false;
let loadError = '';
let statusMessage = '';
let keyOptions = null;
let keyOptionsPromise = null;
let loadSeq = 0;

const FALLBACK_KEYS = 'A B C D E F G H I J K L M N O P Q R S T U V W X Y Z'.split(' ').map((label, i) => ({ label, value: 4 + i }));

export function mount(outlet, ctx) {
  ctxRef = ctx;
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  statusMessage = '';
  loadSeq++;
  Promise.resolve(ensureKeyOptions()).then(() => { if (current) populateKeySelect(); }).catch(() => { });
  Promise.resolve(loadMacros(dirty && macros !== null)).catch(() => { });
  return { update, destroy, onRefresh };
}

function destroy() {
  rendered = false;
  loadSeq++;
  if (root) {
    root.remove();
    root = null;
  }
}

async function onRefresh() {
  await loadMacros(false);
}

function ensureKeyOptions() {
  if (keyOptions) return Promise.resolve(keyOptions);
  if (!keyOptionsPromise) {
    keyOptionsPromise = call('keymap.catalog').then((res) => {
      const cat = (res?.categories || []).find((c) => c.kind === 'key');
      keyOptions = cat?.options?.length ? cat.options : FALLBACK_KEYS;
      return keyOptions;
    }).catch(() => {
      keyOptions = FALLBACK_KEYS;
      return keyOptions;
    });
  }
  return keyOptionsPromise;
}

function normalizeMacro(m) {
  return {
    name: m.name || '',
    steps: (m.steps || []).map((s) => ({
      kind: Number(s.kind) || 0,
      delayMs: clamp(Number(s.delayMs) || 0, 0, 5000),
      press: s.press !== false,
      usage: Number(s.usage) || 0,
      keyName: s.keyName || keyNameFor(s.usage),
      kindName: s.kindName || '',
    })),
  };
}

function keyNameFor(usage) {
  const found = (keyOptions || FALLBACK_KEYS).find((o) => Number(o.value) === Number(usage));
  return found?.label || `Key 0x${Number(usage).toString(16).toUpperCase()}`;
}

function serializeMacros() {
  return (macros || []).map((m) => ({
    name: m.name || '',
    steps: m.steps.map((s) => ({
      kind: s.kind,
      delayMs: s.delayMs,
      press: s.press,
      usage: s.usage,
    })),
  }));
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  paint(state);
}

function usbReady(state) {
  const d = state.device;
  return !!d.isDemo || (!!d.connected && !!d.wired && !!d.hasDevice);
}

function render(state) {
  rendered = true;
  if (!macros) macros = [];
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="macros.title">${esc(t('macros.title'))}</h1>
        <p class="page-sub" data-i18n="macros.subtitle">${esc(t('macros.subtitle'))}</p>
      </div>
    </div>
    <div id="mac-notice"></div>
    <div class="macros-grid">
      <section class="panel profile-list-panel" aria-label="${esc(t('macros.list'))}">
        <div class="panel-head" style="padding: 2px 4px 0; margin-bottom: 2px;">
          <div class="panel-title" data-i18n="macros.list">${esc(t('macros.list'))}</div>
          <button type="button" class="btn-icon" id="mac-reload" data-i18n-title="macros.refresh" title="${esc(t('macros.refresh'))}" aria-label="${esc(t('macros.refresh'))}">${icon('refresh')}</button>
        </div>
        <div class="macro-list" id="mac-list" role="listbox" aria-label="${esc(t('macros.list'))}"></div>
        <div class="profile-list-footer">
          <button type="button" class="btn btn--primary btn--sm" id="mac-new">${icon('plus')}<span data-i18n="macros.new">${esc(t('macros.new'))}</span></button>
          <button type="button" class="btn btn--secondary btn--sm" id="mac-delete">${icon('trash')}<span data-i18n="macros.delete">${esc(t('macros.delete'))}</span></button>
        </div>
      </section>

      <section class="panel macro-editor" aria-label="${esc(t('macros.editor'))}">
        <div class="panel-head" style="margin-bottom: 0;">
          <div class="panel-title" data-i18n="macros.editor">${esc(t('macros.editor'))}</div>
          <span class="faint" style="font-size: var(--fs-11);" id="mac-slot-info"></span>
        </div>

        <div class="field">
          <label class="field-label" for="mac-name" data-i18n="macros.name">${esc(t('macros.name'))}</label>
          <input class="input" type="text" id="mac-name" maxlength="30" autocomplete="off" />
        </div>

        <div class="field">
          <div class="field-head">
            <span class="field-label" data-i18n="macros.steps">${esc(t('macros.steps'))}</span>
            <span class="faint num" style="font-size: var(--fs-11);" id="mac-step-count"></span>
          </div>
          <div class="steps-list" id="mac-steps"></div>
        </div>

        <div class="step-add">
          <div class="field">
            <label class="field-label" for="mac-key" data-i18n="macros.key">${esc(t('macros.key'))}</label>
            <div class="select-wrap"><select class="select" id="mac-key"></select>${icon('chevronDown', 'select-chevron')}</div>
          </div>
          <div class="field">
            <label class="field-label" for="mac-delay" data-i18n="macros.delay">${esc(t('macros.delay'))}</label>
            <input class="input ltr" type="number" id="mac-delay" min="0" max="5000" step="10" value="0" />
          </div>
          <div class="field">
            <span class="field-label">&nbsp;</span>
            <label class="switch" style="min-height: 34px;">
              <input type="checkbox" id="mac-press" checked />
              <span class="switch-ui"></span>
              <span class="switch-label" id="mac-press-label">${esc(t('macros.press'))}</span>
            </label>
          </div>
          <button type="button" class="btn btn--secondary" id="mac-add-step" style="min-height: 34px;">${icon('plus')}<span data-i18n="macros.addStep">${esc(t('macros.addStep'))}</span></button>
        </div>

        <div class="macro-footer">
          <div class="row" style="gap: 10px;">
            <button type="button" class="btn btn--primary" id="mac-save">${icon('check')}<span data-i18n="macros.save">${esc(t('macros.save'))}</span></button>
            <span class="faint" id="mac-status" role="status"></span>
          </div>
        </div>
        <p class="hint" data-i18n="macros.note">${esc(t('macros.note'))}</p>
      </section>
    </div>
  `;

  els = {
    notice: $('#mac-notice', root),
    reload: $('#mac-reload', root),
    list: $('#mac-list', root),
    newBtn: $('#mac-new', root),
    deleteBtn: $('#mac-delete', root),
    slotInfo: $('#mac-slot-info', root),
    name: $('#mac-name', root),
    steps: $('#mac-steps', root),
    stepCount: $('#mac-step-count', root),
    key: $('#mac-key', root),
    delay: $('#mac-delay', root),
    press: $('#mac-press', root),
    pressLabel: $('#mac-press-label', root),
    addStep: $('#mac-add-step', root),
    save: $('#mac-save', root),
    status: $('#mac-status', root),
  };

  bindEvents();
  populateKeySelect();
  paintAll();
}

function bindEvents() {
  els.reload.addEventListener('click', () => { if (!busy && !loading) loadMacros(false); });
  els.list.addEventListener('click', (e) => {
    const row = e.target.closest('[data-macro-index]');
    if (!row) return;
    selectMacro(Number(row.dataset.macroIndex));
  });
  els.newBtn.addEventListener('click', newMacro);
  els.deleteBtn.addEventListener('click', deleteMacro);
  els.name.addEventListener('input', () => {
    if (!macros || selected < 0 || selected >= macros.length) return;
    macros[selected].name = els.name.value;
    dirty = true;
    paintList();
  });
  els.steps.addEventListener('click', (e) => {
    const btn = e.target.closest('[data-remove-step]');
    if (!btn) return;
    removeStep(Number(btn.dataset.removeStep));
  });
  els.press.addEventListener('change', () => {
    els.pressLabel.textContent = els.press.checked ? t('macros.press') : t('macros.release');
  });
  els.addStep.addEventListener('click', addStep);
  els.save.addEventListener('click', saveMacros);
}

function populateKeySelect() {
  if (!els.key) return;
  const options = keyOptions || FALLBACK_KEYS;
  const previous = els.key.value || '4';
  els.key.innerHTML = options.map((o) => `<option value="${esc(o.value)}" dir="auto">${esc(o.label)}</option>`).join('');
  if (options.some((o) => String(o.value) === previous)) els.key.value = previous;
  else {
    const a = options.find((o) => Number(o.value) === 0x04);
    if (a) els.key.value = String(a.value);
  }
}

function canEdit(state = current) {
  return !!state && usbReady(state) && available && !loading && !busy;
}

function paint(state) {
  if (!root) return;
  // Notice
  const ready = usbReady(state);
  let notice = null;
  if (!ready) notice = { kind: 'warning', icon: 'usb', text: t('macros.needUsb') };
  else if (loadError) notice = { kind: 'error', icon: 'error', text: loadError };
  const sig = notice ? JSON.stringify(notice) : '';
  if (els.notice.dataset.sig !== sig) {
    els.notice.dataset.sig = sig;
    els.notice.innerHTML = notice
      ? `<div class="notice notice--${notice.kind}" role="status">${icon(notice.icon, 'notice-icon')}<div class="notice-body">${esc(notice.text)}</div></div>`
      : '';
  }
  paintControls(state);
  paintStatus();
}

function paintAll() {
  paintList();
  paintEditor();
}

function paintControls(state = current) {
  if (!els.list) return;
  const edit = canEdit(state);
  const hasSelection = selected >= 0 && !!macros && selected < macros.length;
  els.newBtn.disabled = !edit;
  els.deleteBtn.disabled = !edit || !hasSelection;
  els.name.disabled = !edit || !hasSelection;
  els.key.disabled = !edit || !hasSelection;
  els.delay.disabled = !edit || !hasSelection;
  els.press.disabled = !edit || !hasSelection;
  els.addStep.disabled = !edit || !hasSelection;
  els.save.disabled = !edit || !hasSelection;
  els.reload.disabled = busy || loading;
  els.reload.classList.toggle('is-spinning', loading);
  const options = keyOptions || FALLBACK_KEYS;
  els.addStep.disabled = els.addStep.disabled || options.length === 0;
}

function paintStatus() {
  if (!els.status) return;
  els.status.textContent = statusMessage;
}

function paintList() {
  if (!els.list) return;
  const list = macros || [];
  if (selected >= list.length) selected = list.length ? 0 : -1;
  if (!list.length) {
    els.list.innerHTML = `<div class="empty">
      <div class="empty-icon">${icon('macro')}</div>
      <div class="empty-title">${esc(t('macros.emptyTitle'))}</div>
      <div class="empty-text">${esc(t('macros.emptyText'))}</div>
    </div>`;
    return;
  }
  els.list.innerHTML = list.map((m, i) => {
    const name = m.name?.trim() ? m.name : `Macro ${i + 1}`;
    return `<button type="button" class="list-row ${i === selected ? 'is-selected' : ''}" role="option" aria-selected="${i === selected ? 'true' : 'false'}" data-macro-index="${i}">
      <span class="list-row-main">
        <span class="list-row-title" dir="auto">${esc(name)}</span>
        <span class="list-row-sub" style="display:block;">${esc(t('macros.stepsCount', { n: m.steps.length }))}</span>
      </span>
    </button>`;
  }).join('');
}

function stepKindLabel(s) {
  if (s.kind === 0) return s.press ? t('macros.press') : t('macros.release');
  return s.kindName || `Type ${s.kind}`;
}

function paintEditor() {
  if (!els.name) return;
  const list = macros || [];
  const has = selected >= 0 && selected < list.length;
  const m = has ? list[selected] : null;
  if (document.activeElement !== els.name) els.name.value = m ? m.name : '';
  els.name.disabled = !canEdit() || !has;
  els.slotInfo.textContent = m ? t('macros.stored') : '';
  els.stepCount.textContent = m ? t('macros.stepsCount', { n: m.steps.length }) : '';
  if (els.status) els.status.textContent = statusMessage;

  if (!m) {
    els.steps.innerHTML = `<div class="empty" style="padding: 20px 12px;">
      <div class="empty-text">${esc(t('macros.selectMacro'))}</div>
    </div>`;
  } else if (!m.steps.length) {
    els.steps.innerHTML = `<div class="empty" style="padding: 20px 12px;">
      <div class="empty-text">${esc(t('macros.noSteps'))}</div>
    </div>`;
  } else {
    const edit = canEdit();
    els.steps.innerHTML = m.steps.map((s, i) => {
      const delay = s.delayMs > 0 ? ` +${s.delayMs} ms` : '';
      return `<div class="step-row">
        <span class="step-index num">${i + 1}</span>
        <span class="step-desc" dir="auto">${esc(stepKindLabel(s))} ${esc(s.keyName || keyNameFor(s.usage))}${esc(delay)}</span>
        <button type="button" class="btn-icon" style="width: 24px; height: 24px;" data-remove-step="${i}" ${edit ? '' : 'disabled'} aria-label="${esc(t('common.remove'))}" title="${esc(t('common.remove'))}">${icon('x')}</button>
      </div>`;
    }).join('');
  }
}

function selectMacro(index) {
  if (index < 0 || !macros || index >= macros.length) return;
  selected = index;
  statusMessage = '';
  paintList();
  paintEditor();
  paintStatus();
}

async function loadMacros(keepDraft) {
  const seq = ++loadSeq;
  loading = true;
  loadError = '';
  paintControls();
  if (els.reload) els.reload.classList.add('is-spinning');
  try {
    const res = await call('macros.load');
    if (seq !== loadSeq) return;
    available = !!res?.available;
    if (available) {
      if (!keepDraft || macros === null) {
        macros = (res.macros || []).map(normalizeMacro);
        dirty = false;
        if (selected < 0 || selected >= macros.length) selected = macros.length ? 0 : -1;
      }
    } else if (!keepDraft || macros === null) {
      macros = [];
      selected = -1;
    }
  } catch (err) {
    if (seq !== loadSeq) return;
    loadError = errorMessage(err);
    available = false;
    if (!keepDraft || macros === null) {
      macros = [];
      selected = -1;
    }
  } finally {
    if (seq === loadSeq) {
      loading = false;
      if (current) {
        paint(current);
        paintAll();
      }
    }
  }
}

function addStep() {
  if (!canEdit() || !macros || selected < 0 || selected >= macros.length) return;
  const usage = Number(els.key.value);
  const label = keyNameFor(usage);
  const rawDelay = Number(els.delay.value);
  const delayMs = clamp(Number.isFinite(rawDelay) ? Math.round(rawDelay) : 0, 0, 5000);
  const press = els.press.checked;
  const step = {
    kind: 0,
    delayMs,
    press,
    usage,
    keyName: label,
    kindName: press ? 'Press' : 'Release',
  };
  macros[selected].steps.push(step);
  dirty = true;
  statusMessage = t('macros.stepAdded');
  paintEditor();
  paintList();
  paintStatus();
}

function removeStep(index) {
  if (!canEdit() || !macros || selected < 0 || selected >= macros.length) return;
  const steps = macros[selected].steps;
  if (index < 0 || index >= steps.length) return;
  steps.splice(index, 1);
  dirty = true;
  statusMessage = '';
  paintEditor();
  paintList();
}

function newMacro() {
  if (!canEdit()) return;
  if (!macros) macros = [];
  macros.push({ name: `Macro ${macros.length + 1}`, steps: [] });
  selected = macros.length - 1;
  dirty = true;
  statusMessage = '';
  paintList();
  paintEditor();
  paintControls();
  paintList();
}

async function deleteMacro() {
  if (!canEdit() || !macros || selected < 0 || selected >= macros.length) return;
  const index = selected;
  const name = macros[index].name?.trim() ? macros[index].name : `Macro ${index + 1}`;
  const ok = await confirmDialog({
    title: t('macros.deleteTitle'),
    text: t('macros.deleteText', { name }),
    confirmLabel: t('common.delete'),
    cancelLabel: t('common.cancel'),
    danger: true,
  });
  if (!ok) return;
  busy = true;
  paintControls();
  try {
    const next = macros.filter((_, i) => i !== index).map(normalizeMacro);
    await call('macros.save', { macros: serializeList(next) });
    macros = next;
    selected = macros.length ? Math.min(index, macros.length - 1) : -1;
    dirty = false;
    statusMessage = '';
    toast(t('macros.deleted'), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busy = false;
    paintAll();
    paintControls();
  }
}

function serializeList(list) {
  return list.map((m) => ({
    name: m.name || '',
    steps: m.steps.map((s) => ({ kind: s.kind, delayMs: s.delayMs, press: s.press, usage: s.usage })),
  }));
}

async function saveMacros() {
  if (!canEdit() || !macros || selected < 0) return;
  busy = true;
  paintControls();
  try {
    await call('macros.save', { macros: serializeMacros() });
    dirty = false;
    statusMessage = t('macros.saved');
    toast(t('macros.saved'), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busy = false;
    paintEditor();
    paintControls();
    paintStatus();
  }
}
