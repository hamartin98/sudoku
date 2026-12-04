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
/// Generates puzzles with exactly one solution. Grids are flat int arrays, row-major, 0 = empty,
/// with <see cref="SudokuLayout.CellCount"/> cells. Pure C# (no Godot types) so it can be tested
/// outside the engine.
/// </summary>
public static class SudokuGenerator
{
    /// <summary>
    /// Number of givens aimed for. Removal stops early if no more cells can go without losing uniqueness.
    /// </summary>
    public static int TargetClues(SudokuLayout layout, Difficulty difficulty)
    {
        return (layout.Size, difficulty) switch
        {
            (9, Difficulty.Easy) => 40,
            (9, Difficulty.Medium) => 32,
            (9, _) => 25,
            (_, Difficulty.Easy) => 150,
            (_, Difficulty.Medium) => 130,
            _ => 115,
        };
    }

    public static (int[] Puzzle, int[] Solution) Generate(
        SudokuLayout layout,
        Difficulty difficulty,
        Random random
    )
    {
        var filler = new Solver(new int[layout.CellCount], layout, random);
        filler.Run(1);
        int[] solution = filler.FirstSolution;

        int[] puzzle = (int[])solution.Clone();
        int clues = layout.CellCount;
        int target = TargetClues(layout, difficulty);

        foreach (int cell in Shuffled(layout.CellCount, random))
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
    /// The layout is taken from the grid's length.
    /// </summary>
    public static int CountSolutions(int[] grid, int limit)
    {
        var layout = SudokuLayout.ForCells(grid.Length);
        return new Solver((int[])grid.Clone(), layout, null).Run(limit);
    }

    private static int[] Shuffled(int length, Random random)
    {
        int[] order = new int[length];
        for (int index = 0; index < length; index++)
        {
            order[index] = index;
        }
        random.Shuffle(order);
        return order;
    }

    /// <summary>
    /// Backtracking search over bitmasks of the values used in each row, column and box, always
    /// branching on the empty cell with the fewest candidates. With a <see cref="Random"/> it tries
    /// candidates in random order, which turns it into a generator of random complete grids.
    /// </summary>
    private sealed class Solver
    {
        private readonly int[] _grid;
        private readonly SudokuLayout _layout;
        private readonly Random _random;
        private readonly int[] _rows;
        private readonly int[] _cols;
        private readonly int[] _boxes;
        private int _count;
        private int _limit;

        public Solver(int[] grid, SudokuLayout layout, Random random)
        {
            _grid = grid;
            _layout = layout;
            _random = random;
            _rows = new int[layout.Size];
            _cols = new int[layout.Size];
            _boxes = new int[layout.Size];
        }

        /// <summary>
        /// The first solution found by <see cref="Run"/>, or null if there was none.
        /// </summary>
        public int[] FirstSolution { get; private set; }

        public int Run(int limit)
        {
            for (int cell = 0; cell < _grid.Length; cell++)
            {
                if (_grid[cell] == 0)
                {
                    continue;
                }
                int bit = 1 << _grid[cell];
                if (((_rows[Row(cell)] | _cols[Col(cell)] | _boxes[Box(cell)]) & bit) != 0)
                {
                    return 0; // givens already contradict each other
                }
                Mark(cell, bit);
            }

            _count = 0;
            _limit = limit;
            Search();
            return _count;
        }

        private int Row(int cell)
        {
            return _layout.Row(cell);
        }

        private int Col(int cell)
        {
            return _layout.Col(cell);
        }

        private int Box(int cell)
        {
            return _layout.Box(cell);
        }

        private void Mark(int cell, int bit)
        {
            _rows[Row(cell)] |= bit;
            _cols[Col(cell)] |= bit;
            _boxes[Box(cell)] |= bit;
        }

        private void Unmark(int cell, int bit)
        {
            _rows[Row(cell)] &= ~bit;
            _cols[Col(cell)] &= ~bit;
            _boxes[Box(cell)] &= ~bit;
        }

        private void Search()
        {
            // Pick the empty cell with the fewest candidates.
            int best = -1,
                bestMask = 0,
                bestCount = int.MaxValue;
            for (int cell = 0; cell < _grid.Length; cell++)
            {
                if (_grid[cell] != 0)
                {
                    continue;
                }
                int mask =
                    ~(_rows[Row(cell)] | _cols[Col(cell)] | _boxes[Box(cell)]) & _layout.AllValues;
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
                _count++;
                FirstSolution ??= (int[])_grid.Clone();
                return;
            }

            foreach (int value in Candidates(bestMask, bestCount))
            {
                if (_count >= _limit)
                {
                    break;
                }
                int bit = 1 << value;
                _grid[best] = value;
                Mark(best, bit);
                Search();
                Unmark(best, bit);
                _grid[best] = 0;
            }
        }

        private int[] Candidates(int mask, int count)
        {
            int[] values = new int[count];
            for (int index = 0; index < count; index++)
            {
                values[index] = BitOperations.TrailingZeroCount(mask);
                mask &= mask - 1;
            }
            _random?.Shuffle(values);
            return values;
        }
    }
}
