import { call, on, isMock, mockQuery } from './bridge.js';
import { t, setLanguage, applyI18n, getLanguage } from './i18n.js';
import { icon, brandMark } from './icons.js';
import {
  $, $$, esc, normalizePage, PAGES, statusNotice, noticeHtml, activeProfile,
  errorMessage, toast, deviceTitle, linkKind, profileName,
} from './util.js';
import * as home from './pages/home.js';
import * as lighting from './pages/lighting.js';
import * as perkey from './pages/perkey.js';
import * as keymap from './pages/keymap.js';
import * as macros from './pages/macros.js';
import * as knob from './pages/knob.js';
import * as music from './pages/music.js';
import * as profiles from './pages/profiles.js';
import * as settings from './pages/settings.js';

const PAGE_MODULES = { Home: home, Lighting: lighting, PerKey: perkey, Keymap: keymap, Macros: macros, Knob: knob, Music: music, Profiles: profiles, Settings: settings };

const appEl = document.getElementById('app');
const media = window.matchMedia('(prefers-color-scheme: light)');

let state = null;
let shell = null;
let currentPageId = null;
let pageInstance = null;
let pendingHostPage = null;
let lastNoticeSig = '';
let refreshing = false;
let reconnecting = false;
let bootVisible = false;
let shellEventsBound = false;

const mockInitialPage = isMock() ? mockQuery('page') : null;

function resolvedTheme(theme) {
  if (theme === 'Dark') return 'dark';
  if (theme === 'Light') return 'light';
  return media.matches ? 'light' : 'dark';
}

function themeName(theme) {
  switch (theme) {
    case 'Dark': return t('topbar.themeDark');
    case 'Light': return t('topbar.themeLight');
    default: return t('topbar.themeDefault');
  }
}

function applyTheme() {
  if (!state) return;
  document.documentElement.dataset.theme = resolvedTheme(state.app.theme);
}

media.addEventListener('change', () => {
  if (state?.app?.theme === 'Default') {
    applyTheme();
    updateShell();
  }
});

function renderBoot() {
  bootVisible = true;
  appEl.innerHTML = `<div class="boot">
    <div class="boot-mark">${brandMark()}</div>
    <div class="boot-title">${esc(t('app.name'))}</div>
    <div class="boot-sub">${esc(t('topbar.booting'))}</div>
    <div class="boot-bar" aria-hidden="true"></div>
  </div>`;
}

function navMarkup() {
  return PAGES.map((p) => {
    const label = t(p.key);
    return `<button type="button" class="nav-item" data-page="${p.id}" aria-label="${esc(label)}" title="${esc(label)}">
      ${icon(p.icon, 'nav-icon')}
      <span class="nav-label" data-i18n="${p.key}">${esc(label)}</span>
    </button>`;
  }).join('');
}

function buildShell() {
  bootVisible = false;
  appEl.innerHTML = `<div class="shell">
    <aside class="rail">
      <div class="rail-brand">
        <div class="brand-mark" aria-hidden="true">${brandMark()}</div>
        <div class="rail-brand-copy">
          <div class="brand-name" data-i18n="app.name">${esc(t('app.name'))}</div>
          <div class="brand-sub" data-i18n="app.subtitle">${esc(t('app.subtitle'))}</div>
        </div>
      </div>
      <nav class="nav" aria-label="${esc(t('nav.home'))}">${navMarkup()}</nav>
      <div class="rail-foot">
        <div class="rail-status"><span class="dot" id="rail-dot"></span><span id="rail-status-text"></span></div>
        <div class="rail-device" id="rail-device"></div>
        <div class="rail-version" id="rail-version"></div>
      </div>
    </aside>
    <div class="main">
      <header class="topbar">
        <div class="topbar-left">
          <div class="device-context">
            <span class="device-name" id="tb-device-name"></span>
            <span class="status-pill" id="tb-status-pill"><span class="dot" id="tb-dot"></span><span id="tb-link"></span></span>
          </div>
        </div>
        <div class="topbar-right">
          <button type="button" class="profile-chip" id="tb-profile" data-i18n-title="topbar.profileTitle">
            ${icon('folder')}
            <span class="profile-chip-name" id="tb-profile-name"></span>
          </button>
          <div class="topbar-actions">
            <button type="button" class="btn btn--ghost btn--sm topbar-lang" id="tb-lang" data-i18n-title="topbar.language">
              ${icon('globe')}<span id="tb-lang-label" class="ltr"></span>
            </button>
            <button type="button" class="btn-icon" id="tb-theme"></button>
            <button type="button" class="btn-icon" id="tb-refresh" data-i18n-title="topbar.refresh">${icon('refresh')}</button>
            <button type="button" class="btn-icon" id="tb-reconnect" data-i18n-title="topbar.reconnect">${icon('reconnect')}</button>
          </div>
        </div>
      </header>
      <main class="content" id="content">
        <div class="page-shell">
          <div id="global-notice"></div>
          <div id="page-outlet"></div>
        </div>
      </main>
    </div>
  </div>`;

  shell = {
    root: appEl,
    content: $('#content', appEl),
    outlet: $('#page-outlet', appEl),
    notice: $('#global-notice', appEl),
  };

  applyI18n(shell.root);
  lastNoticeSig = '';
  bindShellEvents();
  updateShell();
}

