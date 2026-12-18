import { call, on } from './bridge.js';
import { t, setLanguage } from './i18n.js';
import { icon, brandMark } from './icons.js';
import {
  $, esc, errorMessage, statusNotice, noticeHtml, effectDisplay, effectUi, clamp, linkLabel,
  linkKind, activeProfile,
} from './util.js';

const root = document.getElementById('flyout');
const media = window.matchMedia('(prefers-color-scheme: light)');

let state = null;
let builtLang = null;
let els = {};
let lastEffectUi = 1;
let status = null;
let statusTimer = null;
let selectedProfileId = null;
let busy = false;
let lastHeight = 0;
let suppressLighting = false;
let suppressMedia = false;
let suppressProfile = false;
let lastActiveId = null;

function resolvedTheme(theme) {
  if (theme === 'Dark') return 'dark';
  if (theme === 'Light') return 'light';
  return media.matches ? 'light' : 'dark';
}

function applyTheme() {
  if (!state) return;
  document.documentElement.dataset.theme = resolvedTheme(state.app.theme);
}

media.addEventListener('change', () => {
  if (state?.app?.theme === 'Default') applyTheme();
});

function showStatus(text, kind = 'ok') {
  status = { text, kind };
  clearTimeout(statusTimer);
  statusTimer = setTimeout(() => {
    status = null;
    if (state) paint();
  }, 3800);
  if (state) paint();
}

let heightTimer = null;
function measureHeight() {
  if (!root) return;
  const heightNow = Math.ceil(root.getBoundingClientRect().height);
  if (!heightNow || Math.abs(heightNow - lastHeight) < 1) return;
  lastHeight = heightNow;
  Promise.resolve(call('flyout.resize', { height: heightNow })).catch(() => { });
}
function reportHeight() {
  measureHeight();
  clearTimeout(heightTimer);
  heightTimer = setTimeout(measureHeight, 160);
}

function onState(next) {
  if (!next) return;
  state = next;
  const language = state.app.language === 'ar' ? 'ar' : 'en';
  setLanguage(language);
  applyTheme();
  if (builtLang !== language || !Object.keys(els).length) {
    build();
  }
  if (state.activeProfileId !== lastActiveId) {
    lastActiveId = state.activeProfileId;
    selectedProfileId = state.activeProfileId || state.profiles[0]?.id || null;
  } else if (!state.profiles.some((p) => p.id === selectedProfileId)) {
    selectedProfileId = state.activeProfileId || state.profiles[0]?.id || null;
  }
  paint();
}

