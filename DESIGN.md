---
name: K681 Studio
description: Dragon's Desk — an obsidian-and-silver desktop with dragon-red accents, a restored dragon crest and a 1:1 mint/white MG K681 keyboard (with the CGC cream/forest/plum variant kept) lit from beneath the keycaps.
colors:
  obsidian: "#0d0e11"
  slate-deep: "#111317"
  rail-graphite: "#101216"
  panel-graphite: "#16181d"
  raised-graphite: "#1e2128"
  active-graphite: "#282c35"
  hairline-steel: "#343945"
  hairline-soft: "#252933"
  silver-white: "#eef0f4"
  silver: "#b9bfcc"
  steel-silver: "#8a92a3"
  dragon-red: "#f05252"
  ember-hover: "#ff6b6b"
  crimson-soft: "rgba(240, 82, 82, 0.14)"
  deep-ember-ink: "#1a0707"
  dragon-crest-red: "#e10600"
  ember-green: "#7bd88f"
  brass-amber: "#e3b341"
  warning-coral: "#ff7b72"
  warning-coral-soft: "rgba(255, 123, 114, 0.12)"
  signal-blue: "#79c0ff"
  focus-coral: "#ff9a9a"
  scroll-steel: "#3f4552"
  cloud-field: "#f1f2f4"
  cloud-deep: "#e9ebef"
  cloud-rail: "#eceef2"
  pure-panel: "#ffffff"
  cloud-raised: "#f3f4f6"
  cloud-active: "#e7e9ee"
  hairline-cloud: "#d3d7df"
  hairline-cloud-soft: "#e4e7ed"
  ink: "#171a1f"
  ink-secondary: "#4d535e"
  ink-muted: "#636a76"
  dragon-red-light: "#c92a2a"
  dragon-red-light-hover: "#a81f1f"
  stage-graphite: "#15171c"
  stage-deep: "#0e1014"
  keycap-alpha-hi: "#d5efd4"
  keycap-alpha: "#c7e4c6"
  keycap-alpha-skirt: "#9bb99c"
  keycap-alpha-skirt-deep: "#7b987f"
  keycap-alpha-legend: "#22382b"
  keycap-mod-hi: "#c5e9d8"
  keycap-mod: "#b1d8c6"
  keycap-mod-skirt: "#7eab98"
  keycap-mod-skirt-deep: "#5e8b7a"
  keycap-mod-legend: "#f8fbf9"
  keycap-accent-hi: "#90bfaa"
  keycap-accent: "#7aab93"
  keycap-accent-skirt: "#4d7f6d"
  keycap-accent-skirt-deep: "#325e4f"
  keycap-accent-legend: "#f7fbf9"
  case-white: "#f6f9f7"
  case-white-deep: "#d7e2dc"
  deck-mint-white: "#eef3ef"
  shell-mint: "#8ab9a6"
  shell-mint-deep: "#669987"
  cgc-alpha-hi: "#fbf8f1"
  cgc-alpha: "#f2eee4"
  cgc-alpha-skirt: "#cdc6b5"
  cgc-alpha-legend: "#1d3a27"
  cgc-mod: "#6f8d73"
  cgc-mod-skirt: "#3a5a3f"
  cgc-accent: "#695356"
  cgc-accent-skirt: "#39292c"
  cgc-accent-legend: "#f5f0e4"
  cgc-case: "#ede8dc"
  cgc-shell: "#3a5942"
typography:
  display:
    fontFamily: "Archivo, Noto Sans Arabic, Segoe UI, system-ui, sans-serif"
    fontSize: "28px"
    fontWeight: 700
    lineHeight: 1.1
    letterSpacing: "-0.022em"
    fontVariation: "\"wdth\" 108"
  title:
    fontFamily: "Archivo, Noto Sans Arabic, Segoe UI, system-ui, sans-serif"
    fontSize: "18px"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "-0.015em"
  body:
    fontFamily: "Archivo, Noto Sans Arabic, Segoe UI, system-ui, sans-serif"
    fontSize: "13px"
    fontWeight: 400
    lineHeight: 1.45
  label:
    fontFamily: "Archivo, Noto Sans Arabic, Segoe UI, system-ui, sans-serif"
    fontSize: "12px"
    fontWeight: 600
    lineHeight: 1.4
  micro:
    fontFamily: "Archivo, Noto Sans Arabic, Segoe UI, system-ui, sans-serif"
    fontSize: "11px"
    fontWeight: 600
    lineHeight: 1.3
  arabic:
    fontFamily: "Noto Sans Arabic, Segoe UI, Tahoma, sans-serif"
    fontSize: "13px"
    fontWeight: 400
    lineHeight: 1.55
