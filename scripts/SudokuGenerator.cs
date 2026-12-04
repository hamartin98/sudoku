using System;
using System.Linq;
using System.Numerics;

namespace Sudoku;

/// <summary>
/// How hard a puzzle is, by the hardest <see cref="Technique"/> it takes to solve it
/// (<see cref="SudokuGenerator.Rate"/>), not by how many givens it has.
/// </summary>
public enum Difficulty
{
    /// <summary>
    /// Hidden singles only.
    /// </summary>
    Beginner,

    /// <summary>
    /// Needs naked singles.
    /// </summary>
    Easy,

    /// <summary>
    /// Needs locked candidates, naked pairs or hidden pairs.
    /// </summary>
    Medium,

    /// <summary>
    /// Needs triples or an X-Wing.
    /// </summary>
    Hard,

    /// <summary>
    /// Needs a Swordfish or an XY-Wing.
    /// </summary>
    Expert,

    /// <summary>
    /// None of the techniques <see cref="LogicSolver"/> knows is enough: it takes chains or
    /// trial and error.
    /// </summary>
    Master,
}

/// <summary>
/// Generates puzzles with exactly one solution. Grids are flat int arrays, row-major, 0 = empty,
/// with <see cref="SudokuLayout.CellCount"/> cells. Pure C# (no Godot types) so it can be tested
/// outside the engine.
/// </summary>
public static class SudokuGenerator
{
    /// <summary>
    /// Complete grids tried before <see cref="Generate"/> settles for the hardest puzzle it made
    /// below the asked difficulty.
    /// </summary>
    public const int MaxAttempts = 100;

    /// <summary>
    /// The hardest technique a puzzle of <paramref name="difficulty"/> may need. Master puzzles
    /// need more than this, so it is the same as Expert's.
    /// </summary>
    public static Technique HardestTechnique(Difficulty difficulty)
    {
        return difficulty switch
        {
            Difficulty.Beginner => Technique.HiddenSingle,
            Difficulty.Easy => Technique.NakedSingle,
            Difficulty.Medium => Technique.HiddenPair,
            Difficulty.Hard => Technique.XWing,
            _ => Technique.XYWing,
        };
    }

    /// <summary>
    /// The difficulty of a puzzle whose hardest step is <paramref name="technique"/>.
    /// </summary>
    public static Difficulty DifficultyOf(Technique technique)
    {
        return technique switch
        {
            Technique.HiddenSingle => Difficulty.Beginner,
            Technique.NakedSingle => Difficulty.Easy,
            <= Technique.HiddenPair => Difficulty.Medium,
            <= Technique.XWing => Difficulty.Hard,
            _ => Difficulty.Expert,
        };
    }

    /// <summary>
    /// The difficulty of a puzzle with a unique solution: the level of the hardest technique
    /// <see cref="LogicSolver"/> needs, or <see cref="Difficulty.Master"/> if they are not enough.
    /// </summary>
    public static Difficulty Rate(int[] puzzle)
    {
        var solver = new LogicSolver(puzzle);
        if (!solver.Solve(Technique.XYWing))
        {
            return Difficulty.Master;
        }
        return solver.Hardest is Technique hardest ? DifficultyOf(hardest) : Difficulty.Beginner;
    }

    /// <summary>
    /// Givens the easiest levels keep at least, so there is less to scan for; the harder levels
    /// remove every clue their techniques allow.
    /// </summary>
    public static int MinClues(SudokuLayout layout, Difficulty difficulty)
    {
        return (layout.Size, difficulty) switch
        {
            (9, Difficulty.Beginner) => 36,
            (9, Difficulty.Easy) => 30,
            (_, Difficulty.Beginner) => 140,
            (_, Difficulty.Easy) => 120,
            _ => 0,
        };
    }

