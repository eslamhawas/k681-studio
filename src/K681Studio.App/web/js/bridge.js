import { PROFILE_DATA } from './profile-data.js';

const hasWebView = typeof window !== 'undefined' && !!window.chrome?.webview;
const listeners = new Map();

function emit(type, data) {
  const set = listeners.get(type);
  if (!set) return;
  for (const fn of Array.from(set)) {
    try { fn(data); } catch (err) { console.error(err); }
  }
}

export function on(type, fn) {
  if (!listeners.has(type)) listeners.set(type, new Set());
  listeners.get(type).add(fn);
  return () => listeners.get(type)?.delete(fn);
}

/* ------------------------------------------------------------------ */
/* Real WebView2 transport                                             */
/* ------------------------------------------------------------------ */

let seq = 1;
const pending = new Map();

if (hasWebView) {
  window.chrome.webview.addEventListener('message', (event) => {
    let msg = event.data;
    if (typeof msg === 'string') {
      try { msg = JSON.parse(msg); } catch { return; }
    }
    if (!msg || typeof msg !== 'object') return;
    if (msg.type === 'result') {
      const entry = pending.get(msg.id);
      if (!entry) return;
      pending.delete(msg.id);
      if (msg.ok) entry.resolve(msg.data);
      else entry.reject(new Error(msg.error || 'Request failed.'));
    } else if (msg.type === 'event') {
      emit(msg.event, msg.data);
    }
  });
}

export function call(method, args = {}) {
  if (!hasWebView) return mockCall(method, args);
  return new Promise((resolve, reject) => {
    const id = seq++;
    pending.set(id, { resolve, reject });
    try {
      window.chrome.webview.postMessage({ id, method, args });
    } catch (err) {
      pending.delete(id);
      reject(err);
    }
  });
}

export function isMock() {
  return !hasWebView;
}

export function mockQuery(name) {
  try { return new URLSearchParams(location.search).get(name); } catch { return null; }
}

/* ------------------------------------------------------------------ */
/* Browser mock (for `?mock=1` / opening index.html in a browser)      */
/* ------------------------------------------------------------------ */

const KEYBOARD_TABLE =
  '0x04 A,0x05 B,0x06 C,0x07 D,0x08 E,0x09 F,0x0A G,0x0B H,0x0C I,0x0D J,0x0E K,0x0F L,0x10 M,0x11 N,0x12 O,0x13 P,0x14 Q,0x15 R,0x16 S,0x17 T,0x18 U,0x19 V,0x1A W,0x1B X,0x1C Y,0x1D Z,' +
  '0x1E 1,0x1F 2,0x20 3,0x21 4,0x22 5,0x23 6,0x24 7,0x25 8,0x26 9,0x27 0,0x28 Enter,0x29 Esc,0x2A Backspace,0x2B Tab,0x2C Space,0x2D -,0x2E =,0x2F [,0x30 ],0x31 \\,0x33 ;,0x34 \',0x35 `,0x36 ,,0x37 .,0x38 /,' +
  '0x39 CapsLock,0x3A F1,0x3B F2,0x3C F3,0x3D F4,0x3E F5,0x3F F6,0x40 F7,0x41 F8,0x42 F9,0x43 F10,0x44 F11,0x45 F12,0x46 PrintScreen,0x47 ScrollLock,0x48 Pause,0x49 Insert,0x4A Home,0x4B PageUp,0x4C Delete,0x4D End,0x4E PageDown,0x4F Right,0x50 Left,0x51 Down,0x52 Up,' +
  '0xE0 Left Ctrl,0xE1 Left Shift,0xE2 Left Alt,0xE3 Left Win,0xE4 Right Ctrl,0xE5 Right Shift,0xE6 Right Alt,0xE7 Right Win,0xFA Fn';

const MEDIA_TABLE =
  '0x006F Brightness +,0x0070 Brightness -,0x0071 Auto Brightness,0x00E9 Volume +,0x00EA Volume -,0x00E2 Mute,0x00B5 Next Track,0x00B6 Previous Track,0x00CD Play / Pause,0x00B7 Stop,0x00B3 Fast Forward,0x00B4 Rewind,' +
  '0x018A Email,0x0192 Calculator,0x0194 My Computer,0x0196 Media Player,0x0197 Browser,0x019C Favorites,0x0221 Search,0x0223 Home,0x0224 Back,0x0225 Forward,0x0227 Refresh,0x0183 Settings';

