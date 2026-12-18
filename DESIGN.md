---
name: K681 Studio
description: Woven Desk — a warm woven desk surface that catches the keyboard's real light.
colors:
  olive-charcoal: "#11140f"
  olive-charcoal-raised: "#151a13"
  rail-olive: "#141811"
  panel-olive: "#1a2018"
  panel-olive-raised: "#222a20"
  panel-olive-active: "#2b3529"
  hairline-olive: "#313d31"
  hairline-olive-soft: "#253024"
  linen: "#eee8d8"
  linen-secondary: "#bdb9a5"
  linen-muted: "#928f7c"
  thread-orange: "#e86a33"
  thread-orange-hover: "#f47e48"
  thread-orange-soft: "rgba(232, 106, 51, 0.14)"
  espresso-ink: "#1b0e06"
  moss-green: "#a7c957"
  loom-yellow: "#e3b23c"
  brick-red: "#ee7668"
  sky-thread: "#8fb2bf"
  linen-field-light: "#ede7d9"
  panel-linen-light: "#f7f2e8"
  panel-linen-raised-light: "#efe8da"
  panel-linen-active-light: "#e4dbc9"
  hairline-linen-light: "#d0c5b1"
  ink: "#1b2018"
  ink-secondary: "#565b4c"
  ink-muted: "#666a5a"
  thread-orange-light: "#ad4113"
  thread-orange-hover-light: "#973710"
  espresso-ink-light: "#fff8f0"
  mat-olive: "#1a2017"
  mat-olive-deep: "#12170f"
  key-olive: "#283126"
  key-olive-deep: "#1e261c"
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
    backgroundColor: "{colors.thread-orange}"
    textColor: "{colors.espresso-ink}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
    typography: "{typography.label}"
  button-primary-hover:
    backgroundColor: "{colors.thread-orange-hover}"
  button-secondary:
    backgroundColor: "{colors.panel-olive-raised}"
    textColor: "{colors.linen}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
  button-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.linen-secondary}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "34px"
  input:
    backgroundColor: "{colors.panel-olive-raised}"
    textColor: "{colors.linen}"
    rounded: "{rounded.md}"
    padding: "6px 10px"
    height: "34px"
  panel:
    backgroundColor: "{colors.panel-olive}"
    textColor: "{colors.linen}"
    rounded: "{rounded.lg}"
    padding: "18px"
  nav-item-active:
    backgroundColor: "{colors.thread-orange-soft}"
    textColor: "{colors.linen}"
    rounded: "{rounded.md}"
    padding: "0 9px"
    height: "36px"
  tag-accent:
    backgroundColor: "{colors.thread-orange-soft}"
    textColor: "{colors.thread-orange}"
    rounded: "{rounded.sm}"
    padding: "3px 8px"
  woven-mat:
    backgroundColor: "{colors.mat-olive}"
    textColor: "{colors.linen}"
    rounded: "{rounded.xl}"
  key-switch:
    backgroundColor: "{colors.key-olive}"
    textColor: "{colors.linen}"
    rounded: "5px"
---

# Design System: K681 Studio

## Overview

**Creative North Star: "Woven Desk"**

K681 Studio is a warm woven desk surface that catches the keyboard's real light. The interface refuses both neon gamer utility and the generic SaaS dashboard: no glass cards, no glowing outlines, no hero metrics. Instead it commits to an olive-charcoal and linen material world with a single thread-orange accent, Archivo lettering, flat panels, hairline thread rules, and one dark stitched mat on which the user's actual keyboard sits.

The signature move is the live keyboard stage. The mat is a dark woven textile with a dashed stitch inset; one soft, blurred light wash travels across it, sampled from the keyboard's real effect accent and palette color. In per-key/custom mode the wash samples the actual RGB table, and in Music mode it follows the incoming audio frames. The wash fades out when lighting is off or brightness is zero, so the interface never lights up for a keyboard that is dark.

The rest of the app stays standard and familiar: a left navigation rail, a top context bar, flat panels with hairline rules, and standard web controls. Device truth is visual material too — linked capability, cached/live configuration state, and the battery limitation ("Fn+Alt on keyboard") sit beside the controls they govern. English and Arabic RTL are both first-class, and the light theme turns the desk surface into linen while keeping the mat dark.

