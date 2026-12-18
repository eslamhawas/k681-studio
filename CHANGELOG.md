# Changelog

## 1.5.0 — 2026-12-18

### Added

- New "Dragon's Desk" interface, rebuilt as a WebView2 web UI (HTML/CSS/JS) inside the existing WinUI 3 host and C# device backend:
  - Device home with a live keyboard on a clean dark graphite stage; a single soft light wash follows the keyboard's real lighting color and brightness.
  - Quick controls for lighting on/off, next effect, brightness 0–4, speed 0–4, media mode, sleep timer and profile save.
  - Redesigned Lighting, Per-key painting, Keymap, Macros, Knob, Music reactive, Profiles and Settings pages with the same device behavior and capability truth.
  - Profile and configuration values are now shown with real units, link capability and live/cached status beside the controls.
- New WebView2 tray flyout that keeps its card height in sync with the UI, with profile switching, lighting on/off/next, brightness and speed steppers, media mode, Open, Settings and Exit.
- Restored and refreshed dragon crest: the user-supplied dragon emblem is keyed to a white transparent mark and composed into a multi-size app/tray icon on a dragon-red tile.
- Restyled media-mode OSD: neutral graphite card; active media mode shows a Dragon Crest Red badge with a white double note, inactive shows pause bars.
- 1:1 K681MG-RGB-PRO keyboard renderer on the stage, defaulting to the owner's MG (mint/white) colorway: 81 sculpted MDA-style keycaps with inset top faces and sloped skirts, pale-mint alphas with dark legends, medium-mint modifiers and deep-mint Esc/Enter/Space/arrows with white legends, printed main/shifted legends, white top housing with recessed deck, mint lower shell rim, red/amber/green A/M/battery status dots, knob well and mint knurled knob with ridged brushed top. The earlier CGC cream/forest-green/plum colorway is kept as a second token set (`kb[data-variant="cgc"]`, `Keyboard({ variant: 'cgc' })`) for future automatic selection by connected keyboard. Lighting is drawn as an under-key LED layer behind the caps (never by filling the keycaps) and animates representative frames for every supported effect, the per-key RGB table and live music frames; preview speed follows the selected speed 0–4 on a calibrated slower ramp matching the keyboard better.
- Effect list now matches the original Redragon software exactly (17 entries): the three table-only entries not defined by the OEM UI — Rainbow_wheel (6), Retinue scanning (14) and Rotating storm (18) — are no longer offered; existing profiles that captured them fall back to a supported effect.
- Neutral obsidian/graphite palette with dragon-red accents (`#f05252` dark / `#c92a2a` light) and a restored dragon identity; the earlier woven-desk experiment, olive/linen colors, stitched rules and textile textures were removed based on user review.
- Bundled Archivo variable and Noto Sans Arabic variable fonts (SIL Open Font License, license files included in `web/fonts`).
- First-class English and Arabic RTL layouts and light/dark themes across all nine pages, the flyout and empty/loading/error states.

### Changed

- The UI layer is now `src/K681Studio.App/web/**`; a JSON-RPC style `WebBridge` connects it to the existing `DeviceService`, `ProfileService`, `KnobRouter`, `MusicService` and `StartupService`.
- All device reads and writes still go through the existing verified/snapshotted paths, stale-page guard, startup/reopen sync and no-background-polling behavior.
- Desktop screenshots in `docs/screenshots` now show the redesigned app.

### Fixed

- Keymap no longer shows duplicate secondary labels for every default key binding; default key/modifier names are compared against the profile geometry labels.
- Tray flyout pre-warming is kept hidden off-screen and can no longer be mistaken for the main window by the single-instance activation path.
- Main window appearance and close-to-tray checks now reload `settings.json`, so changes made in Settings take effect immediately.

### Notes

- Same device and link limitations as 1.4.2: keymap, per-key colors, macros and music frames require USB; the K681 PRO does not expose a battery percentage to the host (use Fn+Alt on the keyboard); media mode cannot hook over elevated foreground apps.
- Windows-only in this release; the Avalonia/Linux port is still planned.

## 1.4.2 — 2026-12-10

### Fixed

- Brightness now uses the keyboard's real 0–4 range (five levels) instead of 0–9. This applies to the dashboard slider, the Lighting page, the tray brightness steppers and custom-mode brightness.
- Config-page writes clamp brightness and slot light values to 0–4, so profiles or old cached pages cannot send an out-of-range level.
- Battery status is now honest: the K681 PRO firmware does not expose a percentage to the host over USB, 2.4G or Bluetooth. The dashboard shows "Battery (Fn+Alt)" instead of a misleading value; Fn+Alt on the keyboard shows the level on the number row. The wired 0x87 reply (`03 00` on the test unit) is a status byte, not a percentage.

## 1.4.1 — 2026-12-10

### Fixed

