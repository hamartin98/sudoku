namespace Sudoku.Tests;

public class SavedGameTests
{
    private const int Empty = TestGrids.FirstEmpty;
    private const int GivenCell = TestGrids.FirstGiven;

    /// <summary>
    /// A game with a placed digit, a note and a hint, so every saved array has something in it.
    /// </summary>
    private static SudokuGame PlayedGame()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);
        game.ToggleNote(3, 6);
        game.Hint(5, new Random(1));
        return game;
    }

    [Fact]
    public void Save_CapturesGameState()
    {
        SudokuGame game = PlayedGame();

        SavedGame save = game.Save(12.5);

        Assert.Equal(TestGrids.Puzzle, save.Puzzle);
        Assert.Equal(game.Solution, save.Solution);
        Assert.Equal(game.Values, save.Values);
        Assert.Equal(game.Notes, save.Notes);
        Assert.Equal(game.Hinted, save.Hinted);
        Assert.Equal(1, save.HintsUsed);
        Assert.Equal(12.5, save.Elapsed);
        Assert.True(save.IsValid());
    }

    [Fact]
    public void Save_CopiesArrays()
    {
        SudokuGame game = PlayedGame();
        SavedGame save = game.Save(0);

        game.SetValue(Empty, 4);

        Assert.Equal(4, save.Values[Empty]);
    }

    [Fact]
    public void Restore_ContinuesSavedGame()
    {
        SudokuGame original = PlayedGame();
        var game = new SudokuGame();
        game.NewGame(SudokuLayout.Large, Difficulty.Hard, new Random(2));

        Assert.True(game.Restore(original.Save(5)));

        Assert.Same(SudokuLayout.Classic, game.Layout);
        Assert.Equal(original.Values, game.Values);
        Assert.Equal(original.Notes, game.Notes);
        Assert.Equal(original.Hinted, game.Hinted);
        Assert.Equal(original.Given, game.Given);
        Assert.Equal(original.Solution, game.Solution);
        Assert.Equal(original.GivenCount, game.GivenCount);
        Assert.Equal(original.HintsUsed, game.HintsUsed);
        Assert.Equal(original.Difficulty, game.Difficulty);
        Assert.False(game.Undo());
        Assert.False(game.CanEdit(5));
    }

    [Fact]
    public void Restore_InvalidSave_LeavesGameUnchanged()
    {
        SudokuGame game = PlayedGame();
        int[] values = (int[])game.Values.Clone();
        SavedGame save = game.Save(0);
        save.Values = [];

        Assert.False(game.Restore(save));

        Assert.Equal(values, game.Values);
        Assert.True(game.Undo());
    }

    [Fact]
    public void Json_RoundTrips()
    {
        SudokuGame original = PlayedGame();

        var save = SavedGame.FromJson(original.Save(42).ToJson());

        Assert.NotNull(save);
        var game = new SudokuGame();
        Assert.True(game.Restore(save));
        Assert.Equal(original.Values, game.Values);
        Assert.Equal(original.Notes, game.Notes);
        Assert.Equal(original.Hinted, game.Hinted);
        Assert.Equal(42, save.Elapsed);
    }

    [Fact]
    public void Json_WritesDifficultyByName()
    {
        SudokuGame game = PlayedGame();

        string json = game.Save(0).ToJson();

        Assert.Contains($"\"{game.Difficulty}\"", json);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"Puzzle\":null}")]
    public void FromJson_RejectsBadText(string json)
    {
        Assert.Null(SavedGame.FromJson(json));
    }

    [Fact]
    public void FromJson_RejectsInvalidGame()
    {
        SavedGame save = PlayedGame().Save(0);
        save.HintsUsed = -1;

        Assert.Null(SavedGame.FromJson(save.ToJson()));
    }

    public static TheoryData<string> Corruptions =>
        [
            "puzzle null",
            "solution null",
            "values null",
            "notes null",
            "hinted null",
            "puzzle length",
            "difficulty",
            "hints used",
            "elapsed infinite",
            "elapsed negative",
            "solution length",
            "values length",
            "notes length",
            "hinted length",
            "solution low",
            "solution high",
            "value low",
            "value high",
            "given not solution",
            "given overwritten",
            "hinted given",
            "hinted wrong",
            "note out of range",
        ];

    [Theory]
    [MemberData(nameof(Corruptions))]
    public void IsValid_RejectsInconsistentSave(string corruption)
    {
        SavedGame save = PlayedGame().Save(0);
        Corrupt(save, corruption);

        Assert.False(save.IsValid());
    }

    [Fact]
    public void IsValid_AcceptsLargeLayout()
    {
        var game = new SudokuGame();
        game.NewGame(SudokuLayout.Large, Difficulty.Easy, new Random(3));

        Assert.True(game.Save(0).IsValid());
    }

    private static void Corrupt(SavedGame save, string corruption)
    {
        switch (corruption)
        {
            case "puzzle null":
                save.Puzzle = null;
                break;
            case "solution null":
                save.Solution = null;
                break;
            case "values null":
                save.Values = null;
                break;
            case "notes null":
                save.Notes = null;
                break;
            case "hinted null":
                save.Hinted = null;
                break;
            case "puzzle length":
                save.Puzzle = new int[80];
                break;
            case "difficulty":
                save.Difficulty = (Difficulty)99;
                break;
            case "hints used":
                save.HintsUsed = -1;
                break;
            case "elapsed infinite":
                save.Elapsed = double.PositiveInfinity;
                break;
            case "elapsed negative":
                save.Elapsed = -1;
                break;
            case "solution length":
                save.Solution = new int[80];
                break;
            case "values length":
                save.Values = new int[80];
                break;
            case "notes length":
                save.Notes = new int[80];
                break;
            case "hinted length":
                save.Hinted = new bool[80];
                break;
            case "solution low":
                save.Solution[Empty] = 0;
                break;
            case "solution high":
                save.Solution[Empty] = 10;
                break;
            case "value low":
                save.Values[Empty] = -1;
                break;
            case "value high":
                save.Values[Empty] = 10;
                break;
            case "given not solution":
                save.Puzzle[GivenCell] = 1;
                save.Values[GivenCell] = 1;
                break;
            case "given overwritten":
                save.Values[GivenCell] = 1;
                break;
            case "hinted given":
                save.Hinted[GivenCell] = true;
                break;
            case "hinted wrong":
                save.Hinted[Empty] = true;
                save.Values[Empty] = 1;
                break;
            case "note out of range":
                save.Notes[Empty] = 1;
                break;
        }
    }
}
