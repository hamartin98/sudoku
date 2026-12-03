# sudoku
Sudoku game made wirth Godot Engine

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
