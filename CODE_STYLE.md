# C# code style

[CSharpier](https://csharpier.com) handles layout (indentation, wrapping, spacing); format every changed `.cs` file with it. These rules cover what it doesn't enforce.

Rules marked *(checked)* are also set in `.editorconfig` and reported as warnings by the IDE and by `dotnet build` (through `EnforceCodeStyleInBuild` in `Directory.Build.props`); copy those two files along with this one. A build should have no style warnings.

## Naming

- *(checked)* Private fields are `_camelCase` (`_grid`, `_random`). Constants and `static readonly` fields are `PascalCase` (`OuterMargin`, `BoardBg`), as are types, methods, properties, events and non-private fields.
- Names (locals, parameters, loop counters, lambda parameters, fields) are at least 3 characters and meaningful: `index`, `row`, `col`, `item`, `random` — not `i`, `r`, `c`, `x`, `rng`.
- Test methods are named `Subject_ExpectedBehaviour`: `ForCells_PicksLayoutByCellCount`, `Undo_RestoresPreviousValues`.

## Declarations

- *(checked)* File-scoped namespaces: `namespace MyApp;`, not `namespace MyApp { ... }`.
- *(checked)* Always write access modifiers, including the default `private`.
- *(checked)* Use `var` only when the right-hand side shows the type: `new T(...)` or a static factory of the same type (`T.Create(...)`). Write the type otherwise, and always for built-in types and arrays of them:
  ```csharp
  var game = new Game();
  var layout = Layout.ForCells(cells);
  Layout layout = Layout.Classic;    // a property: the type isn't shown
  Button button = MakeButton("Ok");  // a method of another type
  int[] grid = new int[81];          // built-in types and their arrays
  (int[] puzzle, int[] solution) = Generate();
  ```
- *(checked)* Initialize collections with collection expressions (`[...]`), not `new[] { ... }`, `new T[] { ... }`, `new List<T>()`, `Array.Empty<T>()` or `.ToArray()`/`.ToList()`: `Button[] buttons = [];`, `List<int> values = [];`, `_buttons = [first, second];`, `return [.. query];`. A collection expression needs a target type, so declare the type instead of `var` (`List<int> list = [];`), and put one that a `foreach` loops over in a typed local first:
  ```csharp
  string[] sides = ["left", "right", "top", "bottom"];
  foreach (string side in sides)
  {
      ...
  }
  ```

## Statements

- *(checked)* Methods, constructors, operators and local functions have a block body, never `=> expression`, even for one line:
  ```csharp
  public int Row(int cell)
  {
      return cell / Size;
  }
  ```
  Lambdas (`button.Pressed += () => OnDigit(value);`), switch-expression arms and properties keep `=>`.

- *(checked)* Every `if`/`else` body is wrapped in `{ }`, even a single statement like `return;`. Loop bodies (`for`, `foreach`, `while`) follow the same rule.
- Check for null with `is null` / `is not null`, not `== null` / `!= null` (an overloaded `==` can change the result).

## Comments

- XML doc comments are multi-line, with the tags on their own lines — never `/// <summary>Text.</summary>` on one line:
  ```csharp
  /// <summary>
  /// Text.
  /// </summary>
  ```
