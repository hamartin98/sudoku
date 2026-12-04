namespace Sudoku.Tests;

/// <summary>
/// Fixed grids and grid checks shared by the tests.
/// </summary>
internal static class TestGrids
{
    /// <summary>
    /// A well-known puzzle with a unique solution (<see cref="Solution"/>) and 30 givens.
    /// </summary>
    public static readonly int[] Puzzle = Parse(
        "530070000"
            + "600195000"
            + "098000060"
            + "800060003"
            + "400803001"
            + "700020006"
            + "060000280"
            + "000419005"
            + "000080079"
    );

    public static readonly int[] Solution = Parse(
        "534678912"
            + "672195348"
            + "198342567"
            + "859761423"
            + "426853791"
            + "713924856"
            + "961537284"
            + "287419635"
            + "345286179"
    );

    /// <summary>
    /// Index of the first empty cell in <see cref="Puzzle"/> (row 0, column 2; solution digit 4).
    /// </summary>
    public const int FirstEmpty = 2;

    /// <summary>
    /// Index of a given cell in <see cref="Puzzle"/> (row 0, column 0; digit 5).
    /// </summary>
    public const int FirstGiven = 0;

    public static int[] Parse(string digits)
    {
        return [.. digits.Select(character => character - '0')];
    }

    public static SudokuGame NewGame()
    {
        var game = new SudokuGame();
        game.Load(Puzzle, Solution);
        return game;
    }

    /// <summary>
    /// True if every row, column and box holds each value 1..Size exactly once.
    /// </summary>
    public static bool IsValidSolution(int[] grid, SudokuLayout layout)
    {
        if (grid.Length != layout.CellCount)
        {
            return false;
        }
        int[] rowSeen = new int[layout.Size];
        int[] colSeen = new int[layout.Size];
        int[] boxSeen = new int[layout.Size];
        for (int cell = 0; cell < layout.CellCount; cell++)
        {
            int bit = 1 << grid[cell];
            rowSeen[layout.Row(cell)] |= bit;
            colSeen[layout.Col(cell)] |= bit;
            boxSeen[layout.Box(cell)] |= bit;
        }
        for (int unit = 0; unit < layout.Size; unit++)
        {
            if (
                rowSeen[unit] != layout.AllValues
                || colSeen[unit] != layout.AllValues
                || boxSeen[unit] != layout.AllValues
            )
            {
                return false;
            }
        }
        return true;
    }
}