function build() {
  builtLang = state.app.language === 'ar' ? 'ar' : 'en';
  root.innerHTML = `
    <div class="fl-header">
      <div class="fl-mark" aria-hidden="true">${brandMark()}</div>
      <div class="fl-head-main">
        <div class="fl-title" data-i18n="app.name">${esc(t('app.name'))}</div>
        <div class="fl-device" id="fl-device" dir="auto"></div>
      </div>
      <span class="fl-pill"><span class="dot" id="fl-dot"></span><span id="fl-link"></span></span>
    </div>

    <div class="fl-notice" id="fl-notice"></div>

    <section class="fl-panel">
      <div class="fl-panel-head">
        <span class="fl-micro" data-i18n="flyout.profiles">${esc(t('flyout.profiles'))}</span>
        <button type="button" class="fl-link-btn" id="fl-manage" data-i18n="flyout.manage">${esc(t('flyout.manage'))}</button>
      </div>
      <div class="select-wrap fl-select-wrap" id="fl-profile-wrap">
        <select class="select" id="fl-profile" aria-label="${esc(t('flyout.profiles'))}"></select>
        ${icon('chevronDown', 'select-chevron')}
      </div>
      <div class="fl-no-profiles" id="fl-no-profiles" hidden>${esc(t('flyout.noProfilesHint'))}</div>
    </section>

    <section class="fl-panel fl-panel--lighting">
      <div class="fl-panel-head">
        <span class="fl-micro" data-i18n="flyout.lighting">${esc(t('flyout.lighting'))}</span>
        <label class="switch switch--sm" title="${esc(t('flyout.lighting'))}">
          <input type="checkbox" id="fl-light-toggle" aria-label="${esc(t('flyout.lighting'))}" />
          <span class="switch-ui"></span>
        </label>
      </div>
      <div class="fl-effect-row">
        <span class="fl-effect-name" id="fl-effect" dir="auto"></span>
        <button type="button" class="btn btn--secondary btn--sm" id="fl-next" data-i18n="home.nextEffect">${esc(t('home.nextEffect'))}</button>
      </div>
      <div class="fl-step-row">
        <div class="fl-step-group">
          <span class="fl-step-label" data-i18n="common.brightness">${esc(t('common.brightness'))}</span>
          <button type="button" class="fl-step-btn" id="fl-dim" aria-label="${esc(t('common.brightness'))} −">${icon('minus')}</button>
          <span class="fl-step-value" id="fl-brightness">—</span>
          <button type="button" class="fl-step-btn" id="fl-bright" aria-label="${esc(t('common.brightness'))} +">${icon('plus')}</button>
        </div>
        <div class="fl-step-group">
          <span class="fl-step-label" data-i18n="common.speed">${esc(t('common.speed'))}</span>
          <button type="button" class="fl-step-btn" id="fl-speed-down" aria-label="${esc(t('common.speed'))} −">${icon('minus')}</button>
          <span class="fl-step-value" id="fl-speed">—</span>
          <button type="button" class="fl-step-btn" id="fl-speed-up" aria-label="${esc(t('common.speed'))} +">${icon('plus')}</button>
        </div>
      </div>
    </section>

    <section class="fl-panel" style="padding: 9px 11px;">
      <div class="fl-media-row">
        <div class="fl-media-mark">${icon('music')}</div>
        <span class="fl-media-title" data-i18n="flyout.media">${esc(t('flyout.media'))}</span>
        <label class="switch switch--sm">
          <input type="checkbox" id="fl-media" aria-label="${esc(t('flyout.media'))}" />
          <span class="switch-ui"></span>
        </label>
      </div>
    </section>

    <div class="fl-actions">
      <button type="button" class="btn btn--primary fl-open" id="fl-open"><span data-i18n="flyout.open">${esc(t('flyout.open'))}</span></button>
      <button type="button" class="btn btn--secondary fl-small" id="fl-settings" data-i18n="flyout.settings">${esc(t('flyout.settings'))}</button>
      <button type="button" class="btn btn--secondary fl-small" id="fl-exit" data-i18n="flyout.exit">${esc(t('flyout.exit'))}</button>
    </div>
  `;

  els = {
    device: $('#fl-device', root),
    dot: $('#fl-dot', root),
    link: $('#fl-link', root),
    notice: $('#fl-notice', root),
    manage: $('#fl-manage', root),
    profileWrap: $('#fl-profile-wrap', root),
    profile: $('#fl-profile', root),
    noProfiles: $('#fl-no-profiles', root),
    lightToggle: $('#fl-light-toggle', root),
    effect: $('#fl-effect', root),
    next: $('#fl-next', root),
    dim: $('#fl-dim', root),
    bright: $('#fl-bright', root),
    brightness: $('#fl-brightness', root),
    speedDown: $('#fl-speed-down', root),
    speedUp: $('#fl-speed-up', root),
    speed: $('#fl-speed', root),
    media: $('#fl-media', root),
    open: $('#fl-open', root),
    settings: $('#fl-settings', root),
    exit: $('#fl-exit', root),
  };

  bindEvents();
}

