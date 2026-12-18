import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { $, esc, toast, errorMessage, clamp } from '../util.js';

let root = null;
let ctxRef = null;
let current = null;
let els = {};
let rendered = false;
let busyRestart = false;
let busyMedia = false;

export function mount(outlet, ctx) {
  ctxRef = ctx;
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  busyRestart = false;
  busyMedia = false;
  return { update, destroy };
}

function destroy() {
  rendered = false;
  if (root) {
    root.remove();
    root = null;
  }
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  paint(state);
}

function render(state) {
  rendered = true;
  const k = state.knob;
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="knob.title">${esc(t('knob.title'))}</h1>
        <p class="page-sub" data-i18n="knob.subtitle">${esc(t('knob.subtitle'))}</p>
      </div>
    </div>
    <div class="knob-grid">
      <section class="panel panel--desk knob-visual">
        <div class="knob-dial" id="kn-dial" aria-hidden="true">
          <div class="knob-dial-inner"><div class="knob-dial-dot"></div></div>
        </div>
        <div class="knob-caption">
          <div class="knob-caption-title" id="kn-media-title"></div>
          <div class="knob-caption-sub" id="kn-media-sub"></div>
        </div>
        <div class="row" style="gap: 8px; flex-wrap: wrap; justify-content: center;">
          <button type="button" class="btn btn--primary" id="kn-media-btn"></button>
          <button type="button" class="btn btn--secondary" id="kn-restart">${icon('refresh')}<span data-i18n="knob.restart">${esc(t('knob.restart'))}</span></button>
        </div>
        <div class="status-line"><span class="dot" id="kn-watcher-dot"></span><span id="kn-watcher-text"></span></div>
      </section>

      <div class="knob-side">
        <section class="panel">
          <div class="panel-head">
            <div class="panel-title" data-i18n="knob.gestures">${esc(t('knob.gestures'))}</div>
            <span class="status-line" id="kn-media-status"></span>
          </div>

          <div class="setting-row">
            <div class="setting-copy">
              <div class="setting-title" data-i18n="knob.doublePress">${esc(t('knob.doublePress'))}</div>
              <div class="setting-hint" data-i18n="knob.doublePressHint">${esc(t('knob.doublePressHint'))}</div>
            </div>
            <div class="setting-control">
              <label class="switch"><input type="checkbox" id="kn-double" aria-label="${esc(t('knob.doublePress'))}" /><span class="switch-ui"></span></label>
            </div>
          </div>

          <div class="setting-row">
            <div class="setting-copy">
              <div class="setting-title" data-i18n="knob.singlePress">${esc(t('knob.singlePress'))}</div>
            </div>
            <div class="setting-control">
              <label class="switch"><input type="checkbox" id="kn-single" aria-label="${esc(t('knob.singlePress'))}" /><span class="switch-ui"></span></label>
            </div>
          </div>

          <div class="setting-row">
            <div class="setting-copy">
              <div class="setting-title" data-i18n="knob.autoExit">${esc(t('knob.autoExit'))}</div>
              <div class="setting-hint" data-i18n="knob.autoExitHint">${esc(t('knob.autoExitHint'))}</div>
            </div>
            <div class="setting-control">
              <label class="switch"><input type="checkbox" id="kn-autoexit" aria-label="${esc(t('knob.autoExit'))}" /><span class="switch-ui"></span></label>
            </div>
          </div>

          <div class="setting-row">
            <div class="setting-copy">
              <label class="setting-title" for="kn-timeout" data-i18n="knob.timeout">${esc(t('knob.timeout'))}</label>
            </div>
            <div class="setting-control">
              <input class="input ltr" type="number" id="kn-timeout" min="5" max="3600" step="5" value="${esc(k.timeoutSeconds)}" />
            </div>
          </div>

          <div class="setting-row">
            <div class="setting-copy">
              <label class="setting-title" for="kn-window" data-i18n="knob.doubleWindow">${esc(t('knob.doubleWindow'))}</label>
              <div class="setting-hint" data-i18n="knob.doubleWindowHint">${esc(t('knob.doubleWindowHint'))}</div>
            </div>
            <div class="setting-control">
              <input class="input ltr" type="number" id="kn-window" min="150" max="600" step="10" value="${esc(k.doublePressWindowMs)}" />
            </div>
          </div>

          <p class="knob-note" style="margin-top: 14px; padding-top: 12px; border-top: 1px solid var(--line-soft);" data-i18n="knob.gestureNote">${esc(t('knob.gestureNote'))}</p>
        </section>

        <section class="panel">
          <div class="panel-head" style="margin-bottom: 8px;">
            <div class="panel-title" data-i18n="knob.whatWorks">${esc(t('knob.whatWorks'))}</div>
            <div class="row" style="gap: 6px; color: var(--text-3);">${icon('knob')}<span style="font-size: var(--fs-11); font-weight: 600;" data-i18n="knob.pressMute">${esc(t('knob.pressMute'))}</span></div>
          </div>
          <p class="knob-note" data-i18n="knob.whatWorksText">${esc(t('knob.whatWorksText'))}</p>
          <div class="knob-media-row">
            <button type="button" class="btn btn--secondary btn--sm" id="kn-keymap">${icon('layers')}<span data-i18n="knob.openKeymap">${esc(t('knob.openKeymap'))}</span></button>
            <div class="row" style="gap: 6px; color: var(--warning); align-items: flex-start;">${icon('info')}<span class="hint" style="max-width: 44ch;" data-i18n="knob.elevatedNote">${esc(t('knob.elevatedNote'))}</span></div>
          </div>
        </section>
      </div>
    </div>
  `;

  els = {
    dial: $('#kn-dial', root),
    mediaTitle: $('#kn-media-title', root),
    mediaSub: $('#kn-media-sub', root),
    mediaBtn: $('#kn-media-btn', root),
    restart: $('#kn-restart', root),
    watcherDot: $('#kn-watcher-dot', root),
    watcherText: $('#kn-watcher-text', root),
    mediaStatus: $('#kn-media-status', root),
    double: $('#kn-double', root),
    single: $('#kn-single', root),
    autoExit: $('#kn-autoexit', root),
    timeout: $('#kn-timeout', root),
    window: $('#kn-window', root),
    keymap: $('#kn-keymap', root),
  };

  bindEvents();
}

function bindEvents() {
  els.double.addEventListener('change', () => updateSetting({ knobDoublePress: els.double.checked }));
  els.single.addEventListener('change', () => updateSetting({ knobSinglePressMutes: els.single.checked }));
  els.autoExit.addEventListener('change', () => updateSetting({ knobMediaAutoExit: els.autoExit.checked }));
  els.timeout.addEventListener('change', () => commitNumber(els.timeout, 5, 3600, 'knobMediaTimeoutSeconds'));
  els.window.addEventListener('change', () => commitNumber(els.window, 150, 600, 'knobDoublePressWindowMs'));
  for (const input of [els.timeout, els.window]) {
    input.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') { e.preventDefault(); input.blur(); }
    });
  }
  els.mediaBtn.addEventListener('click', toggleMedia);
  els.restart.addEventListener('click', restartWatcher);
  els.keymap.addEventListener('click', () => ctxRef.navigate('Keymap'));
}

async function updateSetting(patch) {
  try {
    await call('settings.update', { patch });
  } catch (err) {
    toast(errorMessage(err), 'error');
  }
  if (current) paint(current);
}

async function commitNumber(input, min, max, key) {
  if (!current) return;
  const raw = Number(input.value);
  const fallback = key === 'knobMediaTimeoutSeconds' ? current.knob.timeoutSeconds : current.knob.doublePressWindowMs;
  const value = Number.isFinite(raw) ? clamp(Math.round(raw), min, max) : fallback;
  input.value = String(value);
  if (value === fallback) { paint(current); return; }
  await updateSetting({ [key]: value });
}

async function toggleMedia() {
  if (!current || busyMedia) return;
  busyMedia = true;
  paint(current);
  try {
    await call('knob.setMediaMode', { enabled: !current.knob.mediaMode });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyMedia = false;
    if (current) paint(current);
  }
}

async function restartWatcher() {
  if (busyRestart) return;
  busyRestart = true;
  paint(current);
  try {
    const res = await call('knob.restart');
    toast(res?.ok ? t('knob.restartDone') : t('knob.restartFailed'), res?.ok ? 'success' : 'warning');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyRestart = false;
    if (current) paint(current);
  }
}

function paint(state) {
  if (!root) return;
  const k = state.knob;
  const mediaOn = !!k.mediaMode;

  els.dial.classList.toggle('is-media', mediaOn);
  els.mediaTitle.textContent = mediaOn ? t('home.mediaOnHint') : t('home.mediaOffHint');
  els.mediaSub.textContent = `${t('knob.rotary')} · ${t('knob.watcher')}: ${k.running ? t('knob.active') : t('knob.inactive')}`;

  els.mediaStatus.innerHTML = `<span class="dot ${mediaOn ? 'dot--accent' : ''}"></span><span>${esc(t('knob.mediaStatus', { state: mediaOn ? t('common.on') : t('common.off') }))}</span>`;
  els.mediaBtn.textContent = mediaOn ? t('knob.exitMedia') : t('knob.enterMedia');
  els.mediaBtn.disabled = busyMedia;

  els.watcherDot.className = `dot ${k.running ? 'dot--success' : ''}`;
  els.watcherText.textContent = `${t('knob.watcher')}: ${k.running ? t('knob.active') : t('knob.inactive')}`;
  els.restart.disabled = !k.doublePress || busyRestart;
  els.restart.classList.toggle('is-spinning', busyRestart);

  els.double.checked = !!k.doublePress;
  els.single.checked = !!k.singlePressMutes;
  els.autoExit.checked = !!k.autoExit;
  if (document.activeElement !== els.timeout) els.timeout.value = String(k.timeoutSeconds);
  if (document.activeElement !== els.window) els.window.value = String(k.doublePressWindowMs);
  els.timeout.disabled = !k.autoExit;
}
