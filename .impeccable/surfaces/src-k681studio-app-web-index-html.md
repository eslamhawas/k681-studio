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

Real device state and honest limits: live 1:1 MG K681 keyboard replica (mint/white keycaps, white housing, mint shell, mint knob; CGC cream/forest-green/plum variant kept for future detection) with under-key LED animations, current effect/brightness/speed/sleep, active profile or "Using keyboard settings", link status, verified writes and snapshots, no fabricated battery percentage, no fake hardware.

## Constraints

All existing features and device safety preserved. WebView2 UI inside the Windows host. English/Arabic RTL and light/dark both first-class. Standard web controls. No background polling; no firmware updates. Brand identity: dragon crest restored and refreshed per user feedback; woven/linen/stitch direction rejected.

## Direction

**Dragon's Desk** — user-directed revision of the 1.5 UI after reviewing the Woven Desk build.

- **THESIS:** A clean obsidian-and-graphite desktop with silver text, dragon-red accents and a restored dragon crest; refuses neon gamer clutter, generic SaaS dashboards, and all woven/linen/stitch textile motifs.
- **OWN-WORLD:** Neutral charcoal/graphite palette (`#0d0e11`, `#16181d`, `#eef0f4`) with one dragon-red accent (`#f05252` dark / `#c92a2a` light) and dragon crest red (`#e10600`); Archivo + Noto Sans Arabic; flat panels and hairline rules; a clean dark graphite stage with a 1:1 K681MG-RGB-PRO MG keyboard replica (pale-mint alphas, medium-mint modifiers, deep-mint accents, white case, mint lower shell, mint knurled knob; CGC cream/forest-green/plum variant kept as a second token set for future detection) whose lighting glows from beneath the keycaps (LED canvas) with one soft real-light stage wash; effect previews follow the selected speed 0–4 on a calibrated slow ramp; the effect list matches the 17 OEM-listed effects; white dragon emblem supplied by the owner (Gemini-generated source, keyed to a transparent mark) on the brand tile and app/tray icon.
- **STORY:** The owner sees their actual keyboard under its real light on a clean stage, makes daily lighting/media/sleep/profile changes in seconds, and descends into per-key, keymap, macros, music, profiles and settings while knowing exactly what the connected link supports.
- **FIRST VIEWPORT:** Left rail with dragon crest tile and nine nav items; top context bar with device name, link dot, profile chip, language/theme/refresh/reconnect; main grid with a large live keyboard stage and a right quick-controls panel (lighting switch, next effect, brightness 0–4, speed 0–4, media mode, sleep, save as profile); bottom strip with deep-tool links and link truth. Action controls in the right panel; the stage is read-only; no hero, no card grid, no textile pattern.
- **FORM:** Code-led WebView2 build; no approved comp. User supplied a new dragon emblem and asked to remove the woven treatment and keep version 1.5.0.

## Finish

Finish review, DESIGN.md, design.json and shipping raster provenance are kept current. App/tray icon uses the new dragon crest; old woven assets are removed.
