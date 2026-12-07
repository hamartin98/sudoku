---
name: visual-check
description: Render the Sudoku game to PNG frames at several window sizes and inspect them, to confirm a UI or drawing change looks right and the layout adapts to portrait, landscape and tall windows.
---

# Visual check

There are no UI tests and all UI is built in code, so a UI change is only verified by looking at it. Godot's movie writer renders real frames to PNG; read them back with the Read tool.

## Render

**Build first:** `dotnet build Sudoku.csproj`. Running `godot` from the command line does not compile C#; it loads the last built assembly, so without a build the frames show the old code.

Run from the project root. `--resolution` is ignored by the movie writer (frames always come out at the 540×960 base size), so set the window size through a temporary `override.cfg`, which Godot reads from the project root. It sets only the window size, not the base viewport, so it reproduces what a player with that window sees. Always delete it afterwards: left in place, it changes every later run.

```bash
out=<scratchpad>/visual-check
rm -rf "$out"
for size in 540x960 1280x720 450x1000 360x800; do
    width=${size%x*}; height=${size#*x}
    mkdir -p "$out/$size"
    printf '[display]\n\nwindow/size/window_width_override=%s\nwindow/size/window_height_override=%s\n' \
        "$width" "$height" > override.cfg
    godot --path . --write-movie "$out/$size/f.png" --quit-after 5 > "$out/$size.log" 2>&1
done
rm -f override.cfg
grep -iE "error|exception" "$out"/*.log
```

- Use the session scratchpad for `<scratchpad>`, never the project folder.
- Read the last frame of each size (`f00000004.png`); the first frames can be from before layout settles.
- The sizes cover the base portrait size, landscape, a very tall (20:9 phone) window and a narrow one. Keep every size within the monitor: the window manager shrinks a taller or wider window, but frames are still written at the requested size, so the layout overflows the frame and looks broken when it is not. Add others if the change targets one (e.g. `1920x1080`).
- This needs a display. Without one (`$DISPLAY` and `$WAYLAND_DISPLAY` empty, or Godot fails to open a window), prefix the `godot` command with `xvfb-run -a`.
- Each run generates a new random puzzle, so digits differ between frames; compare layout, not content.
- The movie writer also writes an `f.wav` next to the frames; ignore it.

## Showing a specific state

The app opens on the main menu, so the first frames only show it. To see the new game screen, add `ShowScreen(_newGameScreen);` at the end of `Main._Ready()`; to see the game, add `StartNewGame();` (it shows a fresh game with the first empty cell selected). To check something that needs input (notes, conflicts, a hint, the solved message), temporarily add setup at the end of `Main._Ready()`, for example:

```csharp
// A conflict: copy the digit of a given peer into the selected (empty) cell.
int givenPeer = Array.Find(_game.Layout.Peers[_board.Selected], peer => _game.Given[peer]);
_game.SetValue(_board.Selected, _game.Values[givenPeer]);
// Notes in the next empty cell. Add them after placing digits: a placement clears that digit
// from its peers' notes.
int noteCell = Array.IndexOf(_game.Values, 0, _board.Selected + 1);
_game.ToggleNote(noteCell, 3);
_game.ToggleNote(noteCell, 7);
AfterMove();
```

To render a 16×16 game, put `_size.Selected = 1; StartNewGame();` before that setup.

Rebuild (`dotnet build Sudoku.csproj`), render, then **remove the setup code**, rebuild again, and confirm with `git diff scripts/Main.cs` that nothing of it remains. Never leave debug setup in the game.

## What to look for

- The board is square and fully visible at every size, with the thick 3×3 borders intact on all four edges.
- Nothing is clipped or overlapping in the menu screens or the top bar (back, title, timer and pause, settings), the number pad or the action row.
- The status text wraps rather than running off-screen, especially at 400 wide.
- Digits and notes are centred in their cells and readable at the smallest board size.
- Colours match their meaning: givens white, player entries blue, hints green, conflicts red, the selected cell and its peers highlighted.

Report what you checked and at which sizes, and say plainly if something looks wrong rather than calling it fine.
