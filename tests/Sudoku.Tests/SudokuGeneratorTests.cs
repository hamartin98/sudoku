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
        Assert.Equal(1, SudokuGenerator.CountSolutions(puzzle, 2));
        int clues = puzzle.Count(value => value != 0);
        Assert.InRange(clues, SudokuGenerator.TargetClues(layout, difficulty), cells - 1);
    }

    [Theory]
    [InlineData(81, Difficulty.Easy)]
    [InlineData(81, Difficulty.Medium)]
    [InlineData(256, Difficulty.Easy)]
    [InlineData(256, Difficulty.Medium)]
    [InlineData(256, Difficulty.Hard)]
    public void Generate_ReachesTargetClues(int cells, Difficulty difficulty)
    {
        var layout = SudokuLayout.ForCells(cells);

        (int[] puzzle, _) = SudokuGenerator.Generate(layout, difficulty, new Random(42));

        Assert.Equal(
            SudokuGenerator.TargetClues(layout, difficulty),
            puzzle.Count(value => value != 0)
        );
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
    public void TargetClues_DecreasesWithDifficulty(int cells)
    {
        var layout = SudokuLayout.ForCells(cells);
        int easy = SudokuGenerator.TargetClues(layout, Difficulty.Easy);
        int medium = SudokuGenerator.TargetClues(layout, Difficulty.Medium);
        int hard = SudokuGenerator.TargetClues(layout, Difficulty.Hard);

        Assert.True(easy > medium);
        Assert.True(medium > hard);
        Assert.True(hard < cells);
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
