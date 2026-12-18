---
version: 1
slug: "src-k681studio-app-web-index-html"
primary_target: "src/K681Studio.App/web/index.html"
related_targets: ["src/K681Studio.App/web/flyout.html","src/K681Studio.App/Services/OsdOverlay.cs"]
---

# Surface brief — K681 Studio app UI

## Scope

Whole app UI in the WebView2 web layer: main window (Device/Home, Lighting, Per-key, Keymap, Macros, Knob, Music, Profiles, Settings), notification-area tray flyout, and media-mode OSD. The WinUI 3 host, C# device backend, tray icon, wake watcher, keyboard hook, backups, and device-safety behavior remain.

## Mode

Operate.

## Audience

K681MG-RGB-PRO / Cyrus Pro owners on Windows 10/11, daily tweakers and power users equally.

## Job

Open the app and see the real keyboard and link state immediately; perform daily lighting, media-mode, sleep, and profile actions on the Device home in seconds; descend into per-key, keymap, macros, music, profiles, and settings without losing context; use the tray flyout for quick actions; understand what each connection actually supports.

## Proof

Real device state and honest limits: live keyboard preview, current effect/brightness/speed/sleep, active profile or "Using keyboard settings", link status, verified writes and snapshots, no fabricated battery percentage, no fake hardware.

## Constraints

All existing features and device safety preserved. WebView2 UI inside the Windows host. English/Arabic RTL and light/dark both first-class. Standard web controls. No background polling; no firmware updates. Brand identity open: the new world may replace the dragon mark and red accent.

## Direction

## Direction contract

**THESIS:** A warm woven desk surface that catches the keyboard's real light; refuses both neon gamer utility and generic SaaS dashboard.

**OWN-WORLD:** Committed olive-charcoal and linen palette with a thread-orange accent, Archivo type, flat panels and hairline thread rules; the live keyboard sits on a stitched woven mat where one soft light wash takes the current lighting color and brightness. Navigation and controls stay standard and familiar.

**STORY:** The owner sees their actual keyboard under its real light, makes daily lighting/media/sleep/profile changes in seconds, and can descend into per-key, keymap, macros, music, profiles, and settings while knowing exactly what the connected link supports.

**FIRST VIEWPORT:** Left rail with woven brand mark and nine nav items; top context bar with device name, link dot, profile chip, language/theme/reconnect; main grid with a large live keyboard-on-mat stage (effect name and brightness/speed readouts) and a right quick-controls panel (lighting switch, next effect, brightness 0–4, speed 0–4, media mode, sleep, Save as profile); bottom strip with deep-tool links and link truth. Primary actions live in the right panel; the stage is read-only display; no hero and no card grid.

**FORM:** Grounded direction 5 of 7 (desk mat / textile weave); seed:27477a08339fc2af.

**FINISH:** "unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance"
