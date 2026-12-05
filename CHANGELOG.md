# Changelog

## 1.1.0 — 2026-12-05

### Added

- App-level profiles containing lighting, keymaps, per-key colors, macros and sleep state.
- Profiles manager with create-from-current, apply, rename, delete, import and export.
- Tray menu with active profile switching, lighting quick actions, media mode, Settings and Exit.
- Optional **Start with Windows** and **Start minimized to tray**.
- Close-to-tray behavior with a first-close hint.
- Single-instance guard so a second launch reveals the existing window instead of creating another tray icon.
- Start-minimized and single-instance support for autostart.

### Changed

- Profiles apply lighting over 2.4G; keymap, per-key colors and macros are skipped on 2.4G and applied on USB.
- Tray tooltip shows the connected device, link mode and active profile.
- Settings now describe close-to-tray explicitly and include start-minimized.

## 1.0.0 — 2026-12-05

First public release of K681 Studio, an unofficial Windows control center for
the Redragon K681MG-RGB-PRO / Cyrus Pro.

### Highlights

- Lighting effects gallery with brightness, speed and color controls.
- Per-key RGB painting with drag selection and undo/redo.
- Four-layer keymap editor (Default / FN1 / FN2 / Tap).
- On-keyboard macro bank editor with verified writes.
- WASAPI music-reactive per-key lighting.
- Knob media mode with double-press enter/exit, play/pause, next/previous.
- Grey circular icon-only OSD, no text, click-through and fading.
- Automatic read-back snapshots before writes and restore on rejection.
- Wired + 2.4G detection, battery status when exposed by firmware.
- English and Arabic RTL UI, light/dark theme, tray and close-to-tray.
- Generated app icon and multi-resolution Windows ICO.

### Known limitations

- Windows-only in this release. The Avalonia cross-platform port is planned.
- Keymap, per-key RGB, macro and music-frame writes require the USB cable.
- The 2.4G firmware exposes link state rather than a battery percentage.
- Long-press knob lighting mode is firmware-controlled; no guard is applied yet.
- Firmware updates remain the OEM tool’s responsibility.