**Key Characteristics:**
- Olive-charcoal ground (`#11140f`) with linen text (`#eee8d8`) and one thread-orange accent (`#e86a33`).
- Self-hosted Archivo variable for Latin text; Noto Sans Arabic for Arabic RTL.
- Flat tonal panels with hairline rules; depth appears only as soft ambient shadow on panels, popovers and toasts, and as inset shadow on the recessed mat.
- A single dark stitched woven mat per key-bearing surface; the light wash is the only ambient glow in the product.
- Honest, unit-bearing controls: brightness `0–4`, speed `0–4`, sleep in minutes, mask/consumer labels, link-specific capability notes.
- Nine main pages (Device, Lighting, Per-key, Keymap, Macros, Knob, Music, Profiles, Settings), a WebView2 tray flyout, and a compact icon-only OSD share the same tokens.

## Colors

A committed olive-charcoal and linen palette, warmed by thread orange and cooled only by the small semantic set.

### Primary
- **Thread Orange** (`#e86a33`, hover `#f47e48`): primary buttons, active navigation labels/icons, selected key borders, focus accents, the stitched-card highlight and the active OSD badge.
- **Thread Soft** (`rgba(232, 106, 51, 0.14)`): active navigation fill, selected rows, media mark backgrounds and accent tags.
- **Espresso Ink** (`#1b0e06`): text and icons placed on Thread Orange, including the brand mark and primary buttons.

### Neutral
- **Olive Charcoal** (`#11140f`): application ground; **Raised** (`#151a13`) for the flyout and boot ground; **Rail Olive** (`#141811`) for the navigation rail.
- **Panel Olive** (`#1a2018`), **Raised** (`#222a20`), **Active** (`#2b3529`): flat panel, control and hover surfaces. Hairlines use **Hairline Olive** (`#313d31`) and **Soft** (`#253024`).
- **Linen** (`#eee8d8`), **Linen Secondary** (`#bdb9a5`), **Linen Muted** (`#928f7c`): primary, supporting and hint text on dark surfaces.
- **Mat Olive** (`#1a2017` / `#12170f`) and **Key Olive** (`#283126` / `#1e261c`): the stitched desk mat and keycaps. These stay dark in both themes.

### Semantic & Light Theme
- **Moss Green** (`#a7c957`), **Loom Yellow** (`#e3b23c`), **Brick Red** (`#ee7668`), **Sky Thread** (`#8fb2bf`): connected/available, cached/warning, error/danger and informational cues.
- Light theme uses **Linen Field** (`#ede7d9`) as the ground, **Panel Linen** (`#f7f2e8`) / **Raised** (`#efe8da`) / **Active** (`#e4dbc9`) for surfaces, **Hairline Linen** (`#d0c5b1`) for rules, and **Ink** (`#1b2018`) / **Ink Secondary** (`#565b4c`) / **Ink Muted** (`#666a5a`) for text. **Thread Orange Light** is darkened to `#ad4113` (hover `#973710`) and **Espresso Ink Light** becomes `#fff8f0` so small text stays above 4.5:1 on linen panels.

### Named Rules
**The Real Light Rule.** The mat wash and keyboard colors must be derived from the keyboard's actual effect accent, palette color, per-key RGB table or live music frame, scaled by brightness `0–4`; never invent decorative glow when the keyboard is off or brightness is zero.

**The Link Truth Rule.** Every capability value carries its honest unit and link limit beside the control: lighting/sleep work over all links; per-key, keymap, macros and music frames say "USB only" off USB; battery says "Fn+Alt on keyboard".

## Typography

**Display / Body / Arabic Fonts:** Self-hosted **Archivo** variable (`web/fonts/archivo-latin-var.woff2`, weights 100–900, width axis) with Noto Sans Arabic fallback; **Noto Sans Arabic** variable (`web/fonts/noto-sans-arabic-var.woff2`) for Arabic. No system display faces are used, and every icon is an authored 24px stroke SVG (1.7 stroke, round caps) rather than a glyph or emoji.

### Hierarchy
- **Display / Page Title** (700, 28px, line-height 1.1, tracking −0.022em, width 108%): every page `h1`.
- **Section / Panel Title** (600, 14–15px; profile name 700, 22px): panel headers and selected profile detail.
- **Title** (700, 18px, line-height 1.2, tracking −0.015em): boot title and larger emphasis.
- **Body** (400, 13px, line-height 1.45): controls, list rows, descriptions; body measure capped around 65–75 characters with `.hint` at 68ch.
- **Label** (600, 12px): field labels, buttons, tabs, chips.
- **Micro** (600, 11px, tabular numerals where numeric, LTR isolated): hints, steps, status pills, mat meta and labels; Arabic micro labels drop uppercase tracking.
- **Boot / Version** (10–11px): rail footer and version tag.