const COMMAND_TABLE =
  '1 Close Window,2 Lock Computer,3 Run,4 Show Desktop,5 Zoom In,6 Zoom Out,7 Task Manager,8 Undo,9 Save,11 Lock Win,12 Lock Keyboard,13 Reset Keyboard';

const BUILTIN_TABLE =
  '0x01 Lock Win,0x08 2.4G Channel,0x0A Game Mode,0x0C Show Battery,0x18 Windows Mode,0x19 Android Mode,0x1A macOS Mode,0x1B Linux Mode,0x1D Knob / Mode Key';

function parseTable(table) {
  return table.split(',').map((entry) => {
    const idx = entry.indexOf(' ');
    const raw = entry.slice(0, idx).trim();
    const label = entry.slice(idx + 1).trim();
    const value = raw.startsWith('0x') ? parseInt(raw, 16) : parseInt(raw, 10);
    return { label, value };
  });
}

const KEY_OPTIONS = parseTable(KEYBOARD_TABLE);
const MEDIA_OPTIONS = parseTable(MEDIA_TABLE);
const COMMAND_OPTIONS = parseTable(COMMAND_TABLE);
const BUILTIN_OPTIONS = parseTable(BUILTIN_TABLE);
const MOUSE_OPTIONS = [{ label: 'Left', value: 1 }, { label: 'Right', value: 2 }, { label: 'Middle', value: 4 }];
const MACRO_OPTIONS = Array.from({ length: 34 }, (_, i) => ({ label: `Macro ${i + 1}`, value: i + 1 }));
const EMPTY_OPTIONS = [{ label: 'Empty', value: 0 }];

const MOCK_CATALOG = {
  categories: [
    { kind: 'key', options: KEY_OPTIONS },
    { kind: 'media', options: MEDIA_OPTIONS },
    { kind: 'command', options: COMMAND_OPTIONS },
    { kind: 'builtin', options: BUILTIN_OPTIONS },
    { kind: 'mouse', options: MOUSE_OPTIONS },
    { kind: 'macro', options: MACRO_OPTIONS },
    { kind: 'empty', options: EMPTY_OPTIONS },
  ],
};

const OEM_EFFECT_UIS = [1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 12, 13, 15, 16, 17, 19, 20];
const MOCK_URL = typeof location !== 'undefined' ? new URLSearchParams(location.search) : new URLSearchParams();
const MOCK_SCENARIO = MOCK_URL.get('state') || 'demo';
const MOCK_PROFILES = MOCK_URL.get('profiles') !== '0';

function buildDemoRgb() {
  const rgb = PROFILE_DATA.keys.map(() => [0, 0, 0]);
  for (const i of [0, 9, 14, 15, 21, 83, 88, 89, 95]) {
    if (i < rgb.length) rgb[i] = [255, 0, 0];
  }
  return rgb;
}

function buildWaveRgb() {
  const rgb = PROFILE_DATA.keys.map(() => [0, 0, 0]);
  const count = PROFILE_DATA.keys.length;
  PROFILE_DATA.keys.forEach((key, order) => {
    if (key.index >= rgb.length) return;
    const hue = (order / count) * 330;
    const [r, g, b] = hsvToRgbLocal(hue, 0.78, 0.95);
    rgb[key.index] = [r, g, b];
  });
  return rgb;
}

function hsvToRgbLocal(h, s, v) {
  h = ((h % 360) + 360) % 360;
  const c = v * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = v - c;
  let r = 0, g = 0, b = 0;
  if (h < 60) [r, g, b] = [c, x, 0];
  else if (h < 120) [r, g, b] = [x, c, 0];
  else if (h < 180) [r, g, b] = [0, c, x];
  else if (h < 240) [r, g, b] = [0, x, c];
  else if (h < 300) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  return [Math.round((r + m) * 255), Math.round((g + m) * 255), Math.round((b + m) * 255)];
}