rounded:
  xs: "4px"
  sm: "6px"
  md: "8px"
  lg: "12px"
  xl: "16px"
spacing:
  "1": "4px"
  "2": "8px"
  "3": "12px"
  "4": "16px"
  "5": "20px"
  "6": "24px"
  "7": "32px"
  "8": "40px"
components:
  button-primary:
    backgroundColor: "{colors.dragon-red}"
    textColor: "{colors.deep-ember-ink}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
    typography: "{typography.label}"
  button-primary-hover:
    backgroundColor: "{colors.ember-hover}"
  button-secondary:
    backgroundColor: "{colors.raised-graphite}"
    textColor: "{colors.silver-white}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
  button-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.silver}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
  input:
    backgroundColor: "{colors.raised-graphite}"
    textColor: "{colors.silver-white}"
    rounded: "{rounded.md}"
    padding: "6px 10px"
    height: "34px"
  panel:
    backgroundColor: "{colors.panel-graphite}"
    textColor: "{colors.silver-white}"
    rounded: "{rounded.lg}"
    padding: "18px"
  nav-item-active:
    backgroundColor: "{colors.crimson-soft}"
    textColor: "{colors.silver-white}"
    rounded: "{rounded.md}"
    padding: "0 9px"
    height: "36px"
  tag-accent:
    backgroundColor: "{colors.crimson-soft}"
    textColor: "{colors.dragon-red}"
    rounded: "{rounded.sm}"
    padding: "3px 8px"
  stage:
    backgroundColor: "{colors.stage-graphite}"
    textColor: "{colors.silver-white}"
    rounded: "{rounded.xl}"
  keycap:
    backgroundColor: "{colors.keycap-alpha}"
    textColor: "{colors.keycap-alpha-legend}"
    rounded: "0.66cqw"
---

# Design System: K681 Studio

## Overview

**Creative North Star: "Dragon's Desk"**

K681 Studio is an obsidian-and-silver desktop with dragon-red accents and a restored dragon crest. The 1.5 review direction replaced the earlier woven-desk experiment with a cleaner, more focused dark tool: neutral graphite panels, crisp hairline rules, Archivo lettering, one dragon-red accent, and no textile textures, stitches or decorative hatch. The product's dragon identity is carried by the crest mark, multi-size app/tray icon and a compact red music badge on the OSD.

The signature move is the live keyboard stage: a 1:1 replica of the owner's K681MG-RGB-PRO **MG** colorway on a clean dark graphite stage. The 657×276 OEM layout is expanded into sculpted MDA-style keycaps with distinct top faces, sloped skirts and printed legends: pale-mint alphas with dark green legends, medium-mint modifiers (Tab, Caps Lock, Shift, Ctrl, Win, Alt, Fn, Backspace, F5–F8, Ins/Del/PgUp/PgDn) with white legends, deep-mint accents (Esc, Enter, Space, arrows) with white legends, white top housing, pale recessed deck, mint-green lower shell rim, red/amber/green A-M-battery status LEDs, knob well and mint knurled knob with a brushed top. The previous **CGC** colorway (cream alphas, forest-green modifiers, plum accents, cream housing, green shell, plum knob) is kept as a second token set (`kb[data-variant="cgc"]`) ready for future automatic variant selection. Lighting is rendered **under the keycaps**, never by filling the caps: an LED layer behind the keys paints the firmware effects, per-key RGB table or live music frames as colored halos around the keycap edges and gaps, while the keycaps keep their physical colors. A soft stage wash samples the same real light. Both wash and under-key light fade out when lighting is off or brightness is zero. The effect list mirrors the 17 effects exposed by the original Redragon software.

Everything else stays standard and familiar: a left navigation rail, a top context bar, flat panels with hairline rules, and standard web controls. Device truth sits beside the controls it governs — linked capability, cached/live configuration state, and the battery limitation ("Fn+Alt on keyboard"). English and Arabic RTL are both first-class, and the light theme turns the desk into cool cloud-white surfaces while keeping the stage dark around the MG keyboard.

