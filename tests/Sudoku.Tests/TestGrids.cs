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
        return digits.Select(character => character - '0').ToArray();
    }

    public static SudokuGame NewGame()
    {
        var game = new SudokuGame();
        game.Load(Puzzle, Solution);
        return game;
    }

    /// <summary>
    /// True if every row, column and box holds each digit 1..9 exactly once.
    /// </summary>
    public static bool IsValidSolution(int[] grid)
    {
        if (grid.Length != 81)
        {
            return false;
        }
        for (int unit = 0; unit < 9; unit++)
        {
            int rowSeen = 0,
                colSeen = 0,
                boxSeen = 0;
            for (int step = 0; step < 9; step++)
            {
                int boxCell = (unit / 3 * 3 + step / 3) * 9 + unit % 3 * 3 + step % 3;
                rowSeen |= 1 << grid[unit * 9 + step];
                colSeen |= 1 << grid[step * 9 + unit];
                boxSeen |= 1 << grid[boxCell];
            }
            const int allDigits = 0b11_1111_1110;
            if (rowSeen != allDigits || colSeen != allDigits || boxSeen != allDigits)
            {
                return false;
            }
        }
        return true;
    }
}
