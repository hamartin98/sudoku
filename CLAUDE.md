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

Tests are xUnit in `tests/Sudoku.Tests`. The logic classes have no Godot dependency, so the test project `<Compile Include>`s `scripts/SudokuGenerator.cs`, `scripts/SudokuGame.cs`, `scripts/SudokuLayout.cs`, `scripts/BoardView.cs`, `scripts/SavedGame.cs`, `scripts/GameSettings.cs` and `scripts/DigitColors.cs` directly instead of referencing the Godot project. `Sudoku.csproj` excludes `tests/**` via `DefaultItemExcludes` (its default glob would otherwise compile the tests into the game), and `tests/.gdignore` keeps Godot from importing that folder. Tests use the fixed puzzle in `TestGrids` and seeded `Random`s, so they are deterministic. When a new logic class is added to `scripts/` and needs tests, add a `<Compile Include>` for it; anything using Godot types can't be tested this way. No CI exists; style checks run as build warnings (see Code style).

## Claude Code setup

- Skills in `.claude/skills/`: `add-feature` (adding gameplay end to end across the logic/UI split) and `visual-check` (rendering and inspecting frames at several window sizes).
- `.claude/settings.json` has a `PostToolUse` hook (`.claude/hooks/csharpier-format.sh`) that runs CSharpier on every `.cs` file Claude edits or writes; it needs `jq`. You don't need to format by hand after edits, but do run it on files changed some other way.

## Architecture

`scenes/Main.tscn` is just a full-rect `Control` with `scripts/Main.cs`; all UI is built in code.

