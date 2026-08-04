# DolfTask

A small mouse & keyboard macro recorder for Windows, in the spirit of TinyTask.
Records what you do, replays it exactly, saves it to a file.

The whole thing is a single **22 KB `.exe`** with no dependencies — it uses only
Win32 APIs and the .NET Framework that's already part of Windows.

## Build

```bash
build.bat
```

Produces `bin\DolfTask.exe`. No SDK or downloads needed — the script uses the C#
compiler shipped with Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

## Use

| Action | Hotkey | Button |
|---|---|---|
| Start / stop recording | `F9` | ● Record |
| Start / stop playback | `F10` | ▶ Play |
| Abort playback | `Esc` | ■ Stop |

The hotkeys are global, so they work while another app has focus — that's the
normal way to use it. Recording captures mouse movement, all five mouse buttons,
both scroll axes, and every keystroke with its exact timing.

Options:

- **Repeat** — number of passes; `0` loops forever until you press `Esc`.
- **Speed** — `0.5x` … `4x`, or `Max` to replay with no delays at all.
- **Record mouse movement** — off records only clicks (each click still lands at
  the right spot), which makes for much smaller, more robust macros.
- **Always on top** — keeps the window visible over the app you're automating.
- **Game mode (scan codes)** — sends keys as hardware scan codes instead of
  virtual key codes. Many games and remote-desktop clients ignore normal
  injected keys; turn this on if keystrokes don't register.

**Open…** / **Save…** read and write `.rec` files, so you can keep a library of
macros and reuse them later.

## Editing a macro — the Actions window

**Actions…** opens the recorded steps in a spreadsheet-style list, so the main
window stays small and you only see the detail when you ask for it.

| # | Action | X | Y | Key | Wheel | Wait (ms) |
|---|---|---|---|---|---|---|
| **1 first** | Mouse Move | 640 | 480 | | | 0 |
| 2 | Left Down | | | | | 50 |
| 3 | Left Up | | | | | 80 |
| **4 last** | Key Down | | | A | | 120 |

Every cell is editable in place. The cells that don't apply to a row are greyed
out, so a key row can't be given coordinates by accident.

The step the macro **starts** on is marked `first` and the one it **ends** on is
marked `last`, both highlighted in blue, so you always know where a run begins
and finishes — useful once the list is long enough to scroll. The markers follow
the rows as you insert, delete or reorder, and a single-step macro reads `only`.

- **Wait (ms)** is the pause *before* that action — this is where you slow a
  macro down, speed one step up, or turn a fumbled 3-second pause into 200 ms.
- **Action** is a drop-down, so turning step 3 from a left click into a right
  click (or a middle click, or an X-button click) is one change. You can even
  retype a mouse step as a keystroke.
- **X / Y** reposition a click; **Key** picks any virtual key; **Wheel** sets the
  scroll amount (120 = one notch up, -120 = one down).
- **Insert** / **Delete** / **▲** / **▼** add, remove and reorder steps.
- **Apply** commits the edits, **Cancel** throws them away. The running total at
  the bottom shows how long the macro takes.

Changing a key re-derives its scan code automatically, and keys you *didn't*
touch keep the exact scan code that was recorded — so editing one step never
degrades the rest of the macro.

## How it works

- Recording uses low-level `WH_MOUSE_LL` / `WH_KEYBOARD_LL` hooks, storing each
  event with the millisecond gap since the previous one.
- Playback uses `SendInput` on a background thread with a hybrid
  sleep/spin timer, so timing stays accurate instead of being rounded up to
  Windows' ~15 ms scheduler tick.
- Mouse positions are stored as virtual-desktop pixels and replayed as absolute
  normalized coordinates, so multi-monitor setups work correctly.
- The app is per-monitor DPI aware, so coordinates are right on mixed-DPI setups.
- Injected events are tagged and ignored by the hooks, so playback can never
  record itself into a feedback loop.
- If you abort mid-macro, any keys the macro was holding down get released, so
  you're never left with a stuck `Ctrl` or `Alt`.

## Notes

- Playback starts after a ~250 ms grace period so the click or keypress that
  started it doesn't get mixed into the macro.
- Mouse movement made *after* you stop recording is trimmed, so the trip back to
  the Stop button isn't replayed.
- To automate a program running **as administrator**, run `DolfTask.exe` as
  administrator too — Windows blocks input injection from a lower integrity
  level.
- Some anti-cheat systems block all synthetic input regardless; that's enforced
  at the driver level and no user-mode recorder can work around it.

## Files

- `src/MacroRecorder.cs` — the entire application
- `src/app.manifest` — visual styles + DPI awareness
- `build.bat` — compiles it