function basePage() {
  return {
    effect: 2,
    custom: false,
    effectUi: 2,
    effectName: 'Respire',
    brightness: 3,
    speed: 2,
    color: 0,
    customBrightness: 4,
    sleepHw: 10,
    sleepIndex: 5,
  };
}

function buildInitialMockState() {
  const sleepHw = [2, 3, 4, 6, 8, 10, 20, 30, 40];
  const device = {
    connected: false,
    isDemo: true,
    isReading: false,
    linkKind: 'demo',
    wired: false,
    wireless: false,
    bluetooth: false,
    hasDevice: false,
    idle: false,
    identity: 'DEMO',
    powerSource: 'demo',
    batteryPercent: 82,
    batteryFlags: 0,
    error: '',
    supportsWrites: false,
    canWrite: true,
    canWriteLighting: true,
    pageLoaded: true,
    pageFresh: true,
    page: { ...basePage(), effect: 11, effectUi: 11, effectName: 'Reaction', brightness: 4, speed: 0, color: 7, sleepHw: 6, sleepIndex: 3 },
    rgb: buildDemoRgb(),
  };

  if (MOCK_SCENARIO === 'wired') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'wired', wired: true, hasDevice: true,
      identity: 'BA', powerSource: 'usb', batteryPercent: -1, batteryFlags: 0,
      supportsWrites: true, canWrite: true, canWriteLighting: true,
      page: { ...basePage(), effect: 2, effectUi: 2, effectName: 'Respire', brightness: 3, speed: 2, color: 2 },
      rgb: buildWaveRgb(),
    });
  } else if (MOCK_SCENARIO === 'wireless') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'wireless', wireless: true, hasDevice: true,
      identity: 'BA', powerSource: 'wireless-link', batteryPercent: -1,
      canWrite: false, supportsWrites: false, canWriteLighting: true,
      page: { ...basePage(), effect: 4, effectUi: 4, effectName: 'Flash away', brightness: 3, speed: 2, color: 1 },
      rgb: null,
    });
  } else if (MOCK_SCENARIO === 'bluetooth') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'bluetooth', bluetooth: true, hasDevice: true,
      identity: 'BA', powerSource: 'bluetooth', batteryPercent: -1,
      canWrite: false, supportsWrites: false, canWriteLighting: true,
      page: { ...basePage(), effect: 8, effectUi: 8, effectName: 'Stars twinkle', brightness: 2, speed: 1, color: 7, sleepHw: 20, sleepIndex: 6 },
      rgb: null,
    });
  } else if (MOCK_SCENARIO === 'cached') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'wired', wired: true, hasDevice: true,
      identity: 'BA', powerSource: 'usb', batteryPercent: -1,
      supportsWrites: true, canWrite: true, canWriteLighting: true, pageFresh: false,
      page: { ...basePage(), effect: 1, effectUi: 1, effectName: 'Fixed on', brightness: 2, speed: 0, color: 0 },
      rgb: buildWaveRgb(),
    });
  } else if (MOCK_SCENARIO === 'idle') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'bluetooth', bluetooth: true, hasDevice: false, idle: true,
      powerSource: 'bluetooth', batteryPercent: -1, canWrite: false, canWriteLighting: false,
      pageLoaded: false, pageFresh: false, page: null, rgb: null,
    });
  } else if (MOCK_SCENARIO === 'notloaded') {
    Object.assign(device, {
      connected: true, isDemo: false, linkKind: 'wired', wired: true, hasDevice: true,
      powerSource: 'usb', batteryPercent: -1, canWrite: true, canWriteLighting: false,
      pageLoaded: false, pageFresh: false, page: null, rgb: null,
    });
  } else if (MOCK_SCENARIO === 'notfound') {
    Object.assign(device, {
      connected: false, isDemo: false, linkKind: 'offline', hasDevice: false,
      identity: '', powerSource: '', batteryPercent: -1, canWrite: false, canWriteLighting: false,
      pageLoaded: false, pageFresh: false, page: null, rgb: null,
    });
  }

  const langParam = MOCK_URL.get('lang');
  const themeParam = MOCK_URL.get('theme');
  const theme = themeParam === 'light' ? 'Light' : themeParam === 'dark' ? 'Dark' : themeParam === 'system' ? 'Default' : 'Dark';

  const now = Date.now();
  const profiles = MOCK_PROFILES ? [
    {
      id: 'p-ember', name: 'Evening Ember', active: true, createdAt: new Date(now - 86400000 * 12).toISOString(),
      modifiedAt: new Date(now - 86400000 * 2).toISOString(), matricesCaptured: true, rgbCaptured: true, macrosCaptured: false,
    },
    {
      id: 'p-draft', name: 'Studio Draft', active: false, createdAt: new Date(now - 86400000 * 4).toISOString(),
      modifiedAt: new Date(now - 86400000 * 1).toISOString(), matricesCaptured: true, rgbCaptured: false, macrosCaptured: true,
    },
  ] : [];

  return {
    app: {
      version: '1.5.0',
      booting: false,
      language: langParam === 'ar' ? 'ar' : 'en',
      theme,
      startupEnabled: false,
      startMinimized: false,
      closeToTray: true,
      autoConnect: true,
      knobDoublePress: true,
      knobSinglePressMutes: true,
      knobMediaAutoExit: true,
      knobMediaTimeoutSeconds: 60,
      knobDoublePressWindowMs: 300,
      backupRoot: 'C:\\Users\\You\\AppData\\Local\\K681Studio\\Backups',
      profileRoot: 'C:\\Users\\You\\AppData\\Local\\K681Studio\\Profiles',
      lastPage: 'Dashboard',
      activePage: 'Dashboard',
    },
    profile: {
      model: PROFILE_DATA.model,
      displayName: PROFILE_DATA.displayName,
      layerCount: PROFILE_DATA.layerCount,
      rgbSlots: PROFILE_DATA.rgbSlots,
      matrixSlots: PROFILE_DATA.matrixSlots,
      layoutWidth: null,
      layoutHeight: null,
      sleep: PROFILE_DATA.sleep,
      keys: PROFILE_DATA.keys,
      effects: PROFILE_DATA.effects.filter((e) => OEM_EFFECT_UIS.includes(e.ui)),
      colors: PROFILE_DATA.colors,
    },
    device,
    profiles,
    activeProfileId: profiles.find((p) => p.active)?.id ?? null,
    knob: {
      running: true,
      mediaMode: false,
      autoExit: true,
      timeoutSeconds: 60,
      doublePressWindowMs: 300,
      singlePressMutes: true,
      doublePress: true,
    },
    music: {
      running: false,
      style: 1,
      gain: 1,
      smoothness: 2,
      baseHue: null,
      canRun: device.isDemo || device.wired,
    },
    _sleepHw: sleepHw,
  };
}

