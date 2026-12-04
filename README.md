# sudoku
Sudoku game made wirth Godot Engine

## Versioning

The version is set in `project.godot` (`config/version`) and shown on the main menu. Each new
feature raises the minor version; see [CHANGELOG.md](CHANGELOG.md) for what each version added
and [CLAUDE.md](CLAUDE.md#versioning) for how to bump it.

## Formatting

C# code is formatted with [CSharpier](https://csharpier.com). From the project root run:

```bash
dotnet tool restore
dotnet csharpier format <files>
```

The Godot cache (`.godot/`) and `.csproj` files are excluded via `.csharpierignore`.

## Tests

The game logic is covered by xUnit tests in `tests/Sudoku.Tests`:

```bash
dotnet test tests/Sudoku.Tests
```