function bindShellEvents() {
  if (shellEventsBound) return;
  shellEventsBound = true;
  appEl.addEventListener('click', (e) => {
    const nav = e.target.closest('.nav-item');
    if (nav) { navigateTo(nav.dataset.page); return; }
    if (e.target.closest('#tb-profile')) { navigateTo('Profiles'); return; }
    if (e.target.closest('#tb-lang')) { toggleLanguage(); return; }
    if (e.target.closest('#tb-theme')) { toggleTheme(); return; }
    if (e.target.closest('#tb-refresh')) { refreshFromKeyboard(e.target.closest('#tb-refresh')); return; }
    if (e.target.closest('#tb-reconnect')) { reconnect(e.target.closest('#tb-reconnect')); return; }
    const action = e.target.closest('[data-notice-action]');
    if (action) {
      if (action.dataset.noticeAction === 'refresh') refreshFromKeyboard(action);
      else if (action.dataset.noticeAction === 'reconnect') reconnect(action);
    }
  });
}

function statusInfo() {
  const d = state.device;
  if (d.isDemo) return { cls: 'dot--warning', text: t('status.demo') };
  if (!d.connected) return { cls: 'dot--danger', text: t('status.disconnected') };
  if (!d.hasDevice) return { cls: 'dot--warning', text: t('status.sleeping') };
  if (d.isReading) return { cls: 'dot--accent', text: t('status.reading') };
  if (!d.pageLoaded) return { cls: 'dot--warning', text: t('status.notLoaded') };
  if (!d.pageFresh) return { cls: 'dot--warning', text: t('status.cached') };
  switch (linkKind(state)) {
    case 'wired': return { cls: 'dot--success', text: t('status.usb') };
    case 'wireless': return { cls: 'dot--success', text: t('status.wireless') };
    case 'bluetooth': return { cls: 'dot--success', text: t('status.bluetooth') };
    default: return { cls: 'dot--success', text: t('status.live') };
  }
}

function updateShell() {
  if (!shell || !state) return;
  const d = state.device;
  const info = statusInfo();

  const deviceName = $('#tb-device-name', shell.root);
  if (deviceName) {
    deviceName.textContent = deviceTitle(state);
    deviceName.title = deviceTitle(state);
  }
  const tbDot = $('#tb-dot', shell.root);
  if (tbDot) tbDot.className = `dot ${info.cls}`;
  const tbLink = $('#tb-link', shell.root);
  if (tbLink) tbLink.textContent = info.text;

  const railDot = $('#rail-dot', shell.root);
  if (railDot) railDot.className = `dot ${info.cls}`;
  const railStatus = $('#rail-status-text', shell.root);
  if (railStatus) railStatus.textContent = info.text;
  const railDevice = $('#rail-device', shell.root);
  if (railDevice) {
    railDevice.textContent = d.isDemo ? state.profile.model : `${state.profile.model}${d.identity ? ' · ' + d.identity : ''}`;
    railDevice.title = state.profile.displayName || state.profile.model;
  }
  const railVersion = $('#rail-version', shell.root);
  if (railVersion) railVersion.textContent = `v${state.app.version}`;

  const chipName = $('#tb-profile-name', shell.root);
  if (chipName) chipName.textContent = profileName(state) || t('topbar.profileNone');
  const chip = $('#tb-profile', shell.root);
  if (chip) chip.classList.toggle('is-empty', !activeProfile(state));

  const langLabel = $('#tb-lang-label', shell.root);
  if (langLabel) langLabel.textContent = getLanguage() === 'ar' ? 'ع' : 'EN';
  const langBtn = $('#tb-lang', shell.root);
  if (langBtn) {
    langBtn.title = t('topbar.language');
    langBtn.setAttribute('aria-label', t('topbar.language'));
  }

  const themeBtn = $('#tb-theme', shell.root);
  if (themeBtn) {
    const theme = state.app.theme || 'Default';
    const iconName = theme === 'Dark' ? 'moon' : theme === 'Light' ? 'sun' : 'monitor';
    themeBtn.innerHTML = icon(iconName);
    const label = t('topbar.theme', { theme: themeName(theme) });
    themeBtn.title = label;
    themeBtn.setAttribute('aria-label', label);
  }

  const refreshBtn = $('#tb-refresh', shell.root);
  if (refreshBtn) {
    refreshBtn.disabled = refreshing;
    refreshBtn.classList.toggle('is-spinning', refreshing);
  }
  const reconnectBtn = $('#tb-reconnect', shell.root);
  if (reconnectBtn) {
    reconnectBtn.disabled = reconnecting;
    reconnectBtn.classList.toggle('is-spinning', reconnecting);
  }

  $$('.nav-item', shell.root).forEach((btn) => {
    const active = btn.dataset.page === currentPageId;
    btn.classList.toggle('is-active', active);
    if (active) btn.setAttribute('aria-current', 'page');
    else btn.removeAttribute('aria-current');
  });

  const notice = statusNotice(state);
  const sig = JSON.stringify(notice);
  if (sig !== lastNoticeSig && shell.notice) {
    lastNoticeSig = sig;
    shell.notice.innerHTML = noticeHtml(notice);
  }
}