const mock = {
  state: buildInitialMockState(),
  macros: [
    {
      name: 'Demo macro',
      steps: [
        { kind: 0, delayMs: 0, press: true, usage: 0x04, keyName: 'A', kindName: 'Press' },
        { kind: 0, delayMs: 80, press: false, usage: 0x04, keyName: 'A', kindName: 'Release' },
      ],
    },
  ],
  keymaps: {},
  musicTimer: null,
  frameTick: 0,
  nextProfile: 3,
};

function mockSnapshot() {
  const { _sleepHw, ...rest } = mock.state;
  return JSON.parse(JSON.stringify(rest));
}

let broadcastQueued = false;
function broadcast() {
  if (broadcastQueued) return;
  broadcastQueued = true;
  queueMicrotask(() => {
    broadcastQueued = false;
    emit('state', mockSnapshot());
  });
}

function refreshDerived() {
  const s = mock.state;
  const d = s.device;
  if (d.isDemo) {
    d.canWrite = true;
    d.canWriteLighting = true;
    d.supportsWrites = false;
  } else {
    d.wired = d.linkKind === 'wired';
    d.wireless = d.linkKind === 'wireless';
    d.bluetooth = d.linkKind === 'bluetooth';
    d.canWrite = d.wired;
    d.supportsWrites = d.wired;
    d.canWriteLighting = d.hasDevice && d.pageLoaded;
    d.idle = d.connected && d.bluetooth && !d.hasDevice;
  }
  if (d.page) {
    d.pageLoaded = true;
    d.page.effectUi = d.page.custom || d.page.effect === 19 ? 19 : d.page.effect === 0 ? 20 : d.page.effect;
  } else {
    d.pageLoaded = false;
  }
  s.music.canRun = d.isDemo || (d.connected && d.wired && d.hasDevice);
  s.app.activePage = s.app.activePage;
  for (const p of s.profiles) p.active = p.id === s.activeProfileId;
}

