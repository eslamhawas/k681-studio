# K681 Studio

Unofficial Windows software for the **Redragon K681MG-RGB-PRO** (sold as the **Cyrus Pro** 75% wireless keyboard).

[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4)](#install)
[![Release](https://img.shields.io/github/v/release/eslamhawas/k681-studio?color=E10600)](https://github.com/eslamhawas/k681-studio/releases)
[![Release build](https://github.com/eslamhawas/k681-studio/actions/workflows/release.yml/badge.svg)](https://github.com/eslamhawas/k681-studio/actions/workflows/release.yml)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)

**Current release: v1.5.0 (Windows).** Linux support is planned via the Avalonia port.

The OEM tool is a fixed-size MFC application from the Windows 7 era. K681 Studio is a Windows desktop replacement with a **Dragon's Desk** interface rendered in WebView2 (HTML/CSS/JS) inside a small WinUI 3 host, backed by a C#/.NET device layer. It talks to the keyboard's HID protocol directly: lighting, per-key colors, four keymap layers, the on-board macro bank, music-reactive frames, and a media mode for the rotary knob. Profile, keymap, RGB and macro writes are snapshotted and verified; the tray flyout's quick lighting actions use a fast optimistic path. Nothing is flashed.

The interface is a clean obsidian-and-graphite desktop with silver text, dragon-red accents and the dragon crest back on the brand tile and app/tray icon. The owner's real K681MG-RGB-PRO MG (mint/white) sits on a dark graphite stage as a 1:1 75% keyboard replica — pale-mint alphas with dark legends, medium-mint modifiers with white legends, deep-mint Esc/Enter/Space/arrows, white housing with a mint lower shell, colored A/M/battery status LEDs and a knurled mint knob; the CGC cream/forest-green/plum colorway is kept in the code for future automatic selection based on the connected keyboard. Its lighting glows from an LED layer beneath the keycaps — never by painting the caps — with animated previews for the 17 effects defined by the original software, custom per-key colors and live music frames, and preview speed follows the selected speed 0–4 on a calibrated slow ramp. One soft stage wash follows the same real lighting color and brightness, while quick controls, link capability and live/cached state sit beside it. The same web UI powers all nine pages, the tray flyout and the media-mode OSD. English/Arabic RTL and light/dark are first-class, and every device feature and safety rule from 1.4.x is preserved. Screenshots below show K681 Studio v1.5.0.

![K681 Studio device home](docs/screenshots/dashboard.png?v=2)

## What it does

**Lighting**
17 effects matching the original Redragon software, with brightness, speed and color, plus a live under-key keyboard preview whose motion follows the selected speed. Self-define writes individual LED colors into the keyboard's 126-slot RGB table.

**Per-key editor**
Click or drag across the keyboard to paint keys. Undo/redo, clear, and a single "send" action. Writes are verified and restored if the device rejects them.

**Keymap**
Four layers (Default, FN1, FN2, Tap) for keys, media, mouse, commands, combos and firmware functions. Requires the USB cable.

**Macros**
Edits the keyboard's 10 KB on-board macro bank: names, press/release steps and delays. Stored on the device, so it follows you between PCs.

**Music reactive**
Captures system audio with WASAPI loopback, runs an FFT and sends per-key frames over USB. Ten styles, adjustable gain and smoothing.

**Knob media mode**
The rotary knob normally mutes and changes volume. Double-press it to enter media mode:

- single click: play/pause
- turn right: next track
- turn left: previous track
- double-click again: exit

Media mode can auto-exit after a configurable delay, or stay active until you exit it; the auto-exit switch, timeout and double-press window live on the Knob page. A rounded rectangular, icon-only OSD appears at the bottom centre, above the taskbar, when the mode changes. It is click-through and fades out on its own.

Windows blocks low-level hooks and injected media keys from a non-elevated app while an app running as administrator is in the foreground. Media mode therefore does not work over elevated games; run the game without elevation or use the keyboard's hardware media keys.

**Profiles and tray flyout**
App-level profiles store lighting, keymap, per-key colors and macros. The notification-area flyout gives you the active profile, lighting on/off and next effect, brightness and speed, media mode, Open, Settings and Exit. Single left click toggles it, right click opens it, and double left click opens the app. Quick actions keep the flyout open. It works over USB, 2.4G and Bluetooth; Bluetooth supports lighting and sleep, while keymap, per-key colors, macros and music frames require USB.

**Startup and window behavior**
Optional Start with Windows, optional Start minimized to tray, and a close button that minimizes to the notification area instead of quitting. A single-instance guard prevents duplicate tray icons. When no profile is active, the app reads the keyboard's current lighting and sleep settings once at startup, so changes made with the keyboard's own shortcuts are not overwritten. Reopening the window from the tray also reads once, and losing focus marks the cached page stale so the next app action reads before writing. If a read fails, the app warns and reads again before the first write. The app does not poll or read the keyboard in the background, so the keyboard's own sleep timer can take effect.

**Device and safety**
Wired and 2.4G detection, battery state when the firmware exposes it, automatic snapshots before writes, read-back verification, and automatic restore on a rejected write. English and Arabic RTL interfaces, light/dark themes, the tray flyout and close-to-tray.

## Screenshots

| Lighting | Keymap |
| --- | --- |
| ![](docs/screenshots/lighting.png?v=2) | ![](docs/screenshots/keymap.png?v=2) |

| Per-key painting | Macros |
| --- | --- |
| ![](docs/screenshots/perkey.png?v=2) | ![](docs/screenshots/macros.png?v=2) |

| Music reactive | Knob |
| --- | --- |
| ![](docs/screenshots/music.png?v=2) | ![](docs/screenshots/knob.png?v=2) |

| Profiles | Settings |
| --- | --- |
| ![](docs/screenshots/profiles.png?v=2) | ![](docs/screenshots/settings.png?v=2) |

| Tray flyout | Device home (العربية) |
| --- | --- |
| ![](docs/screenshots/flyout.png?v=2) | ![](docs/screenshots/dashboard-ar.png?v=2) |

## Install

Requirements: **Windows 10 1809+ or Windows 11, x64**.

Download the latest portable zip from [Releases](https://github.com/eslamhawas/k681-studio/releases), extract it anywhere and run `K681Studio.App.exe`. The release is self-contained; you do not need to install .NET or the Windows App SDK.

Keep the original Redragon software installed for firmware updates and as a fallback. Do not run both tools while changing settings on the same device.

## USB, 2.4G and Bluetooth

| Action | USB | 2.4G | Bluetooth |
| --- | --- | --- | --- |
| Read device / lighting / sleep | yes | yes | once at startup; manual refresh |
| Change lighting or sleep | yes | yes | yes |
| Battery percentage | not exposed | not exposed | not exposed |
| Per-key RGB, keymap, macros | yes | read-only | no |
| Music-reactive frames | yes | no | no |

The K681 PRO firmware does not report a battery percentage to the host over USB, 2.4G or Bluetooth. Use **Fn+Alt** on the keyboard: the number row shows the level in 10% steps. The UI leaves the battery blank and says "Battery (Fn+Alt)" instead of guessing; the wired 0x87 reply is a status byte, not a percentage. Bluetooth reads its config page once at startup when no profile is active, then keeps it cached. If it shows "Configuration not loaded" or a cached-settings warning, press Refresh once; if the keyboard is asleep, press a key first.

## Build

You need the .NET 10 SDK. From the repository root:

```powershell
dotnet restore
dotnet test -c Release
dotnet build src\K681Studio.App\K681Studio.App.csproj -c Release -r win-x64 -p:Platform=x64
```

Run the development build:

```powershell
src\K681Studio.App\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\K681Studio.App.exe
```

Publish a portable, self-contained folder:

```powershell
dotnet publish src\K681Studio.App\K681Studio.App.csproj `
  -c Release -r win-x64 -p:Platform=x64 `
  --self-contained true `
  -o dist\K681Studio-1.5.0-win-x64
```

The UI lives in `src/K681Studio.App/web` and is copied into the build output automatically. `Services/WebBridge.cs` exposes device/service calls to the web layer; `MainWindow` hosts the main WebView2 and `Services/TrayFlyoutWindow` hosts the WebView2 flyout. Opening `web/index.html` directly in a browser uses a local mock bridge for layout preview only; the installed app always talks to the real C# backend.

The protocol probe is a separate diagnostic tool:

```powershell
dotnet run --project src\K681Studio.Probe -c Release -- --wired
dotnet run --project src\K681Studio.Probe -c Release -- --write-matrix-test
dotnet run --project src\K681Studio.Probe -c Release -- --macro
```

## Releasing

Releases are produced by the [Release workflow](.github/workflows/release.yml). Push a semantic version tag and GitHub Actions will run the tests, publish the self-contained Windows build, create the portable zip and SHA-256, upload the workflow artifact, and create the GitHub release:

```powershell
git tag -a v1.5.0 -m "K681 Studio 1.5.0"
git push origin v1.5.0
```

The tag value is used as the executable version, so `v1.0.1` produces `K681-Studio-1.0.1-win-x64.zip`. Update `CHANGELOG.md` before tagging if you want it in the release body.

A dry run is available from **Actions → Release → Run workflow** with `create_release` disabled.

## How it works

K681 Studio has two layers: the WinUI 3 host (window, tray icon, WebView2 cabling, wake watcher, knob hook, OSD) and the device backend in `K681Studio.Core` / `Services`. The web UI sends JSON-RPC style messages through `WebBridge`; every device read or write still goes through `DeviceService`, `ProfileService` and the existing verified/snapshotted write paths.

The keyboard uses the BYCOMBO / "3632" HID protocol family:

- wired: HID feature report `6`, 520 bytes
- 2.4G receiver: HID interrupt report `0x13`, 20 bytes
- device IDs: wired `258A:010C`, 2.4G `3554:FA09`

The app sends the same configuration, matrix, RGB and macro commands as the original driver. The reverse-engineered details are in [docs/PROTOCOL-K681.md](docs/PROTOCOL-K681.md), including the config-page offsets, the three-plane RGB layout and the macro bank directory.

For profile, matrix, RGB and macro writes, K681 Studio reads the current state into `%LOCALAPPDATA%\K681Studio\backups`. After the write it reads the data back. If the device did not accept the change, the previous value is restored. The flyout's lighting off / next / brightness actions are written optimistically for instant feedback and skip the read-back wait.

No firmware commands are sent. Firmware updates remain the job of the OEM tool.

## Tested on

- Redragon K681MG-RGB-PRO, firmware 24
- Wired `258A:010C` and 2.4G receiver `3554:FA09`
- Windows 11 x64

If you have another K681 revision, open an issue with the identity response and what works. The probe can dump that safely.

## Known limitations

- Windows only in 1.5.0 (WebView2 Runtime is required for the interface; Windows 11 and current Windows 10 include it). A Linux port is planned around Avalonia and the existing protocol core.
- Keymap, per-key RGB, macros and music frames need the USB cable.
- Bluetooth reads its config page once at startup when no profile is active; a failed read leaves cached values until Refresh. If the page is missing, press Refresh once.
- Media mode cannot run over apps that run as administrator because Windows UIPI blocks hooks and injected media keys from a non-elevated app.
- The K681 PRO does not expose battery to the host over USB, 2.4G or Bluetooth. Use **Fn+Alt** on the keyboard to show the level on the number row.
- The knob's long-press lighting mode is firmware-controlled; there is no mode guard yet.
- Macro authoring is step-based; automatic recording is not implemented.
- Firmware updates are intentionally not supported.

## Credits

The protocol work stands on the shoulders of these projects:

- [AULA Hub](https://github.com/xx12ek/aula-f99-pro-hub) (MIT) — BYCOMBO/3632 protocol notes and device profile data for a sibling keyboard.
- [omarchy-peripheral-battery](https://github.com/YassineSawahi/omarchy-peripheral-battery) (MIT) — K681 2.4G receiver notes.
- [HidSharp](https://github.com/IntergatedCircuits/HidSharp), [NAudio](https://github.com/naudio/NAudio), [H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet).
- [Archivo](https://fonts.google.com/specimen/Archivo) and [Noto Sans Arabic](https://fonts.google.com/noto/specimen/Noto+Sans+Arabic) variable fonts, licensed under the SIL Open Font License (license texts in `src/K681Studio.App/web/fonts`).

No Redragon/OEM binaries, skins or text assets are redistributed. The generated device profile contains only functional geometry, matrix indices and effect identifiers needed for interoperability. The dragon crest emblem was supplied by the project owner from an image generated with Google Gemini, keyed to a white transparent mark and composed into the app/tray icon; UI icons, layout and other artwork are original to this project.

## License

MIT. See [LICENSE](LICENSE).

K681 Studio is not affiliated with Redragon. Redragon and K681 are trademarks of their respective owners.
