# C# code style

[CSharpier](https://csharpier.com) handles layout (indentation, wrapping, spacing); format every changed `.cs` file with it. These rules cover what it doesn't enforce.

- XML doc comments are multi-line, with the tags on their own lines — never `/// <summary>Text.</summary>` on one line:
  ```csharp
  /// <summary>
  /// Text.
  /// </summary>
  ```
- Names (locals, parameters, loop counters, lambda parameters, fields) are at least 3 characters and meaningful: `index`, `row`, `col`, `item`, `random` — not `i`, `r`, `c`, `x`, `rng`.
- Initialize collections with collection expressions (`[...]`), not `new[] { ... }`, `new T[] { ... }`, `new List<T>()` or `Array.Empty<T>()`: `Button[] buttons = [];`, `List<int> values = [];`, `_buttons = [first, second];`. A collection expression needs a target type, so declare the type instead of `var` (`List<int> list = [];`), and put one that a `foreach` loops over in a typed local first:
  ```csharp
  string[] sides = ["left", "right", "top", "bottom"];
  foreach (string side in sides)
  {
      ...
  }
  ```
- Every `if`/`else` body is wrapped in `{ }`, even a single statement like `return;`. Loop bodies (`for`, `foreach`, `while`) follow the same rule.
