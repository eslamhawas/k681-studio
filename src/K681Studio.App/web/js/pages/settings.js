import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import { $, esc, toast, errorMessage, sleepLabel } from '../util.js';

let root = null;
let current = null;
let els = {};
let rendered = false;
let notice = null;
let busyBackup = false;

export function mount(outlet, ctx) {
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  busyBackup = false;
  notice = null;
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

function setNotice(kind, text) {
  notice = text ? { kind, text } : null;
  paintNotice();
}

function paintNotice() {
  if (!els.notice) return;
  if (!notice) { els.notice.innerHTML = ''; return; }
  const map = { success: 'success', warning: 'alert', error: 'error', info: 'info' };
  els.notice.innerHTML = `<div class="notice notice--${notice.kind}" role="status">${icon(map[notice.kind] || 'info', 'notice-icon')}<div class="notice-body">${esc(notice.text)}</div></div>`;
}

function render(state) {
  rendered = true;
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="settings.title">${esc(t('settings.title'))}</h1>
        <p class="page-sub" data-i18n="settings.subtitle">${esc(t('settings.subtitle'))}</p>
      </div>
    </div>
    <div id="st-notice"></div>
    <div class="settings-grid">
      <section class="panel settings-panel">
        <div class="panel-title" data-i18n="settings.appearance">${esc(t('settings.appearance'))}</div>
        <div class="field">
          <label class="field-label" for="st-language" data-i18n="settings.language">${esc(t('settings.language'))}</label>
          <div class="select-wrap">
            <select class="select" id="st-language">
              <option value="en">English</option>
              <option value="ar">العربية</option>
            </select>
            ${icon('chevronDown', 'select-chevron')}
          </div>
        </div>
        <div class="field">
          <label class="field-label" for="st-theme" data-i18n="settings.theme">${esc(t('settings.theme'))}</label>
          <div class="select-wrap">
            <select class="select" id="st-theme">
              <option value="Default" data-i18n="settings.themeSystem">${esc(t('settings.themeSystem'))}</option>
              <option value="Dark" data-i18n="settings.themeDark">${esc(t('settings.themeDark'))}</option>
              <option value="Light" data-i18n="settings.themeLight">${esc(t('settings.themeLight'))}</option>
            </select>
            ${icon('chevronDown', 'select-chevron')}
          </div>
        </div>
      </section>

      <section class="panel settings-panel">
        <div class="panel-title" data-i18n="settings.behavior">${esc(t('settings.behavior'))}</div>
        <div class="setting-row">
          <div class="setting-copy"><div class="setting-title" data-i18n="settings.startWithWindows">${esc(t('settings.startWithWindows'))}</div></div>
          <div class="setting-control"><label class="switch"><input type="checkbox" id="st-startup" aria-label="${esc(t('settings.startWithWindows'))}" /><span class="switch-ui"></span></label></div>
        </div>
        <div class="setting-row">
          <div class="setting-copy"><div class="setting-title" data-i18n="settings.startMinimized">${esc(t('settings.startMinimized'))}</div></div>
          <div class="setting-control"><label class="switch"><input type="checkbox" id="st-startmin" aria-label="${esc(t('settings.startMinimized'))}" /><span class="switch-ui"></span></label></div>
        </div>
        <div class="setting-row">
          <div class="setting-copy"><div class="setting-title" data-i18n="settings.closeToTray">${esc(t('settings.closeToTray'))}</div></div>
          <div class="setting-control"><label class="switch"><input type="checkbox" id="st-tray" aria-label="${esc(t('settings.closeToTray'))}" /><span class="switch-ui"></span></label></div>
        </div>
        <div class="setting-row">
          <div class="setting-copy"><div class="setting-title" data-i18n="settings.autoConnect">${esc(t('settings.autoConnect'))}</div></div>
          <div class="setting-control"><label class="switch"><input type="checkbox" id="st-autoconnect" aria-label="${esc(t('settings.autoConnect'))}" /><span class="switch-ui"></span></label></div>
        </div>
      </section>

      <section class="panel settings-panel">
        <div class="panel-title" data-i18n="settings.device">${esc(t('settings.device'))}</div>
        <div class="field">
          <label class="field-label" for="st-sleep" data-i18n="common.sleep">${esc(t('common.sleep'))}</label>
          <div class="select-wrap">
            <select class="select" id="st-sleep">
              ${(state.profile.sleep || []).map((s) => `<option value="${s.index}">${esc(sleepLabel(s.seconds))}</option>`).join('')}
            </select>
            ${icon('chevronDown', 'select-chevron')}
          </div>
        </div>
        <p class="hint" id="st-model"></p>
        <p class="hint" id="st-battery"></p>
      </section>

      <section class="panel settings-panel">
        <div class="panel-title" data-i18n="settings.backups">${esc(t('settings.backups'))}</div>
        <p class="hint" data-i18n="settings.backupHint">${esc(t('settings.backupHint'))}</p>
        <div class="row wrap" style="gap: 8px;">
          <button type="button" class="btn btn--primary btn--sm" id="st-backup">${icon('archive')}<span data-i18n="settings.backupNow">${esc(t('settings.backupNow'))}</span></button>
          <button type="button" class="btn btn--secondary btn--sm" id="st-open-backups">${icon('folderOpen')}<span data-i18n="settings.openFolder">${esc(t('settings.openFolder'))}</span></button>
        </div>
        <p class="hint ltr" id="st-backup-path" style="overflow-wrap: anywhere;"></p>
      </section>

      <section class="panel about-panel">
        <div class="about-grid">
          <div style="min-width: 0;">
            <div class="panel-title" style="margin-bottom: 6px;" data-i18n="settings.about">${esc(t('settings.about'))}</div>
            <p class="hint" data-i18n="settings.aboutText">${esc(t('settings.aboutText'))}</p>
          </div>
          <div class="about-version ltr" id="st-version"></div>
        </div>
      </section>
    </div>
  `;

  els = {
    notice: $('#st-notice', root),
    language: $('#st-language', root),
    theme: $('#st-theme', root),
    startup: $('#st-startup', root),
    startMin: $('#st-startmin', root),
    tray: $('#st-tray', root),
    autoConnect: $('#st-autoconnect', root),
    sleep: $('#st-sleep', root),
    model: $('#st-model', root),
    battery: $('#st-battery', root),
    backup: $('#st-backup', root),
    openBackups: $('#st-open-backups', root),
    backupPath: $('#st-backup-path', root),
    version: $('#st-version', root),
  };

  bindEvents();
}

function bindEvents() {
  els.language.addEventListener('change', () => updateSettings({ language: els.language.value }));
  els.theme.addEventListener('change', () => updateSettings({ theme: els.theme.value }));
  els.startup.addEventListener('change', () => updateSettings({ startup: els.startup.checked }));
  els.startMin.addEventListener('change', () => updateSettings({ startMinimized: els.startMin.checked }));
  els.tray.addEventListener('change', () => updateSettings({ closeToTray: els.tray.checked }));
  els.autoConnect.addEventListener('change', () => updateSettings({ autoConnect: els.autoConnect.checked }));
  els.sleep.addEventListener('change', setSleep);
  els.backup.addEventListener('click', backupNow);
  els.openBackups.addEventListener('click', openBackups);
}

async function updateSettings(patch) {
  try {
    await call('settings.update', { patch });
  } catch (err) {
    toast(errorMessage(err), 'error');
    if (current) paint(current);
  }
}

async function setSleep() {
  const idx = Number(els.sleep.value);
  try {
    await call('device.setSleep', { index: idx });
    setNotice('success', t('settings.sleepUpdated'));
  } catch (err) {
    setNotice('error', errorMessage(err));
    if (current) paint(current);
  }
}

async function backupNow() {
  if (busyBackup) return;
  busyBackup = true;
  paint(current);
  try {
    const res = await call('app.backup', { includeMacros: false });
    if (!res?.path) setNotice('warning', t('settings.backupUnavailable'));
    else setNotice('success', t('settings.backupSaved', { path: res.path }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busyBackup = false;
    if (current) paint(current);
  }
}

async function openBackups() {
  try {
    await call('app.openBackupFolder');
  } catch (err) {
    setNotice('error', errorMessage(err));
  }
}

function batteryNote(state) {
  const d = state.device;
  if (!d.isDemo && d.connected && d.batteryPercent >= 0) {
    const flags = Number(d.batteryFlags || 0).toString(16).toUpperCase().padStart(2, '0');
    return { kind: 'known', text: t('settings.batteryKnown', { percent: d.batteryPercent, flags }) };
  }
  if (d.isDemo) return { kind: 'demo', text: t('settings.batteryDemo') };
  if (d.connected && d.bluetooth && !d.pageLoaded) return { kind: 'bt', text: t('settings.batteryBluetooth') };
  return { kind: 'none', text: t('settings.batteryNone') };
}

function paint(state) {
  if (!root) return;
  paintNotice();
  const app = state.app;
  const d = state.device;

  els.language.value = app.language === 'ar' ? 'ar' : 'en';
  els.theme.value = ['Default', 'Dark', 'Light'].includes(app.theme) ? app.theme : 'Default';
  els.startup.checked = !!app.startupEnabled;
  els.startMin.checked = !!app.startMinimized;
  els.tray.checked = !!app.closeToTray;
  els.autoConnect.checked = !!app.autoConnect;

  const canEditSleep = !d.isDemo && d.connected && d.hasDevice && !!d.page;
  els.sleep.disabled = !canEditSleep;
  if (d.page) els.sleep.value = String(d.page.sleepIndex ?? 0);

  els.model.textContent = t('settings.model', { model: state.profile.displayName || state.profile.model });
  const battery = batteryNote(state);
  els.battery.textContent = battery.text;

  els.backup.disabled = busyBackup;
  els.backupPath.textContent = app.backupRoot || '';
  els.version.textContent = t('settings.version', { version: app.version });
}