**Key Characteristics:**
- Obsidian-charcoal ground (`#0d0e11`) with silver-white text (`#eef0f4`) and one dragon-red accent (`#f05252`).
- Dragon crest red (`#e10600`) brand tile carrying the white dragon emblem, with a matching multi-size app/tray icon.
- Self-hosted Archivo variable for Latin text; Noto Sans Arabic for Arabic RTL.
- Flat tonal panels with hairline steel rules; depth appears only as soft ambient shadow on panels, popovers and toasts, and as a restrained inset stage surface.
- One clean dark graphite stage per key-bearing surface; the real MG keyboard render keeps its mint/white colors (CGC variant retained, not yet auto-selected) and receives its lighting from an LED layer beneath the keycaps.
- The supported effect list matches the original software exactly (17 entries); the three undefined table-only effects are not offered.
- Honest, unit-bearing controls: brightness `0–4`, speed `0–4`, sleep in minutes, device labels, link-specific capability notes.
- Nine main pages (Device, Lighting, Per-key, Keymap, Macros, Knob, Music, Profiles, Settings), a WebView2 tray flyout and a compact icon-only OSD share the same tokens.

## Colors

A neutral obsidian, graphite and silver palette activated by dragon red; no olive, linen or warm textile cast.

### Primary
- **Dragon Red** (`#f05252`, hover `#ff6b6b`): primary buttons, active navigation labels/icons, selected key borders, focus accents, selected swatches and status highlights.
- **Crimson Soft** (`rgba(240, 82, 82, 0.14)`): active navigation fill, selected rows, media mark backgrounds and accent tags.
- **Deep Ember Ink** (`#1a0707`): text and icons placed on Dragon Red, including primary buttons.
- **Dragon Crest Red** (`#e10600`): the brand tile behind the white dragon mark (brand mark, boot mark and flyout mark); matches the app icon's red field.