function mockKeymap(layer) {
  const s = mock.state;
  const d = s.device;
  const wired = d.isDemo || d.wired;
  const key = `layer-${layer}`;
  if (mock.keymaps[key]) return JSON.parse(JSON.stringify(mock.keymaps[key]));

  if (!d.isDemo && !d.connected) {
    return { layer, available: false, canAssign: false, reason: 'no-device', labels: {}, bindings: {} };
  }
  if (!d.isDemo && d.bluetooth) {
    return { layer, available: false, canAssign: false, reason: 'bluetooth-unsupported', labels: {}, bindings: {} };
  }
  if (!d.isDemo && layer > 0 && !wired) {
    return { layer, available: false, canAssign: false, reason: 'layer-usb-only', labels: {}, bindings: {} };
  }

  const labels = {};
  const bindings = {};
  for (const k of s.profile.keys) {
    if (k.w === 0) { bindings[k.index] = k.index === 90 ? 'Knob / Mode Key' : k.label; continue; }
    bindings[k.index] = k.label;
  }
  if (layer === 1) {
    const byK = new Map(s.profile.keys.map((k) => [k.index + 1, k]));
    const kMap = new Map();
    s.profile.keys.forEach((k) => { /* index to key number not exposed; approximate by order */ });
    // The profile keys are sorted by index in profile-data; use their order for FN1's k numbers.
    const ordered = [...s.profile.keys].sort((a, b) => a.index - b.index);
    PROFILE_DATA.fn1.forEach((fn) => {
      const target = ordered.find((k) => k.index === fn.k - 1) || ordered[fn.k - 1];
      if (!target) return;
      const code = fn.action?.[2] ?? 0;
      const consumer = MEDIA_OPTIONS.find((o) => o.value === (code & 0xFFFF))?.label || 'Media';
      labels[target.index] = consumer;
      bindings[target.index] = consumer;
    });
  }
  const result = { layer, available: true, canAssign: wired, reason: null, labels, bindings };
  mock.keymaps[key] = result;
  return JSON.parse(JSON.stringify(result));
}

function tick() {
  return new Promise((resolve) => setTimeout(resolve, 6));
}

