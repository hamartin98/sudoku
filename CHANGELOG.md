# Changelog

Versions follow [Semantic Versioning](https://semver.org): a new feature raises the minor
version, a fix alone raises the patch version. Each entry starts with `## <version>`, newest
first; the top entry must match `config/version` in `project.godot`.

## 0.10.0

- The game screen's menu button is replaced by a back button to the main menu on the left
  and a settings button on the right.
- A pause button next to the timer stops the clock and covers the board until the game is
  resumed, by the same button, by tapping the board or with the P key.
- On phones, the game pauses by itself when the app goes to the background.

## 0.9.0

- Fill notes button, next to Hint, writes every possible number into the notes of each
  empty cell, replacing the notes already there. Undo takes them all back in one step.
- Check also marks cells whose notes leave out the right number. Auto-check still looks
  only at entered numbers.
- Each number pad button shows, in its corner, how many of that number are still to be
  placed.
- In notes mode, holding a number pad button for half a second enters the number instead of
  adding a note. Phones give a short vibration when it does.

## 0.8.0

- Six difficulty levels instead of three: Beginner, Easy, Medium, Hard, Expert and Master.
- Difficulty now depends on the solving techniques a puzzle needs, not on how many numbers
  are given: Beginner needs only hidden singles, Easy naked singles, Medium locked candidates
  and pairs, Hard triples and X-Wings, Expert Swordfish and XY-Wings, and Master more than that.
- The screen no longer freezes while a new puzzle is made; Start shows "Generating…" instead.
- A game saved by an earlier version may show a different difficulty name when continued.

## 0.7.0

- Light theme next to the dark one, chosen on the settings screen.
- Coloured numbers setting: each number gets its own colour in both themes, the same on
  the board, on the number pad and on both board sizes. Given numbers are bold, hinted cells carry a green dot, and red still means a mistake.
- Given numbers sit on a cell colour of their own, also in the highlighted row, column and box.
- The in-game Menu button is now a ☰ menu with Settings (which returns to the game) and
  Back to main menu.

## 0.6.0

- Check button (`C`) marks the wrong digits on the board until they are changed.
- Settings screen with an Auto-check option that shows a wrong digit as soon as it is entered.
- Fixed the Android version code, which had stayed at 1.

## 0.5.0

- New Sudoku app icon, with adaptive layers for Android launchers.

## 0.4.0

- The game in progress is saved after every move and when the app is closed or paused.
- Continue on the main menu resumes the saved game with its time.

## 0.3.0

- Main menu (Continue, New game, Settings) and a new game screen with difficulty and board
  size pickers.

## 0.2.0

- 16×16 puzzles (symbols 0-9 and A-F).
- Zoom and pan on the board: mouse wheel, trackpad and two-finger pinch, `+`/`-` keys.
- Number pad laid out as a grid, icon buttons for the actions, higher contrast.

## 0.1.0

- Classic 9×9 Sudoku with generated puzzles that have a unique solution, four difficulties,
  notes, undo, erase, hints and a timer.
- Android build, portrait orientation.
