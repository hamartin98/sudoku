# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

A Sudoku game built with **Godot 4.7 (.NET / C#)**. The .NET assembly name is `Sudoku` (`[dotnet] project/assembly_name` in `project.godot`).

## Engine and tooling

Requires the Godot 4.7 .NET (mono) build, available on `PATH` as `godot`, and the .NET 10 SDK.

- Open the editor: `godot --editor --path .`
- Run the game: `godot --path .`
- Build C#: `dotnet build Sudoku.csproj`
- Smoke-run without a window (prints script/scene errors): `godot --headless --path . --quit-after 120`
- Screenshot frames for visual checks: use the `visual-check` skill (it sets the window size through a temporary `override.cfg`; `--resolution` is ignored when writing frames).
- `godot` on the command line does not compile C#; it runs the last assembly `dotnet build` produced. Build before any smoke run or screenshot, or you are testing old code.
- Format C# with [CSharpier](https://csharpier.com), a local tool pinned in the root `dotnet-tools.json` (`.csharpierignore` excludes `.godot/` and `.csproj`): `dotnet tool restore`, then `dotnet csharpier format <files>` on the files you changed. Run it after every C# edit; its output (4-space indentation, 100-column wrapping) is the formatting standard.
- The Godot script editor indents with tabs by default and converts a script's indentation when it saves it, which fights CSharpier's 4 spaces. In **Editor Settings → Text Editor → Behavior → Indent**, set **Type** to Spaces and **Size** to 4 (or turn off **Convert Indent on Save**). If a script suddenly shows up with tabs, run `dotnet csharpier format scripts`.
- Run tests: `dotnet test tests/Sudoku.Tests`

Tests are xUnit in `tests/Sudoku.Tests`. The logic classes have no Godot dependency, so the test project `<Compile Include>`s `scripts/SudokuGenerator.cs`, `scripts/SudokuGame.cs` and `scripts/SudokuLayout.cs` directly instead of referencing the Godot project. `Sudoku.csproj` excludes `tests/**` via `DefaultItemExcludes` (its default glob would otherwise compile the tests into the game), and `tests/.gdignore` keeps Godot from importing that folder. Tests use the fixed puzzle in `TestGrids` and seeded `Random`s, so they are deterministic. When a new logic class is added to `scripts/` and needs tests, add a `<Compile Include>` for it; anything using Godot types can't be tested this way. No linter or CI exists.

## Claude Code setup

- Skills in `.claude/skills/`: `add-feature` (adding gameplay end to end across the logic/UI split) and `visual-check` (rendering and inspecting frames at several window sizes).
- `.claude/settings.json` has a `PostToolUse` hook (`.claude/hooks/csharpier-format.sh`) that runs CSharpier on every `.cs` file Claude edits or writes; it needs `jq`. You don't need to format by hand after edits, but do run it on files changed some other way.

## Architecture

`scenes/Main.tscn` is just a full-rect `Control` with `scripts/Main.cs`; all UI is built in code.

- `SudokuLayout` (pure C#): grid shape — `Classic` (9×9, symbols 1-9) and `Large` (16×16, symbols 0-9 and A-F). Cell values are always 1..`Size` (0 = empty); only `Symbol(value)`/`ValueOf(char)` map them to what is shown and typed. Holds `Row`/`Col`/`Box`, `ArePeers` and the precomputed `Peers`. `ForCells(length)` picks the layout from a grid's length. Never hard-code 9 or 81 in game or UI code; read them from the layout.
- `SudokuGenerator` (pure C#): grids are flat row-major `int[]` of `CellCount` cells, 0 = empty. Fills a random complete grid with the same bitmask solver (fewest-candidates-first, candidates in random order), then removes cells in random order, keeping each removal only if `CountSolutions(puzzle, 2) == 1` (bitmask solver with fewest-candidates-first), so every puzzle has a unique solution. Difficulty is just the target clue count (`TargetClues`).
- `SudokuGame` (pure C#): game state — `Layout` (set by `Load` from the puzzle's length), `Values` (givens included), `Given`, `Hinted`, `Notes` (bitmask, bit v = note for value v), `Solution`, undo stack of full-array snapshots. Givens and hinted cells are locked (`CanEdit`). Placing a digit clears that digit from peers' notes. Solved = `Values` equals `Solution` (valid because the solution is unique).
- `SudokuBoard` (Godot `Control`): draws the grid in `_Draw` (highlights, conflicts, notes) and selects cells on click; it reads state from `SudokuGame` so call `QueueRedraw()` after changing it.
- `Main` (Godot `Control`): builds the layout, timer, size and difficulty pickers, number pad (rebuilt by `BuildPad` when the size changes: 3×3 or 4×4) and actions, and handles keyboard input in `_UnhandledKeyInput`. Buttons use `FocusMode.None` so arrow/number keys reach that handler instead of moving GUI focus. Every move goes through `AfterMove()` (win check + `Refresh()`).

## Code style

CSharpier handles layout; these rules cover what it doesn't enforce.

- XML doc comments are multi-line, with the tags on their own lines — never `/// <summary>Text.</summary>` on one line:
  ```csharp
  /// <summary>
  /// Text.
  /// </summary>
  ```
- Names (locals, parameters, loop counters, lambda parameters, fields) are at least 3 characters and meaningful: `cell`, `row`, `col`, `digit`, `random` — not `i`, `r`, `c`, `d`, `rng`.
- Initialize collections with collection expressions (`[...]`), not `new[] { ... }`, `new T[] { ... }`, `new List<T>()` or `Array.Empty<T>()`: `Button[] buttons = [];`, `List<int> peers = [];`, `_buttons = [first, second];`. A collection expression needs a target type, so declare the type instead of `var` (`List<int> list = [];`), and put one that a `foreach` loops over in a typed local first.
- Every `if`/`else` body is wrapped in `{ }`, even a single statement like `return;`. Loop bodies (`for`, `foreach`, `while`) follow the same rule.

## Configuration notes

- Renderer is `mobile` (`config/features` includes `"Mobile"`); D3D12 on Windows.
- Base viewport 600×860 (portrait), and mobile orientation is locked to portrait (`window/handheld/orientation=1`; the viewport size alone does not set it, the default is landscape); stretch mode `canvas_items` with aspect `expand`: lay UI out with anchors/containers so it adapts to arbitrary aspect ratios rather than fixed pixel positions. For nodes created in code, use `SetAnchorsAndOffsetsPreset` — `SetAnchorsPreset` keeps the zero offsets and the node won't fill its parent.
- `project.godot`, `.tscn` and `.tres` files are normally edited through the Godot editor; if editing them by hand, keep the existing format and never hand-write `uid://` values.
- `.godot/` is the editor's cache (ignored by git) — don't edit or rely on its contents. `*.import` files next to assets are generated but are committed.
- Android export uses a Gradle build (`use_gradle_build=true`), which needs the build template in `android/`. That folder is git-ignored (1+ GB, almost all generated), so after a fresh clone or a Godot upgrade, run **Project → Install Android Build Template** in the editor before exporting. If the template is ever customized, commit only its source files, not `build/build/`, `.gradle/`, `libs/` or `src/main/assets/`.
- Files use UTF-8 and LF line endings (`.editorconfig`, `.gitattributes`); `Sudoku.sln` keeps the BOM Visual Studio writes. CSharpier reads the `[*.cs]` indent and line-length settings from `.editorconfig`, so change formatting there, not in a CSharpier config.
