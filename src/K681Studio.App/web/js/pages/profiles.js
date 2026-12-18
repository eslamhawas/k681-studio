import { call } from '../bridge.js';
import { t } from '../i18n.js';
import { icon } from '../icons.js';
import {
  $, esc, toast, askText, confirmDialog, errorMessage, formatDate, linkKind,
} from '../util.js';

let root = null;
let current = null;
let els = {};
let rendered = false;
let selectedId = null;
let busy = false;
let notice = null; // {kind, icon, text}
let reloading = false;

export function mount(outlet, ctx) {
  root = document.createElement('div');
  root.className = 'page';
  outlet.appendChild(root);
  rendered = false;
  els = {};
  busy = false;
  reloading = false;
  Promise.resolve(call('profiles.refresh')).catch(() => { });
  Promise.resolve(call('app.refresh', { loadRgb: true, loadMatrix: true })).catch(() => { });
  return { update, destroy, onRefresh };
}

function destroy() {
  rendered = false;
  if (root) {
    root.remove();
    root = null;
  }
}

async function onRefresh() {
  reloading = true;
  paint(current);
  try {
    await call('profiles.refresh');
    await call('app.refresh', { loadRgb: true, loadMatrix: true });
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    reloading = false;
    if (current) paint(current);
  }
}

function update(state) {
  current = state;
  if (!rendered) render(state);
  validateSelection(state);
  paint(state);
}

function validateSelection(state) {
  const list = state.profiles || [];
  if (selectedId && list.some((p) => p.id === selectedId)) return;
  const active = list.find((p) => p.id === state.activeProfileId);
  selectedId = active?.id || list[0]?.id || null;
}

function setNotice(kind, text) {
  notice = text ? { kind, text } : null;
  paintNotice();
}

function paintNotice() {
  if (!els.notice) return;
  if (!notice) {
    els.notice.innerHTML = '';
    return;
  }
  const map = { success: 'success', warning: 'alert', error: 'error', info: 'info' };
  els.notice.innerHTML = `<div class="notice notice--${notice.kind}" role="status">${icon(map[notice.kind] || 'info', 'notice-icon')}<div class="notice-body">${esc(notice.text)}</div></div>`;
}

function summaryLine(p) {
  const parts = [t('profiles.summaryLighting')];
  if (p.rgbCaptured) parts.push(t('profiles.summaryRgb'));
  if (p.matricesCaptured) parts.push(t('profiles.summaryKeymap'));
  if (p.macrosCaptured) parts.push(t('profiles.summaryMacros'));
  return parts.join(' · ');
}

function render(state) {
  rendered = true;
  root.innerHTML = `
    <div class="page-head">
      <div>
        <h1 data-i18n="profiles.title">${esc(t('profiles.title'))}</h1>
        <p class="page-sub" data-i18n="profiles.subtitle">${esc(t('profiles.subtitle'))}</p>
      </div>
    </div>
    <div id="pf-notice"></div>
    <div class="profiles-grid">
      <section class="panel profile-list-panel" aria-label="${esc(t('profiles.listTitle'))}">
        <div class="panel-head" style="padding: 2px 4px 0; margin-bottom: 2px;">
          <div class="panel-title" data-i18n="profiles.listTitle">${esc(t('profiles.listTitle'))}</div>
          <button type="button" class="btn-icon" id="pf-reload" data-i18n-title="profiles.refresh" title="${esc(t('profiles.refresh'))}" aria-label="${esc(t('profiles.refresh'))}">${icon('refresh')}</button>
        </div>
        <div class="profile-list" id="pf-list" role="listbox" aria-label="${esc(t('profiles.listTitle'))}"></div>
        <div class="profile-list-footer">
          <button type="button" class="btn btn--primary btn--sm" id="pf-new">${icon('plus')}<span data-i18n="profiles.new">${esc(t('profiles.new'))}</span></button>
          <button type="button" class="btn btn--secondary btn--sm" id="pf-import">${icon('upload')}<span data-i18n="profiles.import">${esc(t('profiles.import'))}</span></button>
        </div>
      </section>

      <div class="profile-detail">
        <section class="panel" id="pf-detail-panel"></section>
        <section class="panel">
          <div class="panel-head" style="margin-bottom: 8px;">
            <div class="panel-title" data-i18n="profiles.backups">${esc(t('profiles.backups'))}</div>
          </div>
          <p class="hint">${esc(t('profiles.backupHint'))}</p>
          <div class="profile-actions" style="margin-top: 14px;">
            <button type="button" class="btn btn--secondary btn--sm" id="pf-backup">${icon('archive')}<span data-i18n="profiles.backupNow">${esc(t('profiles.backupNow'))}</span></button>
            <button type="button" class="btn btn--secondary btn--sm" id="pf-open-backups">${icon('folderOpen')}<span data-i18n="profiles.openBackups">${esc(t('profiles.openBackups'))}</span></button>
          </div>
          <p class="hint ltr" id="pf-backup-root" style="margin-top: 10px; overflow-wrap: anywhere;"></p>
        </section>
      </div>
    </div>
  `;

  els = {
    notice: $('#pf-notice', root),
    reload: $('#pf-reload', root),
    list: $('#pf-list', root),
    newBtn: $('#pf-new', root),
    importBtn: $('#pf-import', root),
    detail: $('#pf-detail-panel', root),
    backup: $('#pf-backup', root),
    openBackups: $('#pf-open-backups', root),
    backupRoot: $('#pf-backup-root', root),
  };

  bindEvents();
}