### Neutral
- **Obsidian** (`#0d0e11`): application ground; **Slate Deep** (`#111317`) for the flyout and boot ground; **Rail Graphite** (`#101216`) for the navigation rail.
- **Panel Graphite** (`#16181d`), **Raised Graphite** (`#1e2128`), **Active Graphite** (`#282c35`): flat panel, control and hover surfaces. Hairlines use **Hairline Steel** (`#343945`) and **Hairline Soft** (`#252933`).
- **Silver White** (`#eef0f4`), **Silver** (`#b9bfcc`), **Steel Silver** (`#8a92a3`): primary, supporting and hint text on dark surfaces.
- **Stage Graphite** (`#15171c` / `#0e1014`): the clean stage surface behind the keyboard; stays dark in both themes.
- **MG Keycaps & Case** (default, owner's K681MG-RGB-PRO MG colorway): pale-mint alphas (`#d5efd4` → `#c7e4c6` → `#b8d7b9` top face; `#b2cfb1` → `#9bb99c` → `#7b987f` skirt) with dark green legends (`#22382b`); medium-mint modifiers (`#c5e9d8` → `#b1d8c6` → `#9ec6b4` face; `#99c3b2` → `#7eab98` → `#5e8b7a` skirt) with white legends (`#f8fbf9`); deep-mint accents (`#90bfaa` → `#7aab93` → `#689982` face; `#649681` → `#4d7f6d` → `#325e4f` skirt) for Esc, Enter, Space, arrows and the knob. **Case White** (`#ffffff` → `#f6f9f7` → `#d7e2dc`) builds the top housing, **Deck Mint-White** (`#eef3ef`) the recessed plate, and **Shell Mint** (`#a9d2c1` → `#8ab9a6` → `#669987`) the lower rim; status dots are red (A), amber (M) and green (battery).
- **CGC Variant (kept for future auto-switching)**: the cream/forest-green/plum Matcha colorway (`#fbf8f1`/`#f2eee4` alphas with `#1d3a27` legends; `#89a48b`/`#6f8d73` modifiers with `#f5f1e4` legends; `#826b6b`/`#695356` accents with `#f5f0e4` legends; cream `#ede8dc` housing, `#3a5942` green shell and plum knob) lives under `.kb[data-variant="cgc"]` and `Keyboard({ variant: 'cgc' })`.

### Semantic & Light Theme
- **Ember Green** (`#7bd88f`), **Brass Amber** (`#e3b341`), **Warning Coral** (`#ff7b72`), **Signal Blue** (`#79c0ff`): connected/available, cached/warning, error/danger and informational cues.
- Light theme uses **Cloud Field** (`#f1f2f4`) as the ground, **Pure Panel** (`#ffffff`) / **Cloud Raised** (`#f3f4f6`) / **Cloud Active** (`#e7e9ee`) for surfaces, **Hairline Cloud** (`#d3d7df`) for rules, and **Ink** (`#171a1f`) / **Ink Secondary** (`#4d535e`) / **Ink Muted** (`#636a76`) for text. **Dragon Red Light** is `#c92a2a` (hover `#a81f1f`) with white button text, keeping small text and buttons above 4.5:1 on white and cloud surfaces.

### Named Rules
**The Under-Key Light Rule.** Lighting is shown beneath the keycaps — colored LEDs glow around keycap edges and gaps while the mint (or CGC cream/forest/plum) caps stay unlit; never fill the caps with solid color. All preview light must be derived from the keyboard's actual effect, palette, per-key RGB table or live music frame and follow brightness `0–4` and speed `0–4`; it stays off when lighting is off or brightness is zero.

**The Link Truth Rule.** Every capability value carries its honest unit and link limit beside the control: lighting/sleep work over all links; per-key, keymap, macros and music frames say "USB only" off USB; battery says "Fn+Alt on keyboard".

## Typography

**Display / Body / Arabic Fonts:** Self-hosted **Archivo** variable (`web/fonts/archivo-latin-var.woff2`, weights 100–900, width axis) with Noto Sans Arabic fallback; **Noto Sans Arabic** variable (`web/fonts/noto-sans-arabic-var.woff2`) for Arabic. No system display faces are used, and every icon is an authored 24px stroke SVG (1.7 stroke, round caps) rather than a glyph or emoji.

### Hierarchy
- **Display / Page Title** (700, 28px, line-height 1.1, tracking −0.022em, width 108%): every page `h1`.
- **Section / Panel Title** (600, 14–15px; profile name 700, 22px): panel headers and selected profile detail.
- **Title** (700, 18px, line-height 1.2, tracking −0.015em): boot title and larger emphasis.
- **Body** (400, 13px, line-height 1.45): controls, list rows, descriptions; body measure capped around 65–75 characters with `.hint` at 68ch.
- **Label** (600, 12px): field labels, buttons, tabs, chips.
- **Micro** (600, 11px, tabular numerals where numeric, LTR isolated): hints, steps, status pills, stage meta and labels; Arabic micro labels drop uppercase tracking.
- **Boot / Version** (10–11px): rail footer and version tag.

## Layout

The app is a two-column shell: a 236px left rail (collapsed to 64px at ≤1180px) and a fluid main column with a 56px top context bar. Page content scrolls inside `.content` with 16px top, 28px side and 18px bottom padding; `.page` stacks sections with a 14px gap and caps at 1440px. Page heads pair an `h1` and subtitle on the start side with actions on the end side.

The Device home uses a 1fr / 340px grid: the stage panel takes the flexible column and the quick-controls panel sits beside it. Secondary pages use page-specific grids (`320px | 1fr` for Lighting, `1fr | 340px` for Per-key, Music and Keymap, `340px | 1fr` for Macros, `360px | 1fr` for Profiles, two equal columns for Settings) and collapse to single-column layouts with paired side panels at ≤1180px / ≤960px. At ≤960px the rail is already icon-only, page heads stack, and keyboard panels keep their own horizontal scroll. At ≤520px the topbar compacts (device name and profile name hidden, status pill retained), page padding drops to 12px, and the stage shortens.

The tray flyout is a fixed 404px web card whose measured height (180–640px) is sent to the host window; the host clips the window to an 18px rounded region and positions it near the notification area. Spacing follows a 4px-based scale: 4, 8, 12, 16, 20, 24, 32, 40px.

## Elevation & Depth

The world is flat by default: hierarchy comes from neutral tonal steps (obsidian → panel graphite → raised graphite), 1px hairline rules, and ambient shadow only where a floating layer exists.

**Shadow Vocabulary**
- **Panel ambient** (`0 20px 46px -32px rgba(0, 0, 0, 0.85), 0 1px 0 rgba(255, 255, 255, 0.03) inset`): flat panels in dark theme; light theme uses a cool low-opacity equivalent.
- **Popover / Toast** (`0 24px 58px -20px rgba(0, 0, 0, 0.7)`): dialogs, toasts and floating surfaces.
- **Stage inset** (`inset 0 1px 0 rgba(238,240,244,.05), 0 14px 30px -26px rgba(0,0,0,.9)`): the dark stage surface inset into the panel.
- **Keycap lift** (`0 1px 0 rgba(0,0,0,.42), inset 0 1px 0 rgba(255,255,255,.08)`): keys sit on the stage like physical caps; colored keys add a subtle top highlight.
- **Swatch / brand** (`inset 0 1px 0 rgba(255,255,255,.18), 0 2px 4px rgba(0,0,0,.25)`): color chips and brand tile.

Motion is sparse and functional: 160ms standard transitions on colors/surfaces, 240ms slow transitions, and one authored ambient moment — the stage light wash drifting slowly (`washDrift`, 7–22s alternate, faster with higher speed). Under-key effect previews are strictly tied to the selected speed `0–4` through a reduced, non-linear time ramp (`SPEED_FACTORS = [0.14, 0.24, 0.36, 0.52, 0.72]`), because the firmware animations are much slower than real-time loops: even speed 4 takes a couple of seconds per sweep. The wash is removed for custom/off states and under `prefers-reduced-motion`, and all other animation collapses to 0.001ms there.

## Shapes

Radii step 4 / 6 / 8 / 12 / 16px (`xs/sm/md/lg/xl`). Panels use 12px radii; primary buttons and inputs 8px; small buttons 6px; swatches 9px; modals and toasts 8px; the flyout card and brand tiles use 10px / 18px radii; the OSD card is 14px. The stage uses a 16px radius and a clean 1px solid hairline border — no dashed stitching or textile hatch anywhere.

Switches are 36×20px pills with a 14px thumb; the active knob is a 172px concentric dial with solid ring outlines; media mode adds a 1px Dragon Red ring. The 657×276 MG keyboard is drawn from the real K681 profile: the KB.ini key rects are expanded by 5.2px horizontally and 4px vertically into sculpted MDA-style caps (`.66cqw` base radius, inset top-face dish `.68cqw`), inside a 98.2% white top housing with a recessed pale deck and a mint lower shell peeking out at the bottom and right (the CGC variant swaps these tokens to cream housing and green shell). The mint knob sits at 90.18% / 5.07% (7% width) in a recessed well at 89.25% / 3%, with colored A/M/battery status dots in the strip at 89.6% / 24.6% (plum knob on CGC). A clipped, blurred canvas sits between the deck and keycaps for the under-key LED layer.

## Components

**Dragon crest & brand tile.** The white dragon head emblem sits on a `#e10600` rounded tile for the rail, boot and flyout. The app/tray icon uses the same crest on a rounded red gradient tile, legible from 16px to 256px. The emblem comes from the refreshed dragon mark; the old generic icon is replaced.

**Buttons.** Dragon-red primary, raised-graphite secondary, transparent ghost, and outlined danger variants share 34px height, 12px horizontal padding, 8px radius and 600-weight 13px labels; small variants drop to 28px height and 6px radius. Hover shifts surface one tonal step or brightens red; active nudges 1px down; disabled is 45% opacity; focus-visible uses a 2px `--focus` ring offset 2px. Icon-only buttons are 32px with 16px stroke icons.

**Inputs, selects and number fields.** Raised-graphite fill, hairline border, 8px radius, 34px min height; hover brightens the border, focus uses Dragon Red border plus 1px ring. Selects use an authored chevron overlay and 30px end padding; numeric inputs are LTR and tabular.

**Switches and sliders.** Switches are pill-shaped Dragon Red when checked with deep-ember thumb; RTL flips thumb travel. Range inputs are LTR-isolated with a Dragon Red filled track (`--fill`) and a silver thumb ringed in red; step buttons are 26px rounded squares beside tabular readouts.

**Panels and hairlines.** Flat graphite panels (`1px solid var(--line)`, 18px padding, 12px radius) group content. Sections inside a panel are divided by 1px soft hairlines, never nested cards. Panel headers pair a 600-weight title with optional subtle sub-label and small actions.

**Navigation rail and topbar.** The rail carries the dragon crest tile, nine icon+label items, and a footer with link dot, device model/identity and version. The active item receives a crimson-soft fill, 600 weight and red icon. The topbar shows device name, link status pill, profile chip, language button, theme button, refresh and reconnect; all are present in English/Arabic and light/dark.

**Stage and live keyboard (signature).** The dark graphite stage combines a subtle vertical gradient, a clean solid hairline border, top-left model/link meta and a bottom-end capability label (battery `Fn+Alt` or active effect). The keyboard is a 1:1 K681MG-RGB-PRO replica defaulting to the MG colorway: 81 sculpted keycaps in pale mint (alphas, F1–F4, F9–F12) with dark legends, medium mint (Tab, Caps Lock, Shift, Ctrl, Win, Alt, Fn, Backspace, F5–F8, Ins/Del/PgUp/PgDn) with white legends, and deep mint (Esc, Enter, Space, arrows) with white legends, each with a slant-sided skirt and inset top face carrying its printed legend or shifted symbol pair; white housing with recessed deck, mint lower shell, red/amber/green A/M/battery indicator LEDs and a knurled mint knob with ridged brushed top. The CGC colorway is retained via `data-variant="cgc"` (and `Keyboard({ variant: 'cgc' })`) for future auto-selection by connected keyboard. A clipped LED canvas under the keycaps renders colored spill around each cap for the selected firmware effect (all 17 OEM-listed effects have representative motion patterns), the per-key RGB table, or live music frames; keycaps keep their physical colors. The wash uses three CSS color slots (`--wash-a/b/c`) and one opacity from brightness `0–4` (`0, .15, .25, .35, .46`). The preview speed ramp runs strictly from the selected speed `0–4`.

**Tags, list rows and empty states.** Tags are 11px chips with 6px radius; accent tags use crimson-soft fill and Dragon Red text. List rows are buttons with 8px radius, hover raised fill, selected crimson-soft fill, title + muted sub-line and optional "ACTIVE" badge. Empty states use a 38px rounded icon tile, title and short explanatory copy.

**Dialogs, notices and toasts.** Native `<dialog>` modals with dimmed backdrop, 20px card padding and end-aligned actions. Status notices are full-border strips with a leading icon and optional inline action; toasts stack bottom-end with a colored leading icon and soft popover shadow. Both announce via `role=status`/`alert` and never use a one-sided accent bar.

**Flyout and OSD.** The flyout repeats the obsidian slate background at 404px width in four flat panels: profiles (select + Manage, or empty-state copy), lighting (switch, effect + Next, brightness/speed steppers), media mode, and Open/Settings/Exit actions. The OSD is a 168×92 DIP neutral graphite card; active media mode shows a 44px Dragon Crest Red badge with a white double eighth note, inactive shows a dark badge with pause bars.

## Do's and Don'ts

### Do:
- **Do** derive the stage wash and keyboard preview from the device's real effect colour, palette, RGB table or music frame, and turn it off at lighting off / brightness 0.
- **Do** keep the obsidian / graphite / silver palette with dragon-red accents committed in dark and light themes; keep the stage dark while the keyboard keeps its physical mint/white MG colorway (with the CGC variant preserved for future detection).
- **Do** render lighting under the keycaps with the LED canvas, driven by the real effect/RGB/music frame, brightness and the selected speed `0–4` (calibrated slow time ramp); keep keycap tops unlit.
- **Do** show exactly the 17 effects defined by the original software; never expose effects 6/14/18 that leave the firmware dark.
- **Do** use the white dragon crest on its red tile for brand, flyout, boot and app/tray icon.
- **Do** keep the UI flat and clean with hairline borders and neutral tonal steps; no textile metaphors or decorative textures.
- **Do** pair numeric quick controls with their real units (`0 / 4`, `min`, `ms`, `s`) and capability/link truth beside them.
- **Do** use self-hosted Archivo and Noto Sans Arabic; isolate numbers and LTR technical labels with `dir="ltr"` inside Arabic RTL.
- **Do** render device limits honestly: cached/not-loaded notices, USB-only labels, Fn+Alt battery instruction, and elevated-app media-mode warning.
- **Do** keep focus-visible rings, 4.5:1 small-text contrast and reduced-motion handling across both themes.

### Don't:
- **Don't** reintroduce woven, linen, stitched or olive textile styling; the user rejected the woven look.
- **Don't** turn the interface into neon gamer clutter: no glowing outlines, glassmorphism, hero-metric templates, or competing card grids.
- **Don't** add kickers/eyebrows, gradient text, hard offset shadows, or one-sided accent stripes inside rounded boxes.
- **Don't** replace authored 24px stroke icons with emoji, Unicode glyphs, or mixed icon sets.
- **Don't** fill keycaps with solid LED color or recolor the keyboard dark; light comes from under the buttons.
- **Don't** introduce decorative glow or animation unrelated to real keyboard light; the stage wash is the only ambient effect.
- **Don't** invent battery percentages, firmware-update paths, or background polling; preserve verified writes, snapshots/restore and the stale-page guard.
- **Don't** fake device geometry, link status, profile activation, or Arabic mirroring with hard-coded English-only layouts.
