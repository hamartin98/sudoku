namespace Sudoku.Tests;

public class SudokuGeneratorTests
{
    public static TheoryData<Difficulty, int> DifficultiesAndSeeds()
    {
        var data = new TheoryData<Difficulty, int>();
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                data.Add(difficulty, seed);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(DifficultiesAndSeeds))]
    public void Generate_ReturnsValidSolution(Difficulty difficulty, int seed)
    {
        var (_, solution) = SudokuGenerator.Generate(difficulty, new Random(seed));

        Assert.True(TestGrids.IsValidSolution(solution));
    }

    [Theory]
    [MemberData(nameof(DifficultiesAndSeeds))]
    public void Generate_PuzzleGivensMatchSolution(Difficulty difficulty, int seed)
    {
        var (puzzle, solution) = SudokuGenerator.Generate(difficulty, new Random(seed));

        Assert.Equal(81, puzzle.Length);
        for (int cell = 0; cell < 81; cell++)
        {
            if (puzzle[cell] != 0)
            {
                Assert.Equal(solution[cell], puzzle[cell]);
            }
        }
    }

    [Theory]
    [MemberData(nameof(DifficultiesAndSeeds))]
    public void Generate_PuzzleHasUniqueSolution(Difficulty difficulty, int seed)
    {
        var (puzzle, _) = SudokuGenerator.Generate(difficulty, new Random(seed));

        Assert.Equal(1, SudokuGenerator.CountSolutions(puzzle, 2));
    }

    [Theory]
    [MemberData(nameof(DifficultiesAndSeeds))]
    public void Generate_KeepsAtLeastTargetClues(Difficulty difficulty, int seed)
    {
        var (puzzle, _) = SudokuGenerator.Generate(difficulty, new Random(seed));

        int clues = puzzle.Count(value => value != 0);
        Assert.InRange(clues, SudokuGenerator.TargetClues(difficulty), 80);
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    public void Generate_ReachesTargetCluesForEasierDifficulties(Difficulty difficulty)
    {
        var (puzzle, _) = SudokuGenerator.Generate(difficulty, new Random(42));

        Assert.Equal(SudokuGenerator.TargetClues(difficulty), puzzle.Count(value => value != 0));
    }

    [Fact]
    public void Generate_SameSeedGivesSamePuzzle()
    {
        var first = SudokuGenerator.Generate(Difficulty.Medium, new Random(7));
        var second = SudokuGenerator.Generate(Difficulty.Medium, new Random(7));

        Assert.Equal(first.Puzzle, second.Puzzle);
        Assert.Equal(first.Solution, second.Solution);
    }

    [Fact]
    public void TargetClues_DecreasesWithDifficulty()
    {
        int easy = SudokuGenerator.TargetClues(Difficulty.Easy);
        int medium = SudokuGenerator.TargetClues(Difficulty.Medium);
        int hard = SudokuGenerator.TargetClues(Difficulty.Hard);

        Assert.True(easy > medium);
        Assert.True(medium > hard);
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
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void CountSolutions_StopsAtLimit(int limit)
    {
        Assert.Equal(limit, SudokuGenerator.CountSolutions(new int[81], limit));
    }

    [Fact]
    public void CountSolutions_ContradictoryGivensHaveNone()
    {
        var grid = new int[81];
        grid[0] = 5;
        grid[8] = 5; // same row

        Assert.Equal(0, SudokuGenerator.CountSolutions(grid, 2));
    }

    [Fact]
    public void CountSolutions_DoesNotModifyInput()
    {
        var grid = (int[])TestGrids.Puzzle.Clone();

        SudokuGenerator.CountSolutions(grid, 2);

        Assert.Equal(TestGrids.Puzzle, grid);
    }

    [Fact]
    public void CountSolutions_UnderconstrainedGridHasSeveral()
    {
        var grid = new int[81];
        Array.Copy(TestGrids.Solution, grid, 9); // only the first row given

        Assert.Equal(2, SudokuGenerator.CountSolutions(grid, 2));
    }

    [Theory]
    [InlineData(1, 5)] // same row as the 5 in cell 0
    [InlineData(9, 5)] // same column
    [InlineData(10, 5)] // same box
    public void CanPlace_RejectsDigitInPeer(int index, int digit)
    {
        var grid = new int[81];
        grid[0] = 5;

        Assert.False(SudokuGenerator.CanPlace(grid, index, digit));
    }

    [Fact]
    public void CanPlace_AllowsDigitOutsidePeers()
    {
        var grid = new int[81];
        grid[0] = 5;

        Assert.True(SudokuGenerator.CanPlace(grid, 40, 5));
    }

    [Fact]
    public void CanPlace_IgnoresTheCellItself()
    {
        var grid = new int[81];
        grid[0] = 5;

        Assert.True(SudokuGenerator.CanPlace(grid, 0, 5));
    }
}