function bindEvents() {
  els.reload.addEventListener('click', () => { if (!reloading && !busy) onRefresh(); });
  els.list.addEventListener('click', (e) => {
    const row = e.target.closest('[data-profile-id]');
    if (!row) return;
    selectedId = row.dataset.profileId;
    if (notice?.kind === 'error') setNotice(null, '');
    if (current) paint(current);
  });
  els.newBtn.addEventListener('click', createProfile);
  els.importBtn.addEventListener('click', importProfile);
  els.backup.addEventListener('click', backupNow);
  els.openBackups.addEventListener('click', openBackups);
  els.detail.addEventListener('click', onDetailClick);
}

function selectedProfile(state) {
  return (state.profiles || []).find((p) => p.id === selectedId) || null;
}

function paint(state) {
  if (!root) return;
  paintNotice();
  paintList(state);
  paintDetail(state);
  els.newBtn.disabled = busy;
  els.importBtn.disabled = busy;
  els.reload.disabled = busy || reloading;
  els.reload.classList.toggle('is-spinning', reloading);
  els.backup.disabled = busy;
  els.openBackups.disabled = busy;
  els.backupRoot.textContent = state.app.backupRoot || '';
}

function paintList(state) {
  const list = state.profiles || [];
  if (!list.length) {
    els.list.innerHTML = `<div class="empty">
      <div class="empty-icon">${icon('folder')}</div>
      <div class="empty-title">${esc(t('profiles.emptyTitle'))}</div>
      <div class="empty-text">${esc(t('profiles.emptyText'))}</div>
    </div>`;
    return;
  }
  els.list.innerHTML = list.map((p) => `
    <button type="button" class="list-row ${p.id === selectedId ? 'is-selected' : ''}" role="option" aria-selected="${p.id === selectedId ? 'true' : 'false'}" data-profile-id="${esc(p.id)}">
      <span class="list-row-main">
        <span class="list-row-title" dir="auto">${esc(p.name)}</span>
        <span class="list-row-sub" style="display:block;">${esc(summaryLine(p))}</span>
      </span>
      ${p.id === state.activeProfileId ? `<span class="list-row-badge">${esc(t('profiles.activeShort'))}</span>` : ''}
    </button>`).join('');
}

function paintDetail(state) {
  const p = selectedProfile(state);
  const d = state.device;
  const deviceReady = !!d.page || !!d.isDemo;
  if (!p) {
    els.detail.innerHTML = `<div class="empty">
      <div class="empty-icon">${icon('folder')}</div>
      <div class="empty-title">${esc(t('profiles.emptyTitle'))}</div>
      <div class="empty-text">${esc(t('profiles.emptyText'))}</div>
    </div>`;
    return;
  }
  const active = p.id === state.activeProfileId;
  const wireless = linkKind(state) === 'wireless';
  const hasUsbOnly = p.matricesCaptured || p.rgbCaptured || p.macrosCaptured;
  const tags = [
    `<span class="tag tag--accent">${esc(t('profiles.summaryLighting'))}</span>`,
    p.rgbCaptured ? `<span class="tag">${esc(t('profiles.summaryRgb'))}</span>` : '',
    p.matricesCaptured ? `<span class="tag">${esc(t('profiles.summaryKeymap'))}</span>` : '',
    p.macrosCaptured ? `<span class="tag">${esc(t('profiles.summaryMacros'))}</span>` : '',
  ].filter(Boolean).join('');

  els.detail.innerHTML = `
    <div class="row-between" style="align-items: flex-start;">
      <div style="min-width: 0;">
        <div class="profile-name-big" dir="auto">${esc(p.name)}</div>
        <div class="profile-dates" style="margin-top: 4px;">${esc(t('profiles.dates', { created: formatDate(p.createdAt), modified: formatDate(p.modifiedAt) }))}</div>
      </div>
      ${active ? `<span class="tag tag--accent">${esc(t('profiles.active'))}</span>` : ''}
    </div>
    <div class="row wrap" style="gap: 6px; margin-top: 12px;">${tags}</div>
    ${(wireless && hasUsbOnly) ? `<div class="notice notice--warning" style="margin-top: 12px;">${icon('usb', 'notice-icon')}<div class="notice-body">${esc(t('profiles.wirelessNote'))}</div></div>` : ''}
    <div class="profile-actions" style="margin-top: 16px;">
      <button type="button" class="btn btn--primary" id="pf-apply" ${busy || !deviceReady ? 'disabled' : ''}>${icon('play')}<span data-i18n="profiles.apply">${esc(t('profiles.apply'))}</span></button>
      <button type="button" class="btn btn--secondary" id="pf-rename" ${busy ? 'disabled' : ''}>${icon('edit')}<span data-i18n="profiles.rename">${esc(t('profiles.rename'))}</span></button>
      <button type="button" class="btn btn--secondary" id="pf-export" ${busy ? 'disabled' : ''}>${icon('download')}<span data-i18n="profiles.export">${esc(t('profiles.export'))}</span></button>
      <button type="button" class="btn btn--danger" id="pf-delete" ${busy ? 'disabled' : ''}>${icon('trash')}<span data-i18n="common.delete">${esc(t('common.delete'))}</span></button>
    </div>
  `;
}