- Reopening the main window from the notification area now reads the keyboard config once when no profile is active, so settings changed with the keyboard's own shortcuts are reflected immediately.
- Focus changes and closing to the tray mark the cached page stale. The next app action reads the keyboard before writing, so it cannot overwrite changes made while the app was in the background.
- The tray flyout's first quick action after the window is hidden also reads the keyboard first.

### Notes

- Same device and Bluetooth limitations as 1.4.0.
- The focus guard adds one page read before the first write after a focus change; it is not background polling.

## 1.4.0 — 2026-12-10

### Added

- Startup sync: when no profile is active, the app reads the keyboard's config page once at launch and adopts its lighting, effect and sleep settings. Over Bluetooth this happens after the first wake reconnect.
- Stale-cache protection: if the startup read fails, the app shows a cached-settings warning and reads the keyboard once more before the first write. If that read also fails, the write is aborted instead of overwriting keyboard-side changes.
- Media mode settings on the Knob page: an auto-exit switch, a configurable timeout (5–3600 seconds), and a configurable double-press window (150–600 ms).
- A Restart watcher button for the knob hook.

### Changed

- The knob's low-level hook now runs on a dedicated above-normal thread with its own message loop. The callback no longer performs synchronous file I/O; logging is queued to the thread pool.
- Media mode no longer has a hard-coded 45-second timeout unless auto-exit is enabled.
- The Settings page version label is read from the assembly instead of a hard-coded value.

### Fixed

- Knob media mode is more reliable in normal fullscreen apps because a busy UI thread can no longer stall the hook callback and cause Windows to drop it.
- Double-presses that are slightly slower than 300 ms can now be tuned with the double-press window setting.

### Notes

- Windows blocks low-level hooks and `SendInput` from a non-elevated app while an app running as administrator is in the foreground. Media mode therefore cannot run over elevated games; the Knob page documents this limitation.
- Bluetooth config reads still run only once at startup when no profile is active, or on an explicit Refresh. There is no background polling.
- Keymap, per-key colors, macros and music frames still require USB.
- Windows-only in this release.

## 1.3.0 — 2026-12-08

### Added

- Bluetooth LE keyboard support: detects the paired BT HID keyboard, shows Bluetooth status, reconnects automatically on the first key press, and applies lighting and sleep settings over the same vendor config channel.
- Modern grouped-panel tray flyout with a profile empty state, lighting on/off switch, effect next, brightness and speed steppers, and media mode.
- Per-link cached config page, so Bluetooth reconnects are immediate and lighting/sleep values survive sleep.
- Passive raw-input wake watcher; no background device polling.

### Changed

- Removed the 6-second background polling that kept the keyboard awake. Sleep timer settings now persist, and the keyboard can sleep normally.
- Reconnect is link-first and does not re-read RGB or matrix data; quick actions are optimistic and no longer wait for read-back verification.
- The keyboard preview and Latin values stay left-to-right in the Arabic RTL layout.
- Removed the faint K681 watermark under the keyboard preview.

### Fixed

- Bluetooth config reads no longer run automatically in the background. A cached page is used, and one gentle manual Refresh reads it when needed. This avoids the repeated BT traffic that could drop the keyboard.
- Config-page marker normalization; a dropped final BLE chunk no longer rejects lighting/sleep writes.
- Media OSD sits above the taskbar as a rounded rectangle.
- Packaging fix from 1.2.1 (compiled XAML and PRI included) remains in place.

### Notes

- Bluetooth supports lighting, brightness, speed and sleep. Keymap, per-key colors, macros and music frames still require USB.
- The first Bluetooth run without a cached page may show "Configuration not loaded"; press Refresh once.
- Windows-only in this release.

## 1.2.1 — 2026-12-06

### Fixed

- The portable 1.2.0 package was missing the compiled XAML files (`Controls\TrayFlyout.xbf`, page/theme XBFs) and the app resource index (`K681Studio.App.pri`), which could fail at startup with a XAML parse error. The publish step now copies them next to the app and CI verifies they are present.

## 1.2.0 — 2026-12-06

### Added

- Modern notification-area flyout replacing the tray menu: active profile, lighting off / next / brightness, media mode, Open, Settings and Exit. It is a compact frameless card with rounded corners and inline feedback in the header.
- Single left click toggles the flyout after a short double-click guard; right click opens it; double left click opens the app.
- Quick profile and lighting actions keep the flyout open; Open, Settings, Manage profiles and Exit close it.
- The flyout reclaims focus after the tray click so the shell does not dismiss it.
- New original geometric dragon mark and refreshed app/tray icon.
- Rounded rectangular media OSD at the bottom centre, above the taskbar.

### Changed

- Connection status and MEDIA badges are now soft-cornered rectangles instead of pill shapes.
- Lighting quick actions use optimistic config writes and no longer wait for read-back verification.
- Background 2.4G polling is paused while the flyout is open, uses a short single-attempt read, and no longer surfaces sleep timeouts as UI errors.

### Notes

- Startup and close-to-tray options remain in Settings.
- Windows-only in this release; the Avalonia port is still planned.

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
