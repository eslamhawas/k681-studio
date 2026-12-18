import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { Keyboard } from '../keyboard.js';
import {
  $, $$, esc, toast, askText, debounce, errorMessage, formatDate, setRangeFill,
  effectDisplay, effectUi, effectAccent, applyWash, linkKind, linkLabel, activeProfile,
  profileName, sleepLabel, clamp,
} from '../util.js';

let root = null;
let ctxRef = null;
let current = null;
let els = {};
let kb = null;
let rendered = false;
let draftBrightness = null;
let draftSpeed = null;
let lastNonZeroUi = 1;
let busyEffect = false;
let busyProfile = false;
let busyBackup = false;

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
  busyEffect = false;
  busyProfile = false;
  busyBackup = false;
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
  if (current) {
    draftBrightness = null;
    draftSpeed = null;
    paint(current);
  }
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  syncDrafts(state);
  paint(state);
}

function currentPageUi(page) {
  return page ? effectUi(page) : 20;
}

function syncDrafts(state) {
  const page = state.device.page;
  if (draftBrightness !== null && (!page || page.brightness === draftBrightness)) draftBrightness = null;
  if (draftSpeed !== null && (!page || page.speed === draftSpeed)) draftSpeed = null;
}

function render(state) {
  rendered = true;
  const page = state.device.page;
  if (page && currentPageUi(page) !== 20) lastNonZeroUi = currentPageUi(page);

  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="home.title">${esc(t('home.title'))}</h1>
        <p class="page-sub" data-i18n="home.subtitle">${esc(t('home.subtitle'))}</p>
      </div>
      <div class="page-actions">
        <button type="button" class="btn btn--secondary" id="home-backup">${icon('archive')}<span data-i18n="profiles.backupNow">${esc(t('profiles.backupNow'))}</span></button>
      </div>
    </div>

    <div class="home-grid">
      <section class="panel panel--desk stage-panel" aria-label="${esc(t('home.live'))}">
        <div class="stage-head">
          <div class="stage-title-group">
            <span class="stage-title" id="home-effect-name"></span>
            <span class="tag" id="home-effect-tag"></span>
          </div>
          <div class="stage-meta">
            <span class="meta-item"><span class="meta-label" data-i18n="common.brightness">${esc(t('common.brightness'))}</span><span class="meta-value num" id="home-meta-brightness"></span></span>
            <span class="meta-item"><span class="meta-label" data-i18n="common.speed">${esc(t('common.speed'))}</span><span class="meta-value num" id="home-meta-speed"></span></span>
          </div>
        </div>
        <div class="mat" id="home-mat">
          <div class="mat-wash" aria-hidden="true"></div>
          <div class="mat-meta"><span class="dot" id="home-mat-dot"></span><span id="home-mat-link" class="ltr"></span></div>
          <div class="mat-label" id="home-mat-battery"></div>
          <div class="mat-inner"><div id="home-kb"></div></div>
        </div>
      </section>

      <aside class="panel quick-panel" aria-label="${esc(t('home.quick'))}">
        <div class="panel-head">
          <div class="panel-title" data-i18n="home.quick">${esc(t('home.quick'))}</div>
        </div>

        <div class="section quick-lighting" id="home-lighting">
          <div class="section-head">
            <span class="section-title" data-i18n="home.lighting">${esc(t('home.lighting'))}</span>
            <label class="switch switch--sm" title="${esc(t('home.lighting'))}">
              <input type="checkbox" id="q-light-toggle" aria-label="${esc(t('home.lighting'))}" />
              <span class="switch-ui"></span>
            </label>
          </div>
          <div class="quick-effective">
            <span class="quick-effective-name" id="q-effect-name"></span>
            <button type="button" class="btn btn--secondary btn--sm" id="q-next-effect">
              <span data-i18n="home.nextEffect">${esc(t('home.nextEffect'))}</span>${icon('chevronRight')}
            </button>
          </div>
          <div class="quick-controls" id="q-light-controls">
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="q-brightness-range" data-i18n="common.brightness">${esc(t('common.brightness'))}</label>
                <span class="field-value num" id="q-brightness-value"></span>
              </div>
              <div class="row">
                <div class="stepper">
                  <button type="button" class="step-btn" id="q-bright-dim" aria-label="${esc(t('common.brightness'))} −">${icon('minus')}</button>
                  <span class="readout" id="q-bright-readout"></span>
                  <button type="button" class="step-btn" id="q-bright-up" aria-label="${esc(t('common.brightness'))} +">${icon('plus')}</button>
                </div>
                <input class="range grow" type="range" id="q-brightness-range" min="0" max="4" step="1" aria-label="${esc(t('common.brightness'))}" />
              </div>
            </div>
            <div class="field">
              <div class="field-head">
                <label class="field-label" for="q-speed-range" data-i18n="common.speed">${esc(t('common.speed'))}</label>
                <span class="field-value num" id="q-speed-value"></span>
              </div>
              <div class="row">
                <div class="stepper">
                  <button type="button" class="step-btn" id="q-speed-down" aria-label="${esc(t('common.speed'))} −">${icon('minus')}</button>
                  <span class="readout" id="q-speed-readout"></span>
                  <button type="button" class="step-btn" id="q-speed-up" aria-label="${esc(t('common.speed'))} +">${icon('plus')}</button>
                </div>
                <input class="range grow" type="range" id="q-speed-range" min="0" max="4" step="1" aria-label="${esc(t('common.speed'))}" />
              </div>
            </div>
          </div>
        </div>

        <div class="section">
          <div class="media-row">
            <div class="media-mark">${icon('music')}</div>
            <div class="media-main">
              <div class="media-title" data-i18n="home.media">${esc(t('home.media'))}</div>
              <div class="media-sub" id="q-media-sub"></div>
            </div>
            <label class="switch">
              <input type="checkbox" id="q-media-toggle" aria-label="${esc(t('home.media'))}" />
              <span class="switch-ui"></span>
            </label>
          </div>
        </div>

        <div class="section">
          <div class="field">
            <label class="field-label" for="q-sleep" data-i18n="home.sleep">${esc(t('home.sleep'))}</label>
            <div class="select-wrap">
              <select class="select" id="q-sleep">
                ${(state.profile.sleep || []).map((s) => `<option value="${s.index}">${esc(sleepLabel(s.seconds))}</option>`).join('')}
              </select>
              ${icon('chevronDown', 'select-chevron')}
            </div>
          </div>
        </div>

        <div class="section">
          <div class="section-head">
            <span class="section-title" data-i18n="home.profile">${esc(t('home.profile'))}</span>
            <button type="button" class="btn btn--ghost btn--sm" id="q-manage-profiles" data-i18n="home.manageProfiles">${esc(t('home.manageProfiles'))}</button>
          </div>
          <div class="quick-profile">
            <div class="quick-profile-mark">${icon('folder')}</div>
            <div class="quick-profile-main">
              <div class="quick-profile-name" id="q-profile-name"></div>
              <div class="quick-profile-sub" id="q-profile-sub"></div>
            </div>
            <div class="quick-profile-actions">
              <button type="button" class="btn btn--secondary btn--sm" id="q-save-profile">${icon('plus')}<span data-i18n="home.saveProfile">${esc(t('home.saveProfile'))}</span></button>
            </div>
          </div>
        </div>
      </aside>
    </div>

    <div class="home-bottom">
      <section class="panel panel--flush">
        <div class="home-bottom-head"><div class="panel-title" data-i18n="home.deepTitle">${esc(t('home.deepTitle'))}</div></div>
        <div class="deep-links">
          <button type="button" class="deep-link" data-nav="PerKey">
            <span class="deep-link-top">${icon('keyboard')}<span data-i18n="home.deepPerKey">${esc(t('home.deepPerKey'))}</span></span>
            <span class="deep-link-sub" data-i18n="home.deepPerKeySub">${esc(t('home.deepPerKeySub'))}</span>
          </button>
          <button type="button" class="deep-link" data-nav="Keymap">
            <span class="deep-link-top">${icon('layers')}<span data-i18n="home.deepKeymap">${esc(t('home.deepKeymap'))}</span></span>
            <span class="deep-link-sub" data-i18n="home.deepKeymapSub">${esc(t('home.deepKeymapSub'))}</span>
          </button>
          <button type="button" class="deep-link" data-nav="Macros">
            <span class="deep-link-top">${icon('macro')}<span data-i18n="home.deepMacros">${esc(t('home.deepMacros'))}</span></span>
            <span class="deep-link-sub" data-i18n="home.deepMacrosSub">${esc(t('home.deepMacrosSub'))}</span>
          </button>
          <button type="button" class="deep-link" data-nav="Music">
            <span class="deep-link-top">${icon('music')}<span data-i18n="home.deepMusic">${esc(t('home.deepMusic'))}</span></span>
            <span class="deep-link-sub" data-i18n="home.deepMusicSub">${esc(t('home.deepMusicSub'))}</span>
          </button>
        </div>
      </section>
      <section class="panel link-truth" aria-label="${esc(t('home.truthTitle'))}">
        <div class="panel-head">
          <div class="panel-title" data-i18n="home.truthTitle">${esc(t('home.truthTitle'))}</div>
        </div>
        <div class="truth-row">
          <span class="dot" id="truth-dot-lighting"></span>
          <span class="truth-label" data-i18n="home.truthLighting">${esc(t('home.truthLighting'))}</span>
          <span class="truth-value" id="truth-lighting"></span>
        </div>
        <div class="truth-row">
          <span class="dot" id="truth-dot-usb"></span>
          <span class="truth-label" data-i18n="home.truthUsbOnly">${esc(t('home.truthUsbOnly'))}</span>
          <span class="truth-value" id="truth-usb"></span>
        </div>
        <div class="truth-row">
          <span class="dot dot--accent"></span>
          <span class="truth-label" data-i18n="home.truthBattery">${esc(t('home.truthBattery'))}</span>
          <span class="truth-value" id="truth-battery"></span>
        </div>
        <div class="truth-row">
          <span class="dot" id="truth-dot-config"></span>
          <span class="truth-label" data-i18n="home.truthConfig">${esc(t('home.truthConfig'))}</span>
          <span class="truth-value" id="truth-config"></span>
        </div>
      </section>
    </div>
  `;

  els = {
    effectName: $('#home-effect-name', root),
    effectTag: $('#home-effect-tag', root),
    metaBrightness: $('#home-meta-brightness', root),
    metaSpeed: $('#home-meta-speed', root),
    mat: $('#home-mat', root),
    matDot: $('#home-mat-dot', root),
    matLink: $('#home-mat-link', root),
    matBattery: $('#home-mat-battery', root),
    kbHost: $('#home-kb', root),
    backup: $('#home-backup', root),
    lighting: $('#home-lighting', root),
    lightToggle: $('#q-light-toggle', root),
    effectNameQuick: $('#q-effect-name', root),
    nextEffect: $('#q-next-effect', root),
    lightControls: $('#q-light-controls', root),
    brightRange: $('#q-brightness-range', root),
    brightReadout: $('#q-bright-readout', root),
    brightValue: $('#q-brightness-value', root),
    brightDim: $('#q-bright-dim', root),
    brightUp: $('#q-bright-up', root),
    speedRange: $('#q-speed-range', root),
    speedReadout: $('#q-speed-readout', root),
    speedValue: $('#q-speed-value', root),
    speedDown: $('#q-speed-down', root),
    speedUp: $('#q-speed-up', root),
    mediaToggle: $('#q-media-toggle', root),
    mediaSub: $('#q-media-sub', root),
    sleep: $('#q-sleep', root),
    profileName: $('#q-profile-name', root),
    profileSub: $('#q-profile-sub', root),
    saveProfile: $('#q-save-profile', root),
    manageProfiles: $('#q-manage-profiles', root),
    truthLighting: $('#truth-lighting', root),
    truthUsb: $('#truth-usb', root),
    truthBattery: $('#truth-battery', root),
    truthConfig: $('#truth-config', root),
    truthDotLighting: $('#truth-dot-lighting', root),
    truthDotUsb: $('#truth-dot-usb', root),
    truthDotConfig: $('#truth-dot-config', root),
  };

  kb = new Keyboard(els.kbHost, { profile: state.profile, label: t('home.live') });
  bindEvents();
}

function bindEvents() {
  els.backup.addEventListener('click', doBackup);
  els.lightToggle.addEventListener('change', () => setLightingOn(els.lightToggle.checked));
  els.nextEffect.addEventListener('click', nextEffect);
  els.brightRange.addEventListener('input', () => {
    draftBrightness = clamp(Number(els.brightRange.value), 0, 4);
    paint(current);
    sendBrightnessDebounced(draftBrightness);
  });
  els.speedRange.addEventListener('input', () => {
    draftSpeed = clamp(Number(els.speedRange.value), 0, 4);
    paint(current);
    sendSpeedDebounced(draftSpeed);
  });
  els.brightDim.addEventListener('click', () => stepBrightness(-1));
  els.brightUp.addEventListener('click', () => stepBrightness(1));
  els.speedDown.addEventListener('click', () => stepSpeed(-1));
  els.speedUp.addEventListener('click', () => stepSpeed(1));
  els.mediaToggle.addEventListener('change', toggleMedia);
  els.sleep.addEventListener('change', setSleep);
  els.saveProfile.addEventListener('click', saveProfile);
  els.manageProfiles.addEventListener('click', () => ctxRef.navigate('Profiles'));
  root.addEventListener('click', (e) => {
    const nav = e.target.closest('[data-nav]');
    if (nav) ctxRef.navigate(nav.dataset.nav);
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

function lightingReady(state) {
  return !!state.device.page && !!state.device.canWriteLighting;
}

function paint(state) {
  if (!root) return;
  const d = state.device;
  const page = d.page;
  const ready = lightingReady(state);
  const light = page ? clamp(draftBrightness ?? page.brightness ?? 0, 0, 4) : 0;
  const speed = page ? clamp(draftSpeed ?? page.speed ?? 0, 0, 4) : 0;
  const custom = !!page?.custom;
  const ui = currentPageUi(page);
  const off = !page || ui === 20;
  if (page && !off) lastNonZeroUi = ui;

  const formattedEffect = off ? t('home.effectOff') : effectDisplay(state, ui);
  els.effectName.textContent = formattedEffect;
  els.effectNameQuick.textContent = formattedEffect;
  els.effectTag.textContent = off ? t('common.off') : linkLabel(state);
  els.effectTag.classList.toggle('tag--accent', !off);

  els.metaBrightness.textContent = page ? `${light} / 4` : '—';
  els.metaSpeed.textContent = page ? (custom || off ? '—' : String(speed)) : '—';
  els.matBattery.textContent = (!d.isDemo && d.connected && d.batteryPercent >= 0)
    ? `Battery ${d.batteryPercent}%`
    : t('home.matBattery');

  // Mat meta
  const dotCls = d.isDemo ? 'dot--warning' : d.connected ? (d.hasDevice ? 'dot--success' : 'dot--warning') : 'dot--danger';
  els.matDot.className = `dot ${dotCls}`;
  els.matLink.textContent = `${state.profile.model} · ${linkLabel(state)}`;

  // Lighting quick controls
  els.lightControls.classList.toggle('quick-lighting-off', off);
  els.lightToggle.checked = !off;
  els.lightToggle.disabled = !ready || busyEffect;
  els.nextEffect.disabled = !ready || busyEffect;
  els.effectNameQuick.classList.toggle('faint', off);

  const canSpeed = ready && !custom && !off;
  els.brightRange.disabled = !ready;
  els.speedRange.disabled = !canSpeed;
  els.brightDim.disabled = !ready || light <= 0;
  els.brightUp.disabled = !ready || light >= 4;
  els.speedDown.disabled = !canSpeed || speed <= 0;
  els.speedUp.disabled = !canSpeed || speed >= 4;

  els.brightRange.value = String(light);
  setRangeFill(els.brightRange);
  els.brightReadout.textContent = page ? String(light) : '—';
  els.brightValue.textContent = t('home.brightnessValue', { value: light });
  els.speedRange.value = String(speed);
  setRangeFill(els.speedRange);
  els.speedReadout.textContent = page ? (custom || off ? '—' : String(speed)) : '—';
  els.speedValue.textContent = custom && !off ? t('common.none') : (page ? `${speed} / 4` : '—');

  // Media
  const mediaOn = !!state.knob.mediaMode;
  els.mediaToggle.checked = mediaOn;
  els.mediaSub.textContent = mediaOn ? t('home.mediaOnHint') : t('home.mediaOffHint');
  els.mediaToggle.disabled = !state.knob.doublePress && !mediaOn;

  // Sleep
  if (page) {
    els.sleep.value = String(page.sleepIndex ?? 0);
    els.sleep.disabled = !ready;
  } else {
    els.sleep.disabled = true;
  }

  // Profile
  const active = activeProfile(state);
  els.profileName.textContent = active ? active.name : t('home.keyboardSettings');
  els.profileName.title = active ? active.name : t('home.keyboardSettings');
  els.profileSub.textContent = active ? formatDate(active.modifiedAt) : '';
  els.saveProfile.disabled = busyProfile || (!page && !d.isDemo);
  els.backup.disabled = busyBackup;

  // Truth table
  const lk = linkKind(state);
  const configReady = !!page;
  els.truthLighting.textContent = d.isDemo ? t('status.demo') : (d.connected && configReady ? t('home.truthAllLinks') : t('common.none'));
  els.truthDotLighting.className = `dot ${d.isDemo ? 'dot--warning' : (d.connected && configReady ? 'dot--success' : '')}`;
  els.truthUsb.textContent = lk === 'wired' || d.isDemo ? (d.isDemo ? t('status.demo') : t('home.truthUsbAvailable')) : (lk === 'wireless' || lk === 'bluetooth' ? t('home.truthUsbOnlyValue') : t('common.none'));
  els.truthDotUsb.className = `dot ${lk === 'wired' ? 'dot--success' : (d.isDemo ? 'dot--warning' : '')}`;
  els.truthBattery.textContent = t('home.truthBatteryValue');
  els.truthConfig.textContent = d.isDemo ? t('status.demo')
    : !d.connected ? t('status.disconnected')
      : !page ? (d.isReading ? t('status.reading') : (d.hasDevice ? t('status.notLoaded') : t('status.sleeping')))
        : (!d.pageFresh ? t('status.cached') : t('status.live'));
  els.truthDotConfig.className = `dot ${d.isDemo ? 'dot--warning' : (configReady && d.pageFresh ? 'dot--success' : (configReady || d.isReading ? 'dot--warning' : ''))}`;

  // Keyboard + wash
  kb.setLightingEffect({
    effect: page ? ui : 20,
    brightness: light,
    speed,
    color: page ? page.color : 7,
    rgb: d.rgb,
    palette: state.profile.colors,
  });
  const previewState = page ? {
    ...state,
    device: { ...d, page: { ...page, brightness: light, speed } },
  } : state;
  applyWash(els.mat, previewState);
}

async function setLightingOn(on) {
  if (!current) return;
  const page = current.device.page;
  if (!page || busyEffect) return;
  busyEffect = true;
  paint(current);
  try {
    let ui;
    if (on) {
      const currentUi = currentPageUi(page);
      if (currentUi !== 20) ui = currentUi;
      else {
        ui = lastNonZeroUi;
        if (ui === 19 && !Array.isArray(current.device.rgb)) {
          const first = (current.profile.effects || []).find((e) => !e.off && !e.custom);
          ui = first?.ui ?? 1;
        }
      }
    } else {
      ui = 20;
    }
    await call('device.setEffect', { ui });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyEffect = false;
    if (current) paint(current);
  }
}

async function nextEffect() {
  if (!current || busyEffect) return;
  const page = current.device.page;
  if (!page) return;
  const effects = [...(current.profile.effects || [])].sort((a, b) => a.ui - b.ui);
  if (!effects.length) return;
  const currentUi = effectUi(page);
  const idx = effects.findIndex((e) => e.ui === currentUi);
  const next = effects[(idx + 1 + effects.length) % effects.length];
  busyEffect = true;
  paint(current);
  try {
    await call('device.setEffect', { ui: next.ui });
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyEffect = false;
    if (current) paint(current);
  }
}

function stepBrightness(delta) {
  if (!current || !current.device.page) return;
  const value = clamp(Math.round(draftBrightness ?? current.device.page.brightness) + delta, 0, 4);
  draftBrightness = null;
  sendBrightnessDebounced.cancel();
  call('device.setBrightness', { value }).catch((err) => toast(errorMessage(err), 'error'));
}

function stepSpeed(delta) {
  if (!current || !current.device.page) return;
  const value = clamp(Math.round(draftSpeed ?? current.device.page.speed) + delta, 0, 4);
  draftSpeed = null;
  sendSpeedDebounced.cancel();
  call('device.setSpeed', { value }).catch((err) => toast(errorMessage(err), 'error'));
}

async function toggleMedia() {
  const enabled = els.mediaToggle.checked;
  try {
    await call('knob.setMediaMode', { enabled });
  } catch (err) {
    toast(errorMessage(err), 'error');
    if (current) paint(current);
  }
}

async function setSleep() {
  const idx = Number(els.sleep.value);
  try {
    await call('device.setSleep', { index: idx });
  } catch (err) {
    toast(errorMessage(err), 'error');
    if (current) paint(current);
  }
}

async function saveProfile() {
  if (busyProfile || !current) return;
  const n = (current.profiles?.length || 0) + 1;
  const name = await askText({
    title: t('profiles.newTitle'),
    defaultValue: t('profiles.newDefault', { n }),
    placeholder: t('profiles.namePlaceholder'),
    confirmLabel: t('common.create'),
  });
  if (!name) return;
  busyProfile = true;
  paint(current);
  try {
    const res = await call('profiles.create', { name });
    toast(t('profiles.created', { name: res?.name || name }), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyProfile = false;
    if (current) paint(current);
  }
}

async function doBackup() {
  if (busyBackup) return;
  busyBackup = true;
  paint(current);
  try {
    const res = await call('app.backup', { includeMacros: false });
    if (!res?.path) toast(t('settings.backupUnavailable'), 'warning');
    else toast(t('profiles.backupSaved', { path: res.path }), 'success');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    busyBackup = false;
    if (current) paint(current);
  }
}