async function onDetailClick(e) {
  if (e.target.closest('#pf-apply')) return applyProfile();
  if (e.target.closest('#pf-rename')) return renameProfile();
  if (e.target.closest('#pf-export')) return exportProfile();
  if (e.target.closest('#pf-delete')) return deleteProfile();
}

async function createProfile() {
  if (!current || busy) return;
  const d = current.device;
  if (!d.page && !d.isDemo) {
    setNotice('error', t('profiles.needDevice'));
    toast(t('profiles.needDevice'), 'error');
    return;
  }
  const n = (current.profiles?.length || 0) + 1;
  const name = await askText({
    title: t('profiles.newTitle'),
    defaultValue: t('profiles.newDefault', { n }),
    placeholder: t('profiles.namePlaceholder'),
    confirmLabel: t('common.create'),
  });
  if (!name) return;
  busy = true;
  paint(current);
  try {
    const res = await call('profiles.create', { name });
    if (res?.id) selectedId = res.id;
    setNotice('success', t('profiles.created', { name: res?.name || name }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) paint(current);
  }
}

async function applyProfile() {
  if (!current || busy) return;
  const p = selectedProfile(current);
  if (!p) return;
  busy = true;
  paint(current);
  try {
    const res = await call('profiles.apply', { id: p.id });
    if (res?.partial) setNotice('warning', t('profiles.appliedPartial', { name: p.name }));
    else setNotice('success', t('profiles.applied', { name: p.name }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) paint(current);
  }
}

async function renameProfile() {
  if (!current || busy) return;
  const p = selectedProfile(current);
  if (!p) return;
  const name = await askText({
    title: t('profiles.renameTitle'),
    defaultValue: p.name,
    placeholder: t('profiles.namePlaceholder'),
    confirmLabel: t('common.save'),
  });
  if (!name) return;
  busy = true;
  paint(current);
  try {
    await call('profiles.rename', { id: p.id, name });
    setNotice('success', t('profiles.renamed', { name }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) paint(current);
  }
}

async function deleteProfile() {
  if (!current || busy) return;
  const p = selectedProfile(current);
  if (!p) return;
  const ok = await confirmDialog({
    title: t('profiles.deleteTitle'),
    text: t('profiles.deleteText', { name: p.name }),
    confirmLabel: t('common.delete'),
    cancelLabel: t('common.cancel'),
    danger: true,
  });
  if (!ok) return;
  busy = true;
  paint(current);
  try {
    await call('profiles.delete', { id: p.id });
    selectedId = null;
    setNotice('success', t('profiles.deleted'));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) {
      validateSelection(current);
      paint(current);
    }
  }
}

async function exportProfile() {
  if (!current || busy) return;
  const p = selectedProfile(current);
  if (!p) return;
  busy = true;
  paint(current);
  try {
    const res = await call('profiles.export', { id: p.id });
    if (!res?.canceled && res?.path) setNotice('success', t('profiles.exported', { path: res.path }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) paint(current);
  }
}

async function importProfile() {
  if (!current || busy) return;
  busy = true;
  paint(current);
  try {
    const res = await call('profiles.import');
    if (!res?.canceled && res) {
      if (res.id) selectedId = res.id;
      setNotice('success', t('profiles.imported', { name: res.name || '' }));
    }
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
    if (current) {
      validateSelection(current);
      paint(current);
    }
  }
}

async function backupNow() {
  if (!current || busy) return;
  busy = true;
  paint(current);
  try {
    const res = await call('profiles.backup');
    if (!res?.path) setNotice('warning', t('profiles.backupUnavailable'));
    else setNotice('success', t('profiles.backupSaved', { path: res.path }));
  } catch (err) {
    setNotice('error', errorMessage(err));
  } finally {
    busy = false;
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