function destroyPage() {
  if (pageInstance?.destroy) {
    try { pageInstance.destroy(); } catch (err) { console.error(err); }
  }
  pageInstance = null;
}

function mountPage(tag) {
  tag = normalizePage(tag);
  destroyPage();
  currentPageId = tag;
  lastNoticeSig = '';
  const outlet = $('#page-outlet', shell.root);
  const mod = PAGE_MODULES[tag] || PAGE_MODULES.Home;
  const ctx = {
    navigate: navigateTo,
    refresh: refreshFromKeyboard,
    reconnect,
  };
  try {
    pageInstance = mod.mount(outlet, ctx) || null;
  } catch (err) {
    console.error(err);
    pageInstance = null;
    outlet.innerHTML = `<div class="page"><div class="notice notice--error"><div class="notice-body">${esc(errorMessage(err))}</div></div></div>`;
  }
  if (pageInstance?.update) {
    try { pageInstance.update(state); } catch (err) { console.error(err); }
  }
  updateShell();
  shell.content?.scrollTo({ top: 0 });
  Promise.resolve(call('app.setPage', { page: tag })).catch((err) => console.error(err));
}

function navigateTo(tag) {
  tag = normalizePage(tag);
  if (!shell) { pendingHostPage = tag; return; }
  if (tag === currentPageId) return;
  mountPage(tag);
}

function rebuildForLanguage() {
  const keepPage = currentPageId;
  destroyPage();
  shell = null;
  lastNoticeSig = '';
  buildShell();
  mountPage(keepPage || 'Home');
}

async function toggleLanguage() {
  const next = getLanguage() === 'ar' ? 'en' : 'ar';
  try {
    await call('app.setLanguage', { language: next });
  } catch (err) {
    toast(errorMessage(err), 'error');
  }
}

async function toggleTheme() {
  if (!state) return;
  const current = resolvedTheme(state.app.theme);
  const next = current === 'dark' ? 'Light' : 'Dark';
  try {
    await call('app.setTheme', { theme: next });
  } catch (err) {
    toast(errorMessage(err), 'error');
  }
}

async function refreshFromKeyboard(button) {
  if (refreshing) return;
  refreshing = true;
  if (button) button.disabled = true;
  updateShell();
  try {
    const page = currentPageId || 'Home';
    await call('app.refresh', {
      force: true,
      fast: page !== 'Keymap' && page !== 'Macros',
      loadRgb: ['Home', 'Lighting', 'PerKey', 'Profiles', 'Music'].includes(page),
      loadMatrix: false,
    });
    if (pageInstance?.onRefresh) await pageInstance.onRefresh();
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    refreshing = false;
    updateShell();
  }
}

async function reconnect(button) {
  if (reconnecting) return;
  reconnecting = true;
  if (button) button.disabled = true;
  updateShell();
  try {
    const result = await call('app.reconnect');
    if (result && result.connected === false) toast(t('notice.notFound'), 'warning');
  } catch (err) {
    toast(errorMessage(err), 'error');
  } finally {
    reconnecting = false;
    updateShell();
  }
}

function applyState(next) {
  if (!next) return;
  const previousLanguage = state?.app?.language ?? null;
  state = next;
  const language = state.app.language === 'ar' ? 'ar' : 'en';
  setLanguage(language);
  applyTheme();

  if (!shell) {
    if (state.app.booting) {
      if (!bootVisible) renderBoot();
      return;
    }
    buildShell();
    const startPage = normalizePage(pendingHostPage || mockInitialPage || state.app.initialPage || state.app.lastPage);
    pendingHostPage = null;
    mountPage(startPage);
    return;
  }

  if (previousLanguage !== null && previousLanguage !== language) {
    rebuildForLanguage();
    return;
  }

  updateShell();
  if (pageInstance?.update) {
    try { pageInstance.update(state); } catch (err) { console.error(err); }
  }
  if (pendingHostPage) {
    const page = pendingHostPage;
    pendingHostPage = null;
    navigateTo(page);
  }
}

on('state', (next) => applyState(next));
on('navigate', (data) => {
  const page = normalizePage(data?.page);
  if (state && shell) navigateTo(page);
  else pendingHostPage = page;
});

window.addEventListener('unhandledrejection', (e) => {
  console.error(e.reason);
});

async function init() {
  setLanguage('en');
  renderBoot();
  try {
    const initial = await call('app.getState');
    if (initial) applyState(initial);
  } catch (err) {
    appEl.innerHTML = `<div class="boot"><div class="boot-mark">${brandMark()}</div>
      <div class="boot-title">${esc(t('app.name'))}</div>
      <div class="boot-sub">${esc(errorMessage(err))}</div></div>`;
  }
}

init();
