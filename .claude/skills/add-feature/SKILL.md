---
name: add-feature
description: Add or change a gameplay feature in the Sudoku game end to end - rules in pure C#, unit tests, UI wiring in Main/SudokuBoard, formatting and checks - following the existing logic/UI split.
---

# Add a feature

The project has a hard split. Rules and state live in pure C# classes that never touch Godot (`SudokuGame`, `SudokuGenerator`) and are fully unit-tested. `Main` and `SudokuBoard` only display state and forward input; they can't be unit-tested, so keep them thin. The code style rules and CSharpier setup in CLAUDE.md apply throughout and aren't repeated here.

## Steps

1. **Decide where the logic goes.**
   - Per-game state or a move (a new action, a scoring rule, a new kind of mark): extend `SudokuGame`. Follow `SetValue`/`ToggleNote`/`Erase`: check `CanEdit` first, return `false` without side effects when nothing changes, and call `PushUndo()` before mutating. If the feature adds new per-cell state that undo must restore, add it to the undo tuple in `_undo` and `PushUndo()`/`Undo()`, and reset it in `Load`.
   - Puzzle creation or solving: extend `SudokuGenerator` (grids are flat row-major `int[]` of `SudokuLayout.CellCount` cells, 0 = empty; 9×9 and 16×16 are both supported, so use the layout instead of hard-coding 9 or 81).
   - A separate concern (statistics, save data, settings): a new pure C# class in `scripts/` in the `Sudoku` namespace. No `using Godot;`, no Godot types (`Vector2`, `Color`, `GD.Print`…), so it stays testable.
   - Anything that needs Godot (drawing, input, nodes, files via `user://`) goes in `Main`/`SudokuBoard`, or behind a small interface the pure class receives.

2. **Write the tests first or alongside.** Tests are xUnit in `tests/Sudoku.Tests`.
   - A new logic file must be added to `tests/Sudoku.Tests/Sudoku.Tests.csproj` as `<Compile Include="../../scripts/<File>.cs" Link="Logic/<File>.cs" />`, or the tests won't see it.
   - Use `TestGrids.NewGame()` (the fixed puzzle; `TestGrids.FirstEmpty` and `TestGrids.FirstGiven` are handy cells) and seeded `new Random(n)`; never an unseeded `Random`, so failures reproduce.
   - Cover the "nothing changed" paths too (given cell, out of range, already in that state), and check that `Undo()` reverts the new action.
   - Put game-state tests in `SudokuGameTests`, generator tests in `SudokuGeneratorTests`, and a new class's tests in `<Class>Tests.cs`.

3. **Wire it into the UI** (`scripts/Main.cs`).
   - Buttons: create with `MakeButton(text, handler, expand)`. It sets `FocusMode.None`, which is required: a focusable button steals arrow and number keys from `_UnhandledKeyInput`.
   - Keys: add a branch in `_UnhandledKeyInput`. Keep the `key.Echo` branch where it is, so held keys only repeat for arrows.
   - Handlers: guard with `if (_solved) { return; }`, call the `SudokuGame` method, and if it returned `true` call `AfterMove()`. Never call `Refresh()` alone after a move, or the win check is skipped.
   - Status text: `SetStatus(...)`. Per-digit button state lives in `Refresh()`.
   - Layout: add nodes into the existing containers (`top`, `pad`, `actions`, `layout` in `BuildUi`) with size flags, not fixed positions; the window can be any aspect ratio. A full-rect node created in code needs `SetAnchorsAndOffsetsPreset`, not `SetAnchorsPreset`.

4. **Show it on the board if needed** (`scripts/SudokuBoard.cs`).
   - `_Draw` reads everything from `Game`; add a colour constant next to the others and draw in the existing order (background, digits or notes, then grid lines on top).
   - The board only redraws on `QueueRedraw()`, which `Refresh()` already calls; anything else that changes state outside a move must call `_board.QueueRedraw()` itself.

5. **Check it.**
   ```bash
   dotnet csharpier format scripts tests
   dotnet build Sudoku.csproj
   dotnet test tests/Sudoku.Tests
   godot --headless --path . --quit-after 120   # script/scene errors
   bash run_tests.sh -c true                      # coverage report in coveragereport/index.html
   ```
   Keep line and branch coverage of the logic classes at 100%: if a branch can't be reached from a test, question whether it is needed. For anything visible, finish with the `visual-check` skill.

6. **Bump the version.** A new feature raises the minor version (0.4.0 → 0.5.0; a fix alone raises the patch). Change `config/version` in `project.godot`, `version/code` in `export_presets.cfg` (`MAJOR*10000 + MINOR*100 + PATCH`) and add a `## <version>` entry at the top of `CHANGELOG.md`, as described under Versioning in CLAUDE.md. Bump once per branch/pull request, not per commit; `VersionTests` checks the three agree.

7. **Update CLAUDE.md** if the feature changes the architecture described there (a new class, new state in `SudokuGame`, a new input path).
