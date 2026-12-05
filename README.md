# K681 Studio

An unofficial, modern control center for the **Redragon K681MG-RGB-PRO / Cyrus Pro** keyboard.

**Current release: v1.0.0 (Windows).** Linux support is planned via the Avalonia port.

K681 Studio is a from-scratch WinUI 3 desktop app that talks directly to the keyboard over USB HID and the 2.4G receiver. The OEM `OemDrv.exe` is a fixed-size MFC skin app; this project replaces the day-to-day UI while keeping the vendor tool only for firmware updates.

![Dashboard](docs/screenshots/dashboard.png)

## Features

- **Lighting** — effects, brightness, speed, color, live keyboard preview.
- **Per-key RGB** — paint individual keys with drag support, undo/redo, read-back verification.
- **Keymap** — four layers (Default, FN1, FN2, Tap), searchable action catalog, mouse/media/command/built-in actions.
- **Macros** — on-keyboard macro bank editor with a 4-byte step timeline (press/release, delay).
- **Music reactive** — WASAPI loopback + FFT drives per-key frames over USB.
- **Knob media mode** — double-press the knob to enter a media mode: click = play/pause, turn right = next, turn left = previous, double-press = exit. Single mute is still available in normal mode.
- **Profiles** — automatic read-back snapshots before every write, JSON export, one-click backup folder.
- **Device** — wired/2.4G detection, identity, config page, battery status when the firmware exposes it.
- **UX** — English + Arabic RTL, dark/light theme, Mica, tray icon, close-to-tray, high-DPI vector keyboard.
- **Safety** — every settings/matrix/RGB/macro write is verified; a rejected write is restored. No firmware commands are ever sent.

## Requirements

- Windows 10 1809+ or Windows 11, x64.
- .NET 10 SDK with the Windows App SDK (restored by NuGet).
- WebView2 is not required for the WinUI app; the Windows App SDK runtime is self-contained.
- A USB cable for keymap, per-key RGB, macro and music-frame writes. Lighting and sleep settings also work over 2.4G.

## Build

```powershell
dotnet restore
dotnet build src\K681Studio.App\K681Studio.App.csproj -c Release -r win-x64 -p:Platform=x64
```

Run the unpackaged build:

```powershell
src\K681Studio.App\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\K681Studio.App.exe
```

Debug page navigation is available with `--page=Lighting`, `--page=Keymap`, etc.

## Protocol probe

The probe is a read/write diagnostic tool. It is **not** needed for normal use.

```powershell
dotnet run --project src\K681Studio.Probe -c Release -- --wired
dotnet run --project src\K681Studio.Probe -c Release -- --write-matrix-test
dotnet run --project src\K681Studio.Probe -c Release -- --write-rgb-test
dotnet run --project src\K681Studio.Probe -c Release -- --macro
dotnet run --project src\K681Studio.Probe -c Release -- --listen   # knob key logger, 25 s
```

The probe saves raw snapshots under `src/captures/` (ignored by git).

## Safety and compatibility

- **No firmware writes.** Firmware update remains the OEM tool's job. Keep `C:\Program Files (x86)\Redragon K681MG-RGB-PRO` installed as a fallback.
- **Backups.** `K681Studio.Core.Device.BackupStore` stores a snapshot in `%LOCALAPPDATA%\K681Studio\backups` before writing settings, matrices, RGB or macros.
- **2.4G limits.** The K681 2.4G channel accepts config-page writes (lighting/sleep) but matrix, per-key RGB and macro writes require USB. The app disables those controls over 2.4G.
- **Battery.** The wired `0x87` reply currently reports a status byte rather than a trustworthy percentage, so the UI only shows a percentage when the firmware sets the battery/charging flags. Over 2.4G the K681 exposes link state only.
- **Knob mode.** The knob's media keys are delivered as injected `VK_VOLUME_MUTE` / `VK_VOLUME_UP` / `VK_VOLUME_DOWN` events. The media-mode watcher runs only while K681 Studio is open and intercepts those injected events globally; normal mute is delayed by the 300 ms double-press window.

## Project layout

```
src/K681Studio.Core     HID transports, K681 profile, config page, RGB planes, key bindings, macros
src/K681Studio.Probe    Hardware probe and protocol diagnostics
src/K681Studio.App      WinUI 3 app (dashboard, lighting, per-key, keymap, macros, music, knob, profiles)
tests/K681Studio.Tests  Protocol/codec tests
tools/                  Profile and icon generators
docs/                   Protocol notes and screenshots
```

## Credits

The BYCOMBO / "3632" framing and the AULA F99 Pro protocol notes were essential references:

- [xx12ek/aula-f99-pro-hub](https://github.com/xx12ek/aula-f99-pro-hub) — MIT protocol notes and device profile data.
- [YassineSawahi/omarchy-peripheral-battery](https://github.com/YassineSawahi/omarchy-peripheral-battery) — K681 2.4G receiver notes.
- [HidSharp](https://github.com/IntergatedCircuits/HidSharp), [NAudio](https://github.com/naudio/NAudio), [H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet).

K681 Studio is not affiliated with Redragon. Redragon and K681 are trademarks of their respective owners. The app ships no OEM binaries, skins or text assets.

## License

MIT — see [LICENSE](LICENSE).
