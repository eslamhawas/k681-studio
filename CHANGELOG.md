# Changelog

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
