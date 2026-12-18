# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

WinUI 3 Windows host + WebView2 (HTML/CSS/JS UI); existing C#/.NET 10 device backend (HidSharp, HID protocol, tray, keyboard hook, OSD, WASAPI music service) is preserved. The web layer is the application UI; the host keeps Windows integration and device safety.

## Users

Primary users are owners of the Redragon K681MG-RGB-PRO / Cyrus Pro 75% wireless mechanical keyboard on Windows 10 and 11. They range from the author and daily-driver owners making quick lighting, knob/media-mode, sleep, and profile tweaks to power users who remap four key layers, author on-board macros, paint per-key colors, and run music-reactive lighting. Both depths are first-class: the tool should be fast for a thirty-second tweak and deep for a full configuration session. Secondary: owners using Arabic RTL or English, light or dark themes, and USB, 2.4G, or Bluetooth connections.

## Product Purpose

K681 Studio is an unofficial, open-source control center that talks directly to the K681 keyboard's HID protocol as a modern replacement for Redragon's fixed-size Windows 7-era OEM tool. It controls lighting, per-key colors, keymaps, macros, music-reactive frames, knob media mode, sleep, profiles, backups, and connection state. Success means quick actions stay quick, deep configuration stays possible, every device capability is honestly represented per link, and the keyboard is never left in a broken or overwritten state.

## Positioning

Direct HID protocol control with verified writes, automatic snapshots, and restore on rejection; no OEM runtime and no firmware flashing. Unlike the OEM tool, it is designed for daily desktop life: no background polling so the keyboard can sleep, startup and reopen sync from the keyboard when no profile is active, a notification-area flyout for quick actions, a media-mode knob layer with an OSD, and complete English/Arabic RTL and light/dark support. A neighboring product could not truthfully copy the combination of direct protocol safety, real desktop integration, and support for this specific keyboard's full feature set.

## Operating Context

Used on a Windows desktop beside the keyboard, often while working, listening to music, or gaming. The keyboard may be on USB, a 2.4G receiver, or Bluetooth LE; Bluetooth supports lighting and sleep with cached/manual-read config, while per-key RGB, keymap, macros, and music frames require USB. The app is normally kept in the notification area, launches with Windows when enabled, and has a tray flyout and an icon-only media-mode OSD. The K681 PRO firmware does not expose a battery percentage to the host; Fn+Alt on the keyboard shows the level. Windows UIPI blocks media-mode hooks and injected media keys while an elevated app is foreground. Device behavior, writes, and safety are exercised against a real keyboard and the project's tests; there is no firmware-update path.

## Capabilities and Constraints

Established capabilities to preserve: Dashboard live keyboard preview and device details; Lighting (19 firmware effects, brightness 0–4, speed 0–4, color, live preview); Per-key painting (126 RGB slots, undo/redo, send with verify); Keymap (four layers: Default, FN1, FN2, Tap; keys, media, mouse, commands, combos, firmware functions; USB only); Macros (10 KB on-board bank, named steps with press/release and delays; USB only); Music reactive (WASAPI loopback, FFT, ten styles, gain/smoothing, ~20 fps frames; USB only); Knob media mode (double-press entry/exit, play/pause, previous/next, OSD, auto-exit switch, timeout 5–3600 s, double-press window 150–600 ms, restart watcher; blocked over elevated foreground apps); Profiles (lighting/keymap/per-key/macros, active profile, import/export); tray flyout (profiles, lighting switch/next/brightness/speed, media toggle, Open, Settings, Exit; left click toggle, right click open, double click open); startup/close-to-tray/autostart/single-instance; startup/reopen keyboard-config sync only when no profile is active, stale-page guard before writes, no background polling; sleep timer; backups; English/Arabic RTL; light/dark; reconnect/wake paths; error/loading/cached states. Constraints: Windows-only; USB vs 2.4G vs Bluetooth capability truth; no battery percentage from firmware; no firmware updates; Bluetooth config reads are fragile and never run in the background; elevated games block media mode; the OEM tool and firmware updates remain separate. Technical direction confirmed for this redesign: keep the C# backend and device safety, replace the screen UI with a WebView2 web layer inside the existing Windows host.

## Brand Commitments

The product name K681 Studio, the unofficial/open-source status, and the "not affiliated with Redragon; no firmware is modified" truth are binding. The current dragon mark and red accent are not binding; the new visual world may replace the identity if the direction calls for it. English/Arabic RTL and light/dark support remain required. The existing OEM tool is the anti-reference for dated/limited UI, not a brand to imitate.

## Evidence on Hand

Repository: `README.md`, `CHANGELOG.md`, `DESIGN.md`, `docs/PROTOCOL-K681.md`, `docs/screenshots/` (dashboard, lighting, keymap, perkey, macros, music, knob, profiles, settings, flyout, Arabic home); source under `src/K681Studio.App` (WinUI host + WebView2 UI in `web/`) and `src/K681Studio.Core`; protocol probe under `src/K681Studio.Probe`; 16 passing tests; brand assets `Assets/dragon-mark.png`, `Assets/app-icon.png`, `Assets/app.ico` and `web/assets/dragon-mark.png` (user-supplied dragon emblem generated with Google Gemini, keyed to a white transparent mark and composed onto a dragon-red tile; replaces the earlier woven mark). Real hardware: K681MG-RGB-PRO firmware 24 on Windows 11 x64, wired 258A:010C, 2.4G 3554:FA09, Bluetooth 3554:FA07. No battery percentage and no firmware update are available; do not fabricate them.

## Product Principles

1. **Two depths, one surface.** Daily tweaks and deep configuration are equally first-class; depth should be progressive, never a separate hidden app.
2. **Device truth over decoration.** Show what the connected link actually supports; label limits, cached state, and unavailable features plainly. Never guess or fake device data.
3. **Never break the keyboard.** Verified writes, snapshots and restore, no background polling, sleep-safe behavior, and startup/reopen sync come before visual or interaction convenience.
4. **The desktop disappears into the task.** Tray flyout, media-mode OSD, close-to-tray, and wake/reconnect behavior remain fast, familiar, and unobtrusive.
5. **Complete in both languages and themes.** Arabic RTL and English, light and dark, must be first-class for every new screen and component.

## Accessibility & Inclusion

English and Arabic RTL are both first-class; light and dark themes are both first-class. No formal accessibility standard has been confirmed. Preserve keyboard-operable controls, visible focus states, readable contrast, clear error/empty/loading states, and non-color-only state cues; the web layer must not regress the existing accessible names or keyboard flow.
