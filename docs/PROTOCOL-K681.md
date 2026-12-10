# K681MG-RGB-PRO protocol notes

These notes were measured against a Redragon K681MG-RGB-PRO ("Cyrus Pro") on
firmware `Fw=24`. The transport is the **BYCOMBO / "3632"** family also used by
several AULA keyboards. Values marked ✅ were verified on hardware.

## Transports

| Link | VID:PID | Collection | Frame |
|---|---|---|---|
| USB wired | `258A:010C` | `usage_page=0xFF00` | HID feature report `6`, 520 bytes |
| 2.4G receiver | `3554:FA09` | `usage_page=0xFF02` | HID interrupt report `0x13`, 20 bytes |

Wired frame:

```
[0] report id 6
[1] command
[2] parameter
[3] 0
[4] total packets
[5] packet index
[6..7] payload length LE
[8..] payload (up to 512 bytes per packet)
```

2.4G frame:

```
[0] 0x13
[1] command
[2] total packets
[3] packet index
[4] (operation << 4) | payload length   // 0 = read, 1 = write
[5..18] payload (max 14 bytes)
[19] sum(first 19 bytes) & 0xFF
```

The wired channel has priority when the USB cable is connected; the receiver
does not answer while the keyboard is wired. ✅

## Commands

| Code | Wired | 2.4G | Meaning |
|---|---|---|---|
| `0x82` | ✅ | — | identity / password |
| `0x87` | ✅ | — | power/status reply |
| `0x84` | ✅ | `0x44` | read config page (128 B) |
| `0x04` | ✅ | `0x04` | write config page ✅ |
| `0x83` | ✅ | `0x41` | matrix read (layer 0..3) |
| `0x03` | ✅ | — | matrix write (wired only) ✅ |
| `0x86` | ✅ | `0x42` | per-key RGB planes (378 B) |
| `0x06` | ✅ | — | per-key RGB write (wired only) ✅ |
| `0x85` | ✅ | — | macro bank read/write (wired only) |
| `0x11` | ✅ | — | factory reset (not used) |
| `0x05` | — | ✅ | 2.4G identity |
| `0x07` | — | ✅ | 2.4G link state (`01` = awake) |
| `0x4A` | — | ❌ | no verified battery percentage on this revision |

Wired identity: `03 00 00 00 00 BA` (6 bytes).
2.4G identity: `03 00 00 00 00 BA 00 00 10 00` (10 bytes).

Battery: the K681 PRO does not expose a host-readable percentage on this
firmware. The wired `0x87` parameter `0x02` reply was `03 00` on the test
unit while Fn+Alt showed 40-60%, and `0x4A` does not answer over 2.4G.
Use Fn+Alt on the keyboard: the number row shows the level in 10% steps.
The OEM `KB.ini` also ships with `ShowPower=0`.

## Config page (128 bytes)

| Offset | Meaning |
|---|---|
| `0x09` | custom per-key color flag |
| `0x0A` | effect index (`0` = off, `11` = Neon stream on the test unit) |
| `0x18` | sleep hardware value |
| `0x3A` | effect slot table, 19 slots × 2 bytes |
| `0x75` | custom-mode brightness |
| `0x7E..0x7F` | `5A A5` marker |

Each effect slot is `[light, (speed << 4) | color]`. `light` is 0..4 (five
brightness levels). The current effect uses slot `effect - 1`. `color` 0..6 = red/green/blue/yellow/magenta/cyan/white,
7 = random.

Sleep mapping measured from `KB.ini`:

```
UI seconds: 60 90 120 180 240 300 600 900 1200
HW values:   2  3   4   6   8  10  20  30   40
```

## Matrix

Wired returns 512 bytes per layer (4 layers); 2.4G returns 504 bytes for layer
0 only. Each key is a 4-byte record:

| `b0` | Kind | Layout |
|---|---|---|
| 0 | keyboard / combo / modifier | `[0][mods][0][HID usage]` |
| 1 | command | `[1][command][0][0]` |
| 2 | consumer/media | `[2][0][usage high][usage low]` |
| 3 | macro | `[3][mode][param][slot-1]` |
| 5 | mouse | `[5][mask][0][0]` |
| 7 | firmware built-in | `[7][0][0][code]` |
| 8 | firmware built-in composite | `[8][b1][b2][b3]` |
| `0x0D` | Fn placeholder | `[0D][0][0][0]` |

Modifier masks: `0x01` Ctrl, `0x02` Shift, `0x04` Alt, `0x08` Win,
`0x10` RCtrl, `0x20` RShift, `0x40` RAlt.

K681 key geometry and matrix indices live in
`src/K681Studio.Core/Device/k681-profile.json`, generated from the OEM
`Dev/kb/KB.ini`. 81 visible keys plus a hidden knob/mute record at index 90.

## Per-key RGB

126 logical slots × 3 bytes, transmitted as three planes:

```
R[0..125] + G[0..125] + B[0..125]
```

Slot number equals matrix key index. To display custom colors the firmware
requires custom flag `0x09 = 1` and effect `0x0A = 19`. Writes were verified
with a green frame on slot 0 and restored to the original red.

## Macro bank

10,240 bytes. The directory and records start at offset 0; the 8051 helper code
lives at offset 4096 and must be preserved. Write only the built
directory+records blob (not the full 10 KiB).

```
directory entry: u16 offset, u16 length (LE), 4 bytes per macro
record:          [u8 nameLengthBytes][UTF-16LE name][4-byte steps]
step:            b0 = (delay >> 16 & 0xF) | (kind << 4) | 0x80 (press)
                 b1 = delay >> 8, b2 = delay, b3 = HID usage
```

## Knob

The knob press emits injected `VK_VOLUME_MUTE` (`0xAD`); rotation emits
`VK_VOLUME_UP` (`0xAF`) / `VK_VOLUME_DOWN` (`0xAE`). The firmware itself does
not expose a double-click gesture.

K681 Studio adds a software media mode:

- normal: single click = mute (after a 300 ms double-click window),
  double click = enter media mode, rotation = firmware volume.
- media: single click = Play/Pause, turn right = Next, turn left = Previous,
  double click = exit; 45 s idle timeout.

## Safety

Read-back snapshots are taken before every write. A rejected write is reverted.
K681 Studio never sends firmware-update commands.