function bindEvents() {
  els.manage.addEventListener('click', () => call('app.openMain', { page: 'Profiles' }).catch(() => { }));
  els.open.addEventListener('click', () => call('app.openMain', {}).catch(() => { }));
  els.settings.addEventListener('click', () => call('app.openMain', { page: 'Settings' }).catch(() => { }));
  els.exit.addEventListener('click', () => call('app.exit', {}).catch(() => { }));

  els.profile.addEventListener('change', async () => {
    if (suppressProfile) return;
    const id = els.profile.value;
    selectedProfileId = id;
    if (!id) return;
    try {
      const res = await call('profiles.apply', { id });
      const profile = state.profiles.find((p) => p.id === id);
      const name = profile?.name || '';
      if (res?.partial) showStatus(t('profiles.appliedPartial', { name }), 'warn');
      else showStatus(t('flyout.applied'), 'ok');
    } catch (err) {
      showStatus(errorMessage(err), 'err');
      selectedProfileId = state.activeProfileId || state.profiles[0]?.id || null;
      paint();
    }
  });

  els.lightToggle.addEventListener('change', async () => {
    if (suppressLighting || !state) return;
    const page = state.device.page;
    if (!page) return;
    try {
      if (els.lightToggle.checked) {
        let ui = lastEffectUi && lastEffectUi !== 20 ? lastEffectUi : 0;
        if (!ui) {
          const first = (state.profile.effects || []).find((e) => !e.off);
          ui = first?.ui ?? 1;
        }
        await call('device.setEffectFast', { ui });
      } else {
        await call('device.setEffectFast', { ui: 20 });
      }
      showStatus(t('flyout.applied'), 'ok');
    } catch (err) {
      showStatus(errorMessage(err), 'err');
      paint();
    }
  });

  els.next.addEventListener('click', async () => {
    if (!state?.device.page) return;
    const page = state.device.page;
    let currentUi = page.custom ? 19 : page.effect;
    if (currentUi === 0) currentUi = 20;
    const effects = [...(state.profile.effects || [])].sort((a, b) => a.ui - b.ui);
    if (!effects.length) return;
    const idx = effects.findIndex((e) => e.ui === currentUi);
    const next = effects[(idx + 1 + effects.length) % effects.length];
    try {
      await call('device.setEffectFast', { ui: next.ui });
      showStatus(t('flyout.applied'), 'ok');
    } catch (err) {
      showStatus(errorMessage(err), 'err');
    }
  });

  els.dim.addEventListener('click', () => changeBrightness(-1));
  els.bright.addEventListener('click', () => changeBrightness(1));
  els.speedDown.addEventListener('click', () => changeSpeed(-1));
  els.speedUp.addEventListener('click', () => changeSpeed(1));

  els.media.addEventListener('change', async () => {
    if (suppressMedia) return;
    try {
      await call('knob.setMediaMode', { enabled: els.media.checked });
      paint();
    } catch (err) {
      showStatus(errorMessage(err), 'err');
      paint();
    }
  });
}

async function changeBrightness(delta) {
  const page = state?.device.page;
  if (!page) return;
  const value = clamp((page.brightness ?? 0) + delta, 0, 4);
  try {
    await call('device.setBrightnessFast', { value });
    showStatus(t('flyout.applied'), 'ok');
  } catch (err) {
    showStatus(errorMessage(err), 'err');
  }
}

async function changeSpeed(delta) {
  const page = state?.device.page;
  if (!page) return;
  const value = clamp((page.speed ?? 0) + delta, 0, 4);
  try {
    await call('device.setSpeed', { value });
    showStatus(t('flyout.applied'), 'ok');
  } catch (err) {
    showStatus(errorMessage(err), 'err');
  }
}

function effectTextFor(state) {
  const d = state.device;
  const page = d.page;
  if (page) {
    const custom = page.custom;
    let name;
    if (custom) name = t('flyout.effectCustom');
    else if (page.effect === 0) name = t('flyout.effectOff');
    else name = (state.profile.effects || []).find((e) => e.ui === page.effect)?.name || '—';
    return d.idle ? `${name} · ${t('status.sleeping')}` : name;
  }
  if (d.isReading) return t('status.reading');
  if (d.hasDevice) return t('status.notLoaded');
  if (d.connected && d.bluetooth) return t('status.sleeping');
  return t('flyout.noDevice');
}