- `SudokuLayout` (pure C#): grid shape — `Classic` (9×9, symbols 1-9) and `Large` (16×16, symbols 0-9 and A-F). Cell values are always 1..`Size` (0 = empty); only `Symbol(value)`/`ValueOf(char)` map them to what is shown and typed. Holds `Row`/`Col`/`Box`, `ArePeers` and the precomputed `Peers`. `ForCells(length)` picks the layout from a grid's length. Never hard-code 9 or 81 in game or UI code; read them from the layout.
- `SudokuGenerator` (pure C#): grids are flat row-major `int[]` of `CellCount` cells, 0 = empty. Fills a random complete grid with the same bitmask solver (fewest-candidates-first, candidates in random order), then removes cells in random order, keeping each removal only if `CountSolutions(puzzle, 2) == 1` (bitmask solver with fewest-candidates-first), so every puzzle has a unique solution. Difficulty is just the target clue count (`TargetClues`).
- `SudokuGame` (pure C#): game state — `Layout` (set by `Load` from the puzzle's length), `Values` (givens included), `Given`, `Hinted`, `Notes` (bitmask, bit v = note for value v), `Solution`, undo stack of full-array snapshots. Givens and hinted cells are locked (`CanEdit`). `Check()` marks the wrong cells in `Checked` (not undoable); editing a cell clears its mark, and `ShowsMistake(cell, autoCheck)` decides whether the board shows it as an error. Placing a digit clears that digit from peers' notes. Solved = `Values` equals `Solution` (valid because the solution is unique). `Save(elapsed)`/`Restore(save)` convert to and from a `SavedGame` (the undo history is not saved).
- `SavedGame` (pure C#): a game in progress as stored on disk — puzzle (givens), solution, values, notes, hinted cells, hints used, difficulty and elapsed seconds. `ToJson`/`FromJson` use a source-generated `System.Text.Json` context; `FromJson` returns null for unreadable JSON or a save that fails `IsValid` (inconsistent lengths, values out of range, overwritten givens…).
- `GameSettings` (pure C#): the player's settings (`AutoCheck`, `ColoredDigits`, `Theme`: a `ColorTheme`, written by name), with `ToJson`/`FromJson` like `SavedGame`; unreadable JSON gives the defaults.
- `BoardView` (pure C#): the board's zoom (1-3×) and pan offset in control pixels, plus hit-testing (`CellAt`) and `Reveal` (scroll a cell into view). No Godot types, so the math is unit-tested.
- `DigitColors` (pure C#): the colour of each symbol when digits are coloured, a fixed hex list per theme (`Hex(theme, symbol)`). Colours are keyed by symbol, not value, so "1" looks the same on 9×9 and 16×16 (where value 1 is "0"). The first 9 (symbols 1-9) each have a different colour name; red (mistakes) and grey (notes) are left out. `DigitColorsTests` checks the OkLab distance between every pair, the distance from the mistake red and note grey, and contrast on every cell background; it holds copies of those `Palette` colours, so keep them in step. (Don't compute colours with Godot's `Color.FromOkHsl`: in 4.7 C# it returns a broken, transparent colour.)
- `Palette` (Godot): the colours of each `ColorTheme` — app background, the board's colours and, for Light, the control colours that `BuildTheme` turns into a Godot `Theme` (Dark keeps Godot's default control theme, so `BuildTheme` returns null). Add a colour to both palettes.
- `SudokuBoard` (Godot `Control`): draws the grid in `_Draw` (givens on `GivenBg`, or `GivenPeerBg` among the selected cell's peers; highlights, conflicts, notes) in the colours of its `Palette`, through its `BoardView`; with `ColoredDigits` on, each value has its own colour (`Palette.Digit`), so givens are bold, hints get a dot and the selected cell a ring instead of the bright fill; with `ClipContents` on so the zoomed board is clipped. It handles mouse, touch and trackpad input in `_GuiInput`: a press released without dragging selects a cell; the wheel, trackpad pinch and two-finger pinch zoom; dragging pans the zoomed board. Touch is read from the screen touch/drag events, and the mouse events Godot emulates from touches (`Device == DeviceIdEmulation`) are ignored. `Select` scrolls the cell into view. It reads state from `SudokuGame` so call `QueueRedraw()` after changing it.
- `Main` (Godot `Control`): builds four screens inside one safe-area `MarginContainer`, one visible at a time (`ShowScreen`): the main menu (Continue, New game, Settings; the app version below them), the settings screen (Theme picker, Coloured numbers and Auto-check toggles, and a back button to wherever `OpenSettings` was called from: the menu or the game), the new game screen (difficulty and size pickers, Start, Back to menu) and the game (hamburger `MenuButton` with Settings and Back to main menu, title, timer, board, number pad and actions). The app opens on the menu; `StartNewGame` switches to the game, and `C` or the Check button runs `OnCheck` (status only, not a move). The timer and game keys only run while the game screen is shown (Escape and the Android back button return to the menu through `GoBack`; back on the menu quits, since `QuitOnGoBack` is turned off in `_Ready`). It builds the number pad (rebuilt by `BuildPad` when the size changes: 3×3 or 4×4; `ColorPad` gives its buttons the board's digit colours when coloured numbers are on) and actions, and handles keyboard input in `_UnhandledKeyInput` (`+`/`-` zoom around the selected cell; a new game resets the zoom). Buttons use `FocusMode.None` so arrow/number keys reach that handler instead of moving GUI focus. Every move goes through `AfterMove()` (win check, `SaveProgress()`, `Refresh()`).
- Settings: loaded from `user://settings.json` in `_Ready` before the UI is built, written whenever a setting changes; `SudokuBoard.AutoCheck` and `SudokuBoard.ColoredDigits` mirror their settings. `ApplyTheme` sets the palette's `Theme` on `Main` (inherited by every control), the background, the Notes button's accent and `SudokuBoard.Palette`; it runs at the end of `BuildUi` and when the Theme picker changes.
- Saving: `SaveProgress` writes the game to `user://savegame.json` after every move, when leaving the game screen and on `NotificationWMCloseRequest`/`NotificationApplicationPaused`; once the game is solved it deletes the file instead. Continue (enabled only while the file exists) restores it with the saved time; an unreadable save is deleted.

## Versioning

The app version is `config/version` in `project.godot` (Project Settings → Application → Config → Version), `MAJOR.MINOR.PATCH` with each part 0-99. It is the single source: the main menu shows it, and the Android export leaves `version/name` empty so it falls back to it. Every change that ships a feature raises MINOR (resetting PATCH); a change that only fixes something raises PATCH. A bump changes three things together, and `VersionTests` fails if they disagree:

- `config/version` in `project.godot`;
- `version/code` in `export_presets.cfg` (Android `versionCode`; must grow with every release, or Android refuses to install over the old APK): `MAJOR*10000 + MINOR*100 + PATCH`, so 0.4.0 is 400 and 1.2.3 is 10203;
- a new `## <version>` entry at the top of `CHANGELOG.md` listing what changed for the player.

## Code style

Follow the C# rules in @CODE_STYLE.md (a standalone file, kept free of project specifics so it can be copied to other repositories). The rules the compiler can check are configured in `.editorconfig` and turned into `dotnet build` warnings by `Directory.Build.props`; builds of both projects should have 0 warnings, so treat any style warning as something to fix.

## Configuration notes

- Renderer is `mobile` (`config/features` includes `"Mobile"`); D3D12 on Windows.
- Base viewport 540×960 (portrait 9:16), and mobile orientation is locked to portrait (`window/handheld/orientation=1`; the viewport size alone does not set it, the default is landscape); stretch mode `canvas_items` with aspect `expand`: lay UI out with anchors/containers so it adapts to arbitrary aspect ratios rather than fixed pixel positions. For nodes created in code, use `SetAnchorsAndOffsetsPreset` — `SetAnchorsPreset` keeps the zero offsets and the node won't fill its parent.
- `project.godot`, `.tscn` and `.tres` files are normally edited through the Godot editor; if editing them by hand, keep the existing format and never hand-write `uid://` values.
- `.godot/` is the editor's cache (ignored by git) — don't edit or rely on its contents. `*.import` files next to assets are generated but are committed.
- Android export uses a Gradle build (`use_gradle_build=true`), which needs the build template in `android/`. That folder is git-ignored (1+ GB, almost all generated), so after a fresh clone or a Godot upgrade, run **Project → Install Android Build Template** in the editor before exporting. If the template is ever customized, commit only its source files, not `build/build/`, `.gradle/`, `libs/` or `src/main/assets/`.
- Files use UTF-8 and LF line endings (`.editorconfig`, `.gitattributes`); `Sudoku.sln` keeps the BOM Visual Studio writes. CSharpier reads the `[*.cs]` indent and line-length settings from `.editorconfig`, so change formatting there, not in a CSharpier config.
