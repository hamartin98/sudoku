namespace Sudoku.Tests;

public class SudokuGeneratorTests
{
    /// <summary>
    /// Every difficulty for both layouts (given by cell count, 81 or 256), with a few seeds each;
    /// fewer for 16×16, which is slower to generate.
    /// </summary>
    public static TheoryData<int, Difficulty, int> LayoutsDifficultiesAndSeeds()
    {
        var data = new TheoryData<int, Difficulty, int>();
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                data.Add(81, difficulty, seed);
            }
            for (int seed = 1; seed <= 2; seed++)
            {
                data.Add(256, difficulty, seed);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(LayoutsDifficultiesAndSeeds))]
    public void Generate_ReturnsValidPuzzle(int cells, Difficulty difficulty, int seed)
    {
        var layout = SudokuLayout.ForCells(cells);

        (int[] puzzle, int[] solution) = SudokuGenerator.Generate(
            layout,
            difficulty,
            new Random(seed)
        );

        Assert.True(TestGrids.IsValidSolution(solution, layout));
        Assert.Equal(cells, puzzle.Length);
        for (int cell = 0; cell < cells; cell++)
        {
            if (puzzle[cell] != 0)
            {
                Assert.Equal(solution[cell], puzzle[cell]);
            }
        }
        // A puzzle the logic solver finishes has one solution; brute force on a near-minimal
        // 16×16 grid can take minutes, so it is only the fallback.
        Assert.True(
            new LogicSolver(puzzle).Solve(Technique.XYWing)
                || SudokuGenerator.CountSolutions(puzzle, 2) == 1
        );
        int clues = puzzle.Count(value => value != 0);
        Assert.InRange(clues, SudokuGenerator.MinClues(layout, difficulty), cells - 1);
        Assert.True(SudokuGenerator.Rate(puzzle) <= difficulty);
    }

    public static TheoryData<int, Difficulty> LayoutsAndDifficulties()
    {
        var data = new TheoryData<int, Difficulty>();
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            data.Add(81, difficulty);
            data.Add(256, difficulty);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(LayoutsAndDifficulties))]
    public void Generate_RatesAsAskedDifficulty(int cells, Difficulty difficulty)
    {
        var layout = SudokuLayout.ForCells(cells);

        (int[] puzzle, _) = SudokuGenerator.Generate(layout, difficulty, new Random(42));

        Assert.Equal(difficulty, SudokuGenerator.Rate(puzzle));
    }

    [Fact]
    public void Generate_FallsBackToHardestEasierPuzzle()
    {
        // With this seed no attempt at Hard needs more than Medium techniques.
        (int[] puzzle, _) = SudokuGenerator.Generate(
            SudokuLayout.Classic,
            Difficulty.Hard,
            new Random(5)
        );

        Assert.Equal(Difficulty.Medium, SudokuGenerator.Rate(puzzle));
        Assert.Equal(1, SudokuGenerator.CountSolutions(puzzle, 2));
    }

    [Theory]
    [InlineData(81)]
    [InlineData(256)]
    public void Generate_EasiestLevelsKeepMinClues(int cells)
    {
        var layout = SudokuLayout.ForCells(cells);
        Difficulty[] levels = [Difficulty.Beginner, Difficulty.Easy];
        foreach (Difficulty difficulty in levels)
        {
            (int[] puzzle, _) = SudokuGenerator.Generate(layout, difficulty, new Random(42));

            Assert.Equal(
                SudokuGenerator.MinClues(layout, difficulty),
                puzzle.Count(value => value != 0)
            );
        }
    }

    [Fact]
    public void Generate_SameSeedGivesSamePuzzle()
    {
        SudokuLayout layout = SudokuLayout.Classic;
        (int[] Puzzle, int[] Solution) first = SudokuGenerator.Generate(
            layout,
            Difficulty.Medium,
            new Random(7)
        );
        (int[] Puzzle, int[] Solution) second = SudokuGenerator.Generate(
            layout,
            Difficulty.Medium,
            new Random(7)
        );

        Assert.Equal(first.Puzzle, second.Puzzle);
        Assert.Equal(first.Solution, second.Solution);
    }

    [Theory]
    [InlineData(81)]
    [InlineData(256)]
    public void MinClues_NeverRisesWithDifficulty(int cells)
    {
        var layout = SudokuLayout.ForCells(cells);
        Difficulty[] levels = Enum.GetValues<Difficulty>();
        for (int index = 1; index < levels.Length; index++)
        {
            Assert.True(
                SudokuGenerator.MinClues(layout, levels[index])
                    <= SudokuGenerator.MinClues(layout, levels[index - 1])
            );
        }
        Assert.True(SudokuGenerator.MinClues(layout, Difficulty.Beginner) < cells);
        Assert.Equal(0, SudokuGenerator.MinClues(layout, Difficulty.Medium));
    }

    [Fact]
    public void HardestTechnique_IsRatedAsItsDifficulty()
    {
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            Technique technique = SudokuGenerator.HardestTechnique(difficulty);
            Difficulty expected = difficulty == Difficulty.Master ? Difficulty.Expert : difficulty;
            Assert.Equal(expected, SudokuGenerator.DifficultyOf(technique));
        }
    }

    [Fact]
    public void DifficultyOf_NeverFallsForHarderTechniques()
    {
        Technique[] techniques = Enum.GetValues<Technique>();
        for (int index = 1; index < techniques.Length; index++)
        {
            Assert.True(
                SudokuGenerator.DifficultyOf(techniques[index])
                    >= SudokuGenerator.DifficultyOf(techniques[index - 1])
            );
        }
    }

    [Theory]
    [MemberData(nameof(LogicSolverTests.PuzzlesByTechnique), MemberType = typeof(LogicSolverTests))]
    public void Rate_IsTheLevelOfTheHardestTechnique(
        Technique technique,
        string puzzle,
        string solution
    )
    {
        Assert.Equal(
            SudokuGenerator.DifficultyOf(technique),
            SudokuGenerator.Rate(TestGrids.Parse(puzzle))
        );
        Assert.Equal(Difficulty.Beginner, SudokuGenerator.Rate(TestGrids.Parse(solution)));
    }

    [Fact]
    public void Rate_PuzzleBeyondTheTechniquesIsMaster()
    {
        Assert.Equal(
            Difficulty.Master,
            SudokuGenerator.Rate(TestGrids.Parse(LogicSolverTests.Unsolvable))
        );
    }

    [Fact]
    public void CountSolutions_SolvedGridHasOne()
    {
        Assert.Equal(1, SudokuGenerator.CountSolutions(TestGrids.Solution, 2));
    }

    [Fact]
    public void CountSolutions_KnownPuzzleHasOne()
    {
        Assert.Equal(1, SudokuGenerator.CountSolutions(TestGrids.Puzzle, 2));
    }

    [Theory]
    [InlineData(81, 1)]
    [InlineData(81, 2)]
    [InlineData(81, 5)]
    [InlineData(256, 2)]
    public void CountSolutions_StopsAtLimit(int cells, int limit)
    {
        Assert.Equal(limit, SudokuGenerator.CountSolutions(new int[cells], limit));
    }

    [Theory]
    [InlineData(81, 8)] // same row
    [InlineData(81, 72)] // same column
    [InlineData(81, 20)] // same box
    [InlineData(256, 255 - 15 * 16)] // same row, last column
    public void CountSolutions_ContradictoryGivensHaveNone(int cells, int other)
    {
        int[] grid = new int[cells];
        grid[0] = 5;
        grid[other] = 5;

        Assert.Equal(0, SudokuGenerator.CountSolutions(grid, 2));
    }

    [Fact]
    public void CountSolutions_DoesNotModifyInput()
    {
        int[] grid = (int[])TestGrids.Puzzle.Clone();

        SudokuGenerator.CountSolutions(grid, 2);

        Assert.Equal(TestGrids.Puzzle, grid);
    }

    [Fact]
    public void CountSolutions_UnderconstrainedGridHasSeveral()
    {
        int[] grid = new int[81];
        Array.Copy(TestGrids.Solution, grid, 9); // only the first row given

        Assert.Equal(2, SudokuGenerator.CountSolutions(grid, 2));
    }

    [Fact]
    public void CountSolutions_RejectsUnknownGridSize()
    {
        Assert.Throws<ArgumentException>(() => SudokuGenerator.CountSolutions(new int[80], 2));
    }
}