async function mockCall(method, args = {}) {
  await tick();
  const s = mock.state;
  const d = s.device;
  const a = args || {};

  switch (method) {
    case 'app.getState':
      return mockSnapshot();
    case 'app.setBooting':
      s.app.booting = !!a.value;
      broadcast();
      return null;
    case 'app.refresh': {
      if (d.isDemo) { broadcast(); return null; }
      if (!d.connected || !d.hasDevice) { d.error = ''; broadcast(); return null; }
      d.error = '';
      d.pageFresh = true;
      if (!d.page) {
        d.page = { ...basePage(), effect: 2, effectUi: 2, effectName: 'Respire', brightness: 3, speed: 2, color: 0 };
      }
      if (a.loadRgb && d.linkKind !== 'bluetooth' && !d.rgb) d.rgb = buildWaveRgb();
      refreshDerived();
      broadcast();
      return null;
    }
    case 'app.reconnect': {
      if (MOCK_SCENARIO === 'notfound' || MOCK_SCENARIO === 'idle') {
        refreshDerived();
        broadcast();
        return { connected: false };
      }
      broadcast();
      return { connected: d.connected };
    }
    case 'app.backup':
      return { path: d.isDemo ? null : `${s.app.backupRoot}\\snapshot-mock.json` };
    case 'app.openBackupFolder':
    case 'app.openDataFolder':
    case 'app.openLogs':
      return null;
    case 'app.openMain':
    case 'app.exit':
      return null;
    case 'app.setLanguage':
      if (a.language !== 'en' && a.language !== 'ar') throw new Error('Unsupported language.');
      s.app.language = a.language;
      broadcast();
      return null;
    case 'app.setTheme':
      if (!['Default', 'Dark', 'Light'].includes(a.theme)) throw new Error('Unsupported theme.');
      s.app.theme = a.theme;
      broadcast();
      return null;
    case 'app.setPage': {
      const page = a.page || 'Home';
      const leavingMusic = s.app.activePage === 'Music' && page !== 'Music';
      s.app.activePage = page;
      s.app.lastPage = page === 'Home' ? 'Dashboard' : page;
      if (leavingMusic && s.music.running) {
        mockStopMusic();
        broadcast();
      }
      return null;
    }
    case 'flyout.resize':
      return null;

    case 'device.setEffect': {
      if (!d.page) throw new Error('The keyboard configuration is not loaded.');
      const ui = Number(a.ui);
      const effect = s.profile.effects.find((e) => e.ui === ui);
      if (!effect) return null;
      if (effect.off) { d.page.effect = 0; d.page.custom = false; }
      else if (effect.custom) { d.page.effect = 19; d.page.custom = true; }
      else { d.page.effect = ui; d.page.custom = false; }
      refreshDerived();
      broadcast();
      return null;
    }
    case 'device.setBrightnessFast':
    case 'device.setBrightness': {
      if (!d.page) throw new Error('The keyboard configuration is not loaded.');
      const value = Math.max(0, Math.min(4, Math.round(Number(a.value))));
      d.page.brightness = value;
      if (d.page.custom) d.page.customBrightness = value;
      broadcast();
      return null;
    }
    case 'device.setSpeed': {
      if (!d.page) throw new Error('The keyboard configuration is not loaded.');
      d.page.speed = Math.max(0, Math.min(4, Math.round(Number(a.value))));
      broadcast();
      return null;
    }
    case 'device.setColor': {
      if (!d.page) throw new Error('The keyboard configuration is not loaded.');
      d.page.color = Math.max(0, Math.min(7, Math.round(Number(a.index))));
      broadcast();
      return null;
    }
    case 'device.setSleep': {
      if (!d.page) throw new Error('The keyboard configuration is not loaded.');
      const idx = Math.max(0, Math.min(s._sleepHw.length - 1, Math.round(Number(a.index))));
      d.page.sleepIndex = idx;
      d.page.sleepHw = s._sleepHw[idx];
      broadcast();
      return null;
    }

    case 'perkey.write': {
      if (!d.isDemo && !d.wired) throw new Error('Writing colors requires the USB cable.');
      d.rgb = Array.isArray(a.colors) ? a.colors.map((c) => [c[0] | 0, c[1] | 0, c[2] | 0]) : d.rgb;
      broadcast();
      return null;
    }

    case 'keymap.catalog':
      return JSON.parse(JSON.stringify(MOCK_CATALOG));
    case 'keymap.load':
      return mockKeymap(Math.max(0, Math.min(3, Number(a.layer) || 0)));
    case 'keymap.assign': {
      const layer = Math.max(0, Math.min(3, Number(a.layer) || 0));
      const keyIndex = Number(a.keyIndex);
      const action = a.action || { kind: 'empty', value: 0 };
      const km = mockKeymap(layer);
      if (!km.available) throw new Error(km.reason === 'layer-usb-only' ? 'Changing FN1, FN2 and Tap layers requires USB.' : 'Keymap is unavailable over this link.');
      if (!km.canAssign) throw new Error('Read-only over this link. Connect USB to change keys.');
      const option = action.kind === 'key' ? KEY_OPTIONS : action.kind === 'media' ? MEDIA_OPTIONS
        : action.kind === 'command' ? COMMAND_OPTIONS : action.kind === 'builtin' ? BUILTIN_OPTIONS
          : action.kind === 'mouse' ? MOUSE_OPTIONS : action.kind === 'macro' ? MACRO_OPTIONS : EMPTY_OPTIONS;
      const found = option.find((o) => o.value === Number(action.value));
      let name = found?.label ?? (action.kind === 'empty' ? 'Empty' : String(action.value));
      if (action.kind === 'mouse') name = `Mouse ${name}`;
      const base = mockKeymap(layer);
      base.bindings[keyIndex] = name;
      const keyLabel = s.profile.keys.find((k) => k.index === keyIndex)?.label;
      if (action.kind === 'key' && name === keyLabel) delete base.labels[keyIndex];
      else if (action.kind === 'empty') base.labels[keyIndex] = 'Empty';
      else base.labels[keyIndex] = name;
      mock.keymaps[`layer-${layer}`] = base;
      return JSON.parse(JSON.stringify(base));
    }

    case 'macros.load': {
      const available = d.isDemo || (d.connected && d.wired && d.hasDevice);
      return {
        available,
        reason: available ? null : 'usb-required',
        macros: available ? JSON.parse(JSON.stringify(mock.macros)) : [],
      };
    }
    case 'macros.save': {
      if (!Array.isArray(a.macros)) throw new Error('Missing macro list.');
      mock.macros = JSON.parse(JSON.stringify(a.macros));
      broadcast();
      return null;
    }

    case 'profiles.create': {
      if (!d.page && !d.isDemo) throw new Error('Connect the keyboard first.');
      const name = (a.name || 'New profile').trim() || 'New profile';
      const id = `p-${Date.now()}`;
      const nowIso = new Date().toISOString();
      s.profiles.push({
        id, name, active: false, createdAt: nowIso, modifiedAt: nowIso,
        matricesCaptured: true, rgbCaptured: true, macrosCaptured: d.wired || d.isDemo,
      });
      s.activeProfileId = id;
      refreshDerived();
      broadcast();
      return { id, name };
    }
    case 'profiles.apply': {
      const profile = s.profiles.find((p) => p.id === a.id);
      if (!profile) throw new Error('Profile not found.');
      if (!d.page && !d.isDemo) throw new Error('Connect the keyboard first.');
      s.activeProfileId = profile.id;
      profile.modifiedAt = new Date().toISOString();
      refreshDerived();
      broadcast();
      const partial = d.wireless && (profile.matricesCaptured || profile.rgbCaptured || profile.macrosCaptured);
      return { partial, message: partial ? 'Lighting applied; USB-only features skipped.' : 'Applied.' };
    }
    case 'profiles.rename': {
      const profile = s.profiles.find((p) => p.id === a.id);
      if (!profile) throw new Error('Profile not found.');
      if (a.name && a.name.trim()) profile.name = a.name.trim();
      profile.modifiedAt = new Date().toISOString();
      broadcast();
      return null;
    }
    case 'profiles.delete': {
      const idx = s.profiles.findIndex((p) => p.id === a.id);
      if (idx < 0) throw new Error('Profile not found.');
      s.profiles.splice(idx, 1);
      if (s.activeProfileId === a.id) s.activeProfileId = null;
      refreshDerived();
      broadcast();
      return null;
    }
    case 'profiles.refresh':
      broadcast();
      return null;
    case 'profiles.export': {
      const profile = s.profiles.find((p) => p.id === a.id);
      if (!profile) throw new Error('Profile not found.');
      return { canceled: false, path: `C:\\Users\\You\\Documents\\${profile.name}.json` };
    }
    case 'profiles.import': {
      const id = `p-${Date.now()}`;
      const nowIso = new Date().toISOString();
      const name = `Imported profile ${s.profiles.length + 1}`;
      s.profiles.push({ id, name, active: false, createdAt: nowIso, modifiedAt: nowIso, matricesCaptured: true, rgbCaptured: true, macrosCaptured: true });
      refreshDerived();
      broadcast();
      return { canceled: false, id, name };
    }
    case 'profiles.backup':
      return { path: d.isDemo ? null : `${s.app.backupRoot}\\snapshot-mock.json` };

    case 'settings.update': {
      const patch = a.patch || {};
      if (patch.language === 'en' || patch.language === 'ar') s.app.language = patch.language;
      if (['Default', 'Dark', 'Light'].includes(patch.theme)) s.app.theme = patch.theme;
      if (typeof patch.startMinimized === 'boolean') s.app.startMinimized = patch.startMinimized;
      if (typeof patch.closeToTray === 'boolean') s.app.closeToTray = patch.closeToTray;
      if (typeof patch.autoConnect === 'boolean') s.app.autoConnect = patch.autoConnect;
      if (typeof patch.startup === 'boolean') s.app.startupEnabled = patch.startup;
      if (typeof patch.knobDoublePress === 'boolean') { s.app.knobDoublePress = patch.knobDoublePress; s.knob.doublePress = patch.knobDoublePress; s.knob.running = patch.knobDoublePress; if (!patch.knobDoublePress) s.knob.mediaMode = false; }
      if (typeof patch.knobSinglePressMutes === 'boolean') { s.app.knobSinglePressMutes = patch.knobSinglePressMutes; s.knob.singlePressMutes = patch.knobSinglePressMutes; }
      if (typeof patch.knobMediaAutoExit === 'boolean') { s.app.knobMediaAutoExit = patch.knobMediaAutoExit; s.knob.autoExit = patch.knobMediaAutoExit; }
      if (typeof patch.knobMediaTimeoutSeconds === 'number') { const v = Math.max(5, Math.min(3600, Math.round(patch.knobMediaTimeoutSeconds))); s.app.knobMediaTimeoutSeconds = v; s.knob.timeoutSeconds = v; }
      if (typeof patch.knobDoublePressWindowMs === 'number') { const v = Math.max(150, Math.min(600, Math.round(patch.knobDoublePressWindowMs))); s.app.knobDoublePressWindowMs = v; s.knob.doublePressWindowMs = v; }
      broadcast();
      return null;
    }

    case 'knob.setMediaMode':
      s.knob.mediaMode = !!a.enabled;
      broadcast();
      return null;
    case 'knob.restart':
      s.knob.running = s.knob.doublePress;
      broadcast();
      return { ok: s.knob.running };

    case 'music.start': {
      if (!s.music.canRun) throw new Error('Music-reactive lighting requires the USB cable.');
      mockStartFrames();
      s.music.running = true;
      broadcast();
      return null;
    }
    case 'music.stop':
      mockStopMusic();
      broadcast();
      return null;
    case 'music.update': {
      if (typeof a.style === 'number') s.music.style = Math.max(1, Math.min(10, Math.round(a.style)));
      if (typeof a.gain === 'number') s.music.gain = Math.max(0, Math.min(2, a.gain));
      if (typeof a.smoothness === 'number') s.music.smoothness = Math.max(0, Math.min(4, Math.round(a.smoothness)));
      if (a.baseHue === null) s.music.baseHue = null;
      else if (typeof a.baseHue === 'number') s.music.baseHue = a.baseHue;
      return null;
    }
    default:
      throw new Error(`Unknown method '${method}'.`);
  }
}

function mockStartFrames() {
  mockStopMusic();
  mock.musicTimer = setInterval(() => {
    if (!mock.state.music.running) return;
    mock.frameTick++;
    const colors = Array.from({ length: 126 }, () => [0, 0, 0]);
    PROFILE_DATA.keys.forEach((key, order) => {
      if (key.index >= colors.length) return;
      const tphase = mock.frameTick * 0.16 - order * 0.09;
      const energy = 0.45 + 0.4 * Math.sin(tphase) + 0.15 * Math.sin(tphase * 2.3);
      const h = (mock.state.music.baseHue ?? 18) + order * 4 + mock.frameTick * 1.6;
      const [r, g, b] = hsvToRgbLocal(h, 0.82, Math.max(0.08, Math.min(1, energy)));
      colors[key.index] = [r, g, b];
    });
    emit('musicFrame', { colors });
  }, 70);
}

function mockStopMusic() {
  if (mock.musicTimer) {
    clearInterval(mock.musicTimer);
    mock.musicTimer = null;
  }
  mock.state.music.running = false;
}
