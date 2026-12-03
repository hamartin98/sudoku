using System;
using System.Numerics;

namespace Sudoku;

public enum Difficulty
{
    Easy,
    Medium,
    Hard,
}

/// <summary>
/// Generates puzzles with exactly one solution. Grids are flat int[81] arrays, row-major, 0 = empty.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public static class SudokuGenerator
{
    private const int AllDigits = 0b11_1111_1110; // bits 1..9

    /// <summary>
    /// Number of givens aimed for. Removal stops early if no more cells can go without losing uniqueness.
    /// </summary>
    public static int TargetClues(Difficulty difficulty) =>
        difficulty switch
        {
            Difficulty.Easy => 40,
            Difficulty.Medium => 32,
            _ => 25,
        };

    public static (int[] Puzzle, int[] Solution) Generate(Difficulty difficulty, Random random)
    {
        var solution = new int[81];
        FillRandom(solution, 0, random);

        var puzzle = (int[])solution.Clone();
        int clues = 81;
        int target = TargetClues(difficulty);

        foreach (int cell in Shuffled(81, random))
        {
            if (clues <= target)
            {
                break;
            }

            int kept = puzzle[cell];
            puzzle[cell] = 0;
            if (CountSolutions(puzzle, 2) == 1)
            {
                clues--;
            }
            else
            {
                puzzle[cell] = kept;
            }
        }

        return (puzzle, solution);
    }

    /// <summary>
    /// Counts solutions of a grid, stopping once <paramref name="limit"/> is reached.
    /// </summary>
    public static int CountSolutions(int[] grid, int limit)
    {
        var work = (int[])grid.Clone();
        var rows = new int[9];
        var cols = new int[9];
        var boxes = new int[9];

        for (int cell = 0; cell < 81; cell++)
        {
            if (work[cell] == 0)
            {
                continue;
            }
            int row = cell / 9,
                col = cell % 9,
                box = Box(row, col),
                bit = 1 << work[cell];
            if (((rows[row] | cols[col] | boxes[box]) & bit) != 0)
            {
                return 0; // givens already contradict each other
            }
            rows[row] |= bit;
            cols[col] |= bit;
            boxes[box] |= bit;
        }

        int count = 0;
        Search(work, rows, cols, boxes, ref count, limit);
        return count;
    }

    private static void Search(
        int[] grid,
        int[] rows,
        int[] cols,
        int[] boxes,
        ref int count,
        int limit
    )
    {
        // Pick the empty cell with the fewest candidates.
        int best = -1,
            bestMask = 0,
            bestCount = 10;
        for (int cell = 0; cell < 81; cell++)
        {
            if (grid[cell] != 0)
            {
                continue;
            }
            int row = cell / 9,
                col = cell % 9;
            int mask = ~(rows[row] | cols[col] | boxes[Box(row, col)]) & AllDigits;
            int candidates = BitOperations.PopCount((uint)mask);
            if (candidates == 0)
            {
                return; // dead end
            }
            if (candidates < bestCount)
            {
                best = cell;
                bestMask = mask;
                bestCount = candidates;
                if (candidates == 1)
                {
                    break;
                }
            }
        }

        if (best == -1)
        {
            count++;
            return;
        }

        int bestRow = best / 9,
            bestCol = best % 9,
            bestBox = Box(bestRow, bestCol);
        while (bestMask != 0 && count < limit)
        {
            int bit = bestMask & -bestMask;
            bestMask &= bestMask - 1;

            grid[best] = BitOperations.TrailingZeroCount(bit);
            rows[bestRow] |= bit;
            cols[bestCol] |= bit;
            boxes[bestBox] |= bit;

            Search(grid, rows, cols, boxes, ref count, limit);

            rows[bestRow] &= ~bit;
            cols[bestCol] &= ~bit;
            boxes[bestBox] &= ~bit;
            grid[best] = 0;
        }
    }

    private static bool FillRandom(int[] grid, int pos, Random random)
    {
        if (pos == 81)
        {
            return true;
        }

        foreach (int offset in Shuffled(9, random))
        {
            int digit = offset + 1;
            if (!CanPlace(grid, pos, digit))
            {
                continue;
            }
            grid[pos] = digit;
            if (FillRandom(grid, pos + 1, random))
            {
                return true;
            }
        }

        grid[pos] = 0;
        return false;
    }

    /// <summary>
    /// True if no other cell in the row, column or box of <paramref name="index"/> holds <paramref name="digit"/>.
    /// </summary>
    public static bool CanPlace(int[] grid, int index, int digit)
    {
        int row = index / 9,
            col = index % 9,
            boxRow = row / 3 * 3,
            boxCol = col / 3 * 3;
        for (int step = 0; step < 9; step++)
        {
            int rowCell = row * 9 + step,
                colCell = step * 9 + col,
                boxCell = (boxRow + step / 3) * 9 + boxCol + step % 3;
            if (
                (rowCell != index && grid[rowCell] == digit)
                || (colCell != index && grid[colCell] == digit)
                || (boxCell != index && grid[boxCell] == digit)
            )
            {
                return false;
            }
        }
        return true;
    }

    private static int Box(int row, int col) => row / 3 * 3 + col / 3;

    private static int[] Shuffled(int length, Random random)
    {
        var order = new int[length];
        for (int index = 0; index < length; index++)
        {
            order[index] = index;
        }
        random.Shuffle(order);
        return order;
    }
}
