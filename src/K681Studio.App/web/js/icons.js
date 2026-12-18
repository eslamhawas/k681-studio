const ICONS = {
  home: '<path d="M4 11.2 12 4l8 7.2V20a1 1 0 0 1-1 1h-5v-6h-4v6H5a1 1 0 0 1-1-1z"/>',
  sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41"/>',
  keyboard: '<rect x="2.5" y="5.5" width="19" height="13" rx="2.2"/><path d="M6 9.5h.01M9.5 9.5h.01M13 9.5h.01M16.5 9.5h.01M6 12.8h.01M9.5 12.8h.01M13 12.8h.01M16.5 12.8h.01M7 15.6h10"/>',
  layers: '<path d="m12 3 9 5-9 5-9-5z"/><path d="m3 12 9 5 9-5"/><path d="m3 16 9 5 9-5"/>',
  macro: '<path d="M20 11a8 8 0 1 0-2.3 6.1"/><path d="M20 5v6h-6"/><circle cx="12" cy="12" r="2.2" fill="currentColor" stroke="none"/>',
  knob: '<circle cx="12" cy="13" r="7"/><circle cx="12" cy="13" r="2.3"/><path d="M12 6V3.5M9.8 4l2.2 1.5L14.2 4"/>',
  music: '<path d="M4 14v-4M8 17V7M12 20V4M16 17V7M20 14v-4"/>',
  folder: '<path d="M3 7.5a2 2 0 0 1 2-2h4l2 2.2h8a2 2 0 0 1 2 2V18a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  sliders: '<path d="M4 7h10M18 7h2M4 17h2M10 17h10M4 12h4M12 12h8"/><circle cx="16" cy="7" r="2"/><circle cx="8" cy="17" r="2"/><circle cx="10" cy="12" r="2"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  minus: '<path d="M5 12h14"/>',
  check: '<path d="m5 12.5 4.5 4.5L19 7.5"/>',
  x: '<path d="M6 6l12 12M18 6 6 18"/>',
  chevronDown: '<path d="m6 9 6 6 6-6"/>',
  chevronRight: '<path d="m9 6 6 6-6 6"/>',
  arrowRight: '<path d="M5 12h14M13 6l6 6-6 6"/>',
  refresh: '<path d="M20 11a8 8 0 0 0-14.9-3M4 4v4h4M4 13a8 8 0 0 0 14.9 3M20 20v-4h-4"/>',
  reconnect: '<path d="M20 11a8 8 0 0 0-14.9-3M4 4v4h4M4 13a8 8 0 0 0 14.9 3M20 20v-4h-4"/>',
  globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>',
  moon: '<path d="M20 15.2A8.5 8.5 0 0 1 8.8 4 8.5 8.5 0 1 0 20 15.2z"/>',
  monitor: '<rect x="3" y="4.5" width="18" height="12" rx="2"/><path d="M8 20h8M12 16.5V20"/>',
  play: '<path d="M9 6.5v11l9-5.5z" fill="currentColor" stroke="none"/>',
  pause: '<path d="M8 6h3v12H8zM13 6h3v12h-3z" fill="currentColor" stroke="none"/>',
  external: '<path d="M14 4h6v6M20 4l-9 9M10 5H5a1 1 0 0 0-1 1v13a1 1 0 0 0 1 1h13a1 1 0 0 0 1-1v-5"/>',
  archive: '<rect x="3" y="4" width="18" height="5" rx="1.5"/><path d="M5 9v9a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V9M10 13h4"/>',
  folderOpen: '<path d="M3 8V6.5a2 2 0 0 1 2-2h4l2 2.2h7a2 2 0 0 1 2 2V10"/><path d="M3 10h18l-2 8.5a2 2 0 0 1-2 1.5H5a2 2 0 0 1-2-1.5z"/>',
  trash: '<path d="M4 7h16M9 7V5a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2M6 7l1 12a1.5 1.5 0 0 0 1.5 1.4h7A1.5 1.5 0 0 0 17 19l1-12M10 11v5M14 11v5"/>',
  edit: '<path d="M4 20h4l11-11-4-4L4 16z"/><path d="m13.5 6.5 4 4"/>',
  download: '<path d="M12 4v11M7.5 11.5 12 16l4.5-4.5M5 20h14"/>',
  upload: '<path d="M12 16V5M7.5 8.5 12 4l4.5 4.5M5 20h14"/>',
  alert: '<path d="M12 4 2.8 19.5h18.4z"/><path d="M12 9.5v4.5M12 17h.01"/>',
  info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5M12 8h.01"/>',
  error: '<circle cx="12" cy="12" r="9"/><path d="m9 9 6 6M15 9l-6 6"/>',
  success: '<circle cx="12" cy="12" r="9"/><path d="m8 12.5 2.7 2.7L16 9.5"/>',
  usb: '<path d="M12 3v11M12 3l-2.5 2.5M12 3l2.5 2.5"/><circle cx="12" cy="16" r="2.2"/><path d="M7 10v2.5a2 2 0 0 0 2 2h.8M17 10v2.5a2 2 0 0 1-2 2h-.8M7 10l1.5-1.5M7 10 5.5 8.5M17 10l-1.5-1.5M17 10l1.5-1.5"/>',
  battery: '<rect x="3" y="7" width="16" height="10" rx="2"/><path d="M21 10v4M7 10v4M10.5 10v4"/>',
  dot: '<circle cx="12" cy="12" r="4" fill="currentColor" stroke="none"/>',
  stop: '<rect x="6" y="6" width="12" height="12" rx="1.5" fill="currentColor" stroke="none"/>',
  flag: '<path d="M6 21V4M6 4h10l-2 4 2 4H6"/>',
  wand: '<path d="M5 19 19 5M14 5l5 5M6 5v3M4.5 6.5h3M19 15v3M17.5 16.5h3"/>',
  undo: '<path d="M9 7 4 12l5 5"/><path d="M4 12h10a6 6 0 0 1 0 12h-2"/>',
  redo: '<path d="m15 7 5 5-5 5"/><path d="M20 12H10a6 6 0 0 0 0 12h2"/>',
};

export function icon(name, cls = 'icon') {
  const body = ICONS[name] || ICONS.dot;
  return `<svg class="${cls}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
}

export function brandMark() {
  return `<svg viewBox="0 0 32 32" aria-hidden="true">
    <rect x="2" y="2" width="28" height="28" rx="8" fill="none" stroke="currentColor" stroke-opacity=".28" stroke-width="1" stroke-dasharray="2 2.4"/>
    <path d="M10.5 7.5v17M10.5 16l9-8.5M10.5 16l9 8.5" fill="none" stroke="currentColor" stroke-width="2.8" stroke-linecap="round"/>
    <path d="M6 10.5c2 1.2 4.5 1.2 6.5 0M19.5 21.5c2-1.2 4.2-1.2 6 0" fill="none" stroke="currentColor" stroke-opacity=".35" stroke-width="1" stroke-linecap="round"/>
  </svg>`;
}

export function iconNameForPage(page) {
  switch (page) {
    case 'Lighting': return 'sun';
    case 'PerKey': return 'keyboard';
    case 'Keymap': return 'layers';
    case 'Macros': return 'macro';
    case 'Knob': return 'knob';
    case 'Music': return 'music';
    case 'Profiles': return 'folder';
    case 'Settings': return 'sliders';
    default: return 'home';
  }
}