function paint() {
  if (!state || !els.device) return;
  const d = state.device;
  const page = d.page;
  const ready = !!d.isDemo || (!!d.hasDevice && !!page);
  const connected = !!d.connected;
  const demo = !!d.isDemo;

  // Header device/status
  if (status) {
    els.device.textContent = status.text;
    els.device.className = `fl-device is-${status.kind}`;
    els.device.title = status.text;
  } else {
    els.device.textContent = state.profile.displayName || state.profile.model;
    els.device.className = 'fl-device';
    els.device.title = state.profile.displayName || state.profile.model;
  }

  const dotCls = demo ? 'dot--warning' : connected ? (d.hasDevice ? 'dot--success' : 'dot--warning') : 'dot--danger';
  els.dot.className = `dot ${dotCls}`;
  els.link.textContent = demo ? t('flyout.demo') : connected ? (linkKind(state) === 'wired' ? 'USB' : linkKind(state) === 'wireless' ? '2.4G' : d.hasDevice ? t('status.bluetooth') : t('flyout.sleeping')) : t('flyout.offline');

  // Profiles
  const profiles = state.profiles || [];
  if (!profiles.some((p) => p.id === selectedProfileId)) {
    selectedProfileId = state.activeProfileId || profiles[0]?.id || null;
  }
  suppressProfile = true;
  els.profile.innerHTML = profiles.map((p) => `<option value="${esc(p.id)}" dir="auto">${esc(p.name)}</option>`).join('');
  if (selectedProfileId) els.profile.value = selectedProfileId;
  suppressProfile = false;
  els.profileWrap.hidden = profiles.length === 0;
  els.profile.disabled = profiles.length === 0 || busy;
  els.noProfiles.hidden = profiles.length > 0;

  // Persistent wireless note when no transient status
  const active = profiles.find((p) => p.id === state.activeProfileId) || null;
  const wirelessNote = (linkKind(state) === 'wireless' && active && (active.matricesCaptured || active.rgbCaptured || active.macrosCaptured))
    ? t('flyout.wirelessNote') : '';
  if (wirelessNote) {
    els.notice.innerHTML = `${icon('usb')}<span>${esc(wirelessNote)}</span>`;
  } else {
    const notice = statusNotice(state);
    if (notice && (notice.kind === 'warning' || notice.kind === 'error')) {
      els.notice.innerHTML = `<div class="notice-body">${esc(notice.text)}</div>`;
    } else if (notice && notice.kind === 'info' && !status) {
      els.notice.innerHTML = `<div class="notice-body">${esc(notice.text)}</div>`;
    } else {
      els.notice.innerHTML = '';
    }
  }

  // Lighting
  const lightingOn = !!page && (page.effect !== 0 || !!page.custom);
  const custom = !!page?.custom;
  const hasSpeed = lightingOn && !custom;
  if (page) {
    const cur = custom ? 19 : page.effect;
    if (cur !== 0 && cur !== 20) lastEffectUi = cur;
  }
  suppressLighting = true;
  els.lightToggle.checked = lightingOn;
  suppressLighting = false;
  els.lightToggle.disabled = !ready || busy;
  els.next.disabled = !ready || busy;
  els.dim.disabled = !ready || !lightingOn || busy;
  els.bright.disabled = !ready || !lightingOn || busy;
  els.speedDown.disabled = !ready || !hasSpeed || busy;
  els.speedUp.disabled = !ready || !hasSpeed || busy;
  els.effect.textContent = effectTextFor(state);
  els.brightness.textContent = page ? String(clamp(page.brightness ?? 0, 0, 4)) : '—';
  els.speed.textContent = page ? (custom ? '—' : String(clamp(page.speed ?? 0, 0, 4))) : '—';

  // Media
  suppressMedia = true;
  els.media.checked = !!state.knob.mediaMode;
  suppressMedia = false;
  els.media.disabled = false;

  reportHeight();
}

on('state', onState);

async function init() {
  setLanguage('en');
  try {
    const initial = await call('app.getState');
    onState(initial);
    reportHeight();
  } catch (err) {
    root.innerHTML = `<div class="fl-panel"><div class="fl-no-profiles">${esc(errorMessage(err))}</div></div>`;
  }
}

init();