## Layout

The app is a two-column shell: a 236px left rail (collapsed to 64px at ≤1180px) and a fluid main column with a 56px top context bar. Page content scrolls inside `.content` with 16px top, 28px side and 18px bottom padding; `.page` stacks sections with a 14px gap and caps at 1440px. Page heads pair an `h1` and subtitle on the start side with actions on the end side.

The Device home uses a 1fr / 340px grid: the stage panel takes the flexible column and the quick-controls panel sits beside it. Secondary pages use page-specific grids (`320px | 1fr` for Lighting, `1fr | 340px` for Per-key, Music and Keymap, `340px | 1fr` for Macros, `360px | 1fr` for Profiles, two equal columns for Settings) and collapse to single-column layouts with paired side panels at ≤1180px / ≤960px. At ≤960px the rail is already icon-only, page heads stack, and keyboard panels keep their own horizontal scroll. At ≤520px the topbar compacts (device name and profile name hidden, status pill retained), page padding drops to 12px, and the stage mat shortens.

The tray flyout is a fixed 404px web card whose measured height (180–640px) is sent to the host window; the host clips the window to an 18px rounded region and positions it near the notification area. Spacing follows a 4px-based scale: 4, 8, 12, 16, 20, 24, 32, 40px.

## Elevation & Depth

The world is flat by default: hierarchy comes from tonal steps (charcoal → panel olive → raised olive), 1px hairline rules, and inset/ambient shadow only where a physical layer exists.

**Shadow Vocabulary**
- **Panel ambient** (`0 20px 46px -32px rgba(0, 0, 0, 0.85), 0 1px 0 rgba(255, 255, 255, 0.03) inset`): flat panels in dark theme; light theme uses a warm low-opacity equivalent.
- **Popover / Toast** (`0 24px 58px -20px rgba(0, 0, 0, 0.7)`): dialogs, toasts and floating surfaces.
- **Mat recess** (`inset 0 1px 0 rgba(238,232,216,.08), inset 0 -34px 64px rgba(0,0,0,.34), 0 12px 28px -24px rgba(0,0,0,.9)`): the dark woven mat inset into the stage panel.
- **Keycap lift** (`0 1px 0 rgba(0,0,0,.42), inset 0 1px 0 rgba(255,255,255,.08)`): keys sit on the mat like physical caps; colored keys add a subtle top highlight.
- **Swatch / brand** (`inset 0 1px 0 rgba(255,255,255,.18), 0 2px 4px rgba(0,0,0,.25)`): color chips and the woven K tile.

Motion is sparse and functional: 160ms standard transitions on colors/surfaces, 240ms slow transitions, and one authored ambient moment — the mat light wash drifting slowly (`washDrift`, 7–22s alternate, faster with higher speed). The wash is removed for custom/off states and under `prefers-reduced-motion`, and all other animation collapses to 0.001ms there.

## Shapes

Radii step 4 / 6 / 8 / 12 / 16px (`xs/sm/md/lg/xl`). Panels use 12px radii; primary buttons and inputs 8px; small buttons 6px; swatches 9px; modals and toasts 8px; the flyout card and OSD card 18px / 14px. The mat uses a 16px radius with a 1.5px dashed stitch line inset 9px (6px on narrow screens); the same stitch language appears on the OSD card and flyout header tile.

Switches are 36×20px pills with a 14px thumb; the active knob is a 172px concentric dial with a dashed stitched ring; media mode adds a 1px Thread Orange ring. The 730×300 keyboard geometry is drawn from the real K681 profile (`x/y/w/h` percentages) with a 5.2% / 13.5% rounded case, a circular knob at 88.22% / 12.67%, and 5px keycap radii.

## Components

**Buttons.** Thread-orange primary, raised-olive secondary, transparent ghost, and outlined danger variants share 34px height, 12px horizontal padding, 8px radius and 600-weight 13px labels; small variants drop to 28px height and 6px radius. Hover shifts surface one tonal step or lightens orange; active nudges 1px down; disabled is 45% opacity; focus-visible uses a 2px `--focus` ring offset 2px. Icon-only buttons are 32px with 16px stroke icons.