    /// <summary>
    /// A puzzle that rates as <paramref name="difficulty"/>, with its solution. Each attempt fills a
    /// random grid and empties cells in random order, keeping a cell empty only while the puzzle
    /// can still be solved with the difficulty's techniques (any unique puzzle for Master). If that
    /// gives an easier puzzle, a second try first empties the grid with Expert techniques and puts
    /// clues back until the difficulty's techniques are enough again. If no attempt in
    /// <see cref="MaxAttempts"/> needs the difficulty's harder techniques, the hardest puzzle made
    /// is returned.
    /// </summary>
    public static (int[] Puzzle, int[] Solution) Generate(
        SudokuLayout layout,
        Difficulty difficulty,
        Random random
    )
    {
        (int[] Puzzle, int[] Solution) best = default;
        Difficulty bestRating = Difficulty.Beginner;
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var filler = new Solver(new int[layout.CellCount], layout, random);
            filler.Run(1);
            int[] solution = filler.FirstSolution;
            int minClues = MinClues(layout, difficulty);
            int[] puzzle = Reduce(solution, difficulty, minClues, random);
            Difficulty rating = Rate(puzzle);
            if (rating < difficulty && difficulty is > Difficulty.Easy and < Difficulty.Expert)
            {
                puzzle = Reduce(Harden(solution, difficulty, random), difficulty, minClues, random);
                rating = Rate(puzzle);
            }
            if (rating == difficulty)
            {
                return (puzzle, solution);
            }
            if (best.Puzzle is null || rating > bestRating)
            {
                best = (puzzle, solution);
                bestRating = rating;
            }
        }
        return best;
    }

    /// <summary>
    /// Empties the filled cells of <paramref name="start"/> in random order, keeping each one empty
    /// only if the puzzle stays solvable at <paramref name="difficulty"/>, and stopping at
    /// <paramref name="minClues"/> givens.
    /// </summary>
    private static int[] Reduce(int[] start, Difficulty difficulty, int minClues, Random random)
    {
        Technique hardest =
            difficulty == Difficulty.Master ? Technique.HiddenPair : HardestTechnique(difficulty);
        int[] puzzle = (int[])start.Clone();
        int clues = puzzle.Count(value => value != 0);
        foreach (int cell in Shuffled(puzzle.Length, random))
        {
            if (clues <= minClues)
            {
                break;
            }
            int kept = puzzle[cell];
            if (kept == 0)
            {
                continue;
            }
            puzzle[cell] = 0;
            bool solvable =
                new LogicSolver(puzzle).Solve(hardest)
                || (difficulty == Difficulty.Master && IsUnique(puzzle, MasterSearchBudget));
            if (solvable)
            {
                clues--;
            }
            else
            {
                puzzle[cell] = kept;
            }
        }
        return puzzle;
    }

    /// <summary>
    /// A puzzle that is just solvable at <paramref name="difficulty"/>: reduced as far as Expert
    /// techniques allow, then given back clues of <paramref name="solution"/> in random order until
    /// the difficulty's techniques solve it.
    /// </summary>
    private static int[] Harden(int[] solution, Difficulty difficulty, Random random)
    {
        int[] puzzle = Reduce(solution, Difficulty.Expert, 0, random);
        Technique hardest = HardestTechnique(difficulty);
        foreach (int cell in Shuffled(puzzle.Length, random))
        {
            if (new LogicSolver(puzzle).Solve(hardest))
            {
                break;
            }
            puzzle[cell] = solution[cell];
        }
        return puzzle;
    }

    /// <summary>
    /// Search steps <see cref="Reduce"/> spends proving a Master puzzle unique. Proving it for a
    /// near-minimal 16×16 grid can take minutes, so past this the clue is kept instead.
    /// </summary>
    private const int MasterSearchBudget = 5000;

    /// <summary>
    /// True if <paramref name="grid"/> has exactly one solution and the search proves it within
    /// <paramref name="budget"/> steps.
    /// </summary>
    private static bool IsUnique(int[] grid, int budget)
    {
        var layout = SudokuLayout.ForCells(grid.Length);
        var solver = new Solver((int[])grid.Clone(), layout, null) { Budget = budget };
        return solver.Run(2) == 1 && solver.Budget >= 0;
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

        /// <summary>
        /// Search steps left; <see cref="Run"/> gives up once it drops below zero. Unlimited
        /// unless set.
        /// </summary>
        public int Budget { get; set; } = int.MaxValue;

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
            if (--Budget < 0)
            {
                return;
            }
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
                if (_count >= _limit || Budget < 0)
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