**Inputs, selects and number fields.** Raised-olive fill, hairline border, 8px radius, 34px min height; hover brightens the border, focus uses Thread Orange border plus 1px ring. Selects use an authored chevron overlay and 30px end padding; numeric inputs are LTR and tabular.

**Switches and sliders.** Switches are pill-shaped orange when checked with an espresso thumb; RTL flips thumb travel. Range inputs are LTR-isolated with an orange filled track (`--fill`) and a linen thumb ringed in orange; step buttons are 26px rounded squares beside tabular readouts.

**Panels and hairlines.** Flat olive panels (`1px solid var(--line)`, 18px padding, 12px radius) group content. Sections inside a panel are divided by 1px soft hairlines, never nested cards. Panel headers pair a 600-weight title with optional subtle sub-label and small actions.

**Navigation rail and topbar.** The rail carries the woven K tile, nine icon+label items, and a footer with link dot, device model/identity and version. The active item receives a thread-soft fill, 600 weight and orange icon. The topbar shows device name, link status pill, profile chip, language button, theme button, refresh and reconnect; all are present in English/Arabic and light/dark.

**Woven mat and live keyboard (signature).** The dark mat combines diagonal weave gradients, a dashed stitch inset, top-left model/link meta and a bottom-end capability label (battery `Fn+Alt` or active effect). The keyboard is rendered from real profile geometry with 81 keycaps plus the knob; per-key colors and keymap overrides are painted directly on caps. The wash uses three CSS color slots (`--wash-a/b/c`) and one opacity from brightness `0–4` (`0, .15, .25, .35, .46`).

**Tags, list rows and empty states.** Tags are 11px uppercase-ish chips with 6px radius; accent tags use thread-soft fill and orange text. List rows are buttons with 8px radius, hover raised fill, selected thread-soft fill, title + muted sub-line and optional "ACTIVE" badge. Empty states use a 38px rounded icon tile, title and short explanatory copy.

**Dialogs, notices and toasts.** Native `<dialog>` modals with dimmed backdrop, 20px card padding and end-aligned actions. Status notices are full-border strips with a leading icon and optional inline action; toasts stack bottom-end with a colored left icon and soft popover shadow. Both announce via `role=status`/`alert` and never use a one-sided accent bar.

**Flyout and OSD.** The flyout repeats the mat's woven background at 404px width in four flat panels: profiles (select + Manage, or empty-state copy), lighting (switch, effect + Next, brightness/speed steppers), media mode, and Open/Settings/Exit actions. The OSD is a 168×92 DIP olive card with stitched inner rule; active media mode shows a 44px Thread Orange badge with a double eighth note, inactive shows a dark badge with pause bars.

## Do's and Don'ts

### Do:
- **Do** derive the mat wash and keyboard preview from the device's real effect colour, palette, RGB table or music frame, and turn it off at lighting off / brightness 0.
- **Do** keep the olive-charcoal / linen / thread-orange palette committed in dark and light themes; keep the mat and keycaps dark in both.
- **Do** keep the mat's stitched dashed rule, hairline panel borders, and flat tonal layering as the primary depth language.
- **Do** pair numeric quick controls with their real units (`0 / 4`, `min`, `ms`, `s`) and capability/link truth beside them.
- **Do** use self-hosted Archivo and Noto Sans Arabic; isolate numbers and LTR technical labels with `dir="ltr"` inside Arabic RTL.
- **Do** render device limits honestly: cached/not-loaded notices, USB-only labels, Fn+Alt battery instruction, and elevated-app media-mode warning.
- **Do** keep focus-visible rings, 4.5:1 small-text contrast and reduced-motion handling across both themes.

### Don't:
- **Don't** turn the app into a neon gamer utility or a generic SaaS dashboard: no glowing outlines, glassmorphism, hero-metric templates, or competing card grids.
- **Don't** add kickers/eyebrows, gradient text, hard offset shadows, or one-sided accent stripes inside rounded boxes.
- **Don't** replace authored 24px stroke icons with emoji, Unicode glyphs, or mixed icon sets.
- **Don't** introduce decorative glow or animation unrelated to real keyboard light; the mat wash is the only ambient effect.
- **Don't** invent battery percentages, firmware-update paths, or background polling; preserve verified writes, snapshots/restore and the stale-page guard.
- **Don't** fake device geometry, link status, profile activation, or Arabic mirroring with hard-coded English-only layouts.
