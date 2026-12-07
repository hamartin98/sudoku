namespace Sudoku.Tests;

public class SudokuGameTests
{
    private const int Empty = TestGrids.FirstEmpty;
    private const int GivenCell = TestGrids.FirstGiven;

    [Fact]
    public void Load_SetsGivensAndState()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.Equal(30, game.GivenCount);
        Assert.Equal(TestGrids.Puzzle, game.Values);
        Assert.Equal(TestGrids.Solution, game.Solution);
        for (int cell = 0; cell < 81; cell++)
        {
            Assert.Equal(TestGrids.Puzzle[cell] != 0, game.Given[cell]);
            Assert.False(game.Hinted[cell]);
            Assert.Equal(0, game.Notes[cell]);
        }
        Assert.Equal(0, game.HintsUsed);
    }

    [Fact]
    public void Load_CopiesInputArrays()
    {
        int[] puzzle = (int[])TestGrids.Puzzle.Clone();
        var game = new SudokuGame();
        game.Load(puzzle, TestGrids.Solution);

        puzzle[Empty] = 9;

        Assert.Equal(0, game.Values[Empty]);
    }

    [Fact]
    public void Load_ClearsPreviousGame()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);
        game.Hint(Empty + 1, new Random(1));

        game.Load(TestGrids.Puzzle, TestGrids.Solution);

        Assert.Equal(TestGrids.Puzzle, game.Values);
        Assert.Equal(0, game.HintsUsed);
        Assert.DoesNotContain(true, game.Hinted);
        Assert.False(game.Undo());
    }

    [Fact]
    public void NewGame_LoadsGeneratedPuzzle()
    {
        var game = new SudokuGame();

        game.NewGame(SudokuLayout.Classic, Difficulty.Easy, new Random(3));

        Assert.Equal(Difficulty.Easy, game.Difficulty);
        Assert.Equal(game.Values.Count(value => value != 0), game.GivenCount);
        Assert.Same(SudokuLayout.Classic, game.Layout);
        Assert.True(TestGrids.IsValidSolution(game.Solution, SudokuLayout.Classic));
        Assert.False(game.IsSolved);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(81)]
    [InlineData(GivenCell)]
    public void CanEdit_FalseForOutOfRangeAndGivenCells(int cell)
    {
        Assert.False(TestGrids.NewGame().CanEdit(cell));
    }

    [Fact]
    public void CanEdit_TrueForEmptyCell()
    {
        Assert.True(TestGrids.NewGame().CanEdit(Empty));
    }

    [Fact]
    public void SetValue_PlacesDigit()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.True(game.SetValue(Empty, 4));

        Assert.Equal(4, game.Values[Empty]);
    }

    [Fact]
    public void SetValue_SameDigitAgainClearsCell()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);

        Assert.True(game.SetValue(Empty, 4));

        Assert.Equal(0, game.Values[Empty]);
    }

    [Fact]
    public void SetValue_OnGivenCellDoesNothing()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.False(game.SetValue(GivenCell, 1));

        Assert.Equal(5, game.Values[GivenCell]);
        Assert.False(game.Undo());
    }

    [Fact]
    public void SetValue_ClearsOwnNotesAndDigitFromPeerNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        const int rowPeer = 3; // row 0
        const int colPeer = 65; // row 7, column 2
        const int nonPeer = 40; // centre cell, empty
        game.ToggleNote(Empty, 1);
        game.ToggleNote(rowPeer, 4);
        game.ToggleNote(rowPeer, 6);
        game.ToggleNote(colPeer, 4);
        game.ToggleNote(nonPeer, 4);

        game.SetValue(Empty, 4);

        Assert.Equal(0, game.Notes[Empty]);
        Assert.Equal(1 << 6, game.Notes[rowPeer]);
        Assert.Equal(0, game.Notes[colPeer]);
        Assert.Equal(1 << 4, game.Notes[nonPeer]);
    }

    [Fact]
    public void ToggleNote_TogglesBit()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.True(game.ToggleNote(Empty, 3));
        Assert.Equal(1 << 3, game.Notes[Empty]);

        Assert.True(game.ToggleNote(Empty, 3));
        Assert.Equal(0, game.Notes[Empty]);
    }

    [Fact]
    public void ToggleNote_RejectedOnFilledOrGivenCell()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);

        Assert.False(game.ToggleNote(Empty, 3));
        Assert.False(game.ToggleNote(GivenCell, 3));
        Assert.Equal(0, game.Notes[Empty]);
    }

    [Fact]
    public void FillNotes_SetsCandidatesOfEmptyCells()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.True(game.FillNotes());

        // Row 0 has 5, 3, 7; column 2 has 8; the box has 5, 3, 6, 9, 8.
        Assert.Equal((1 << 1) | (1 << 2) | (1 << 4), game.Notes[Empty]);
        Assert.Equal(0, game.Notes[GivenCell]);
        for (int cell = 0; cell < 81; cell++)
        {
            if (game.Values[cell] == 0)
            {
                Assert.NotEqual(0, game.Notes[cell] & (1 << game.Solution[cell]));
            }
        }
    }

    [Fact]
    public void FillNotes_SkipsFilledCellsAndUsesPlacedDigits()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);
        int rowPeer = Empty + 1;

        Assert.True(game.FillNotes());

        Assert.Equal(0, game.Notes[Empty]);
        Assert.Equal(0, game.Notes[rowPeer] & (1 << 4));
    }

    [Fact]
    public void FillNotes_ReplacesHandMadeNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        game.ToggleNote(Empty, 9);

        Assert.True(game.FillNotes());

        Assert.Equal((1 << 1) | (1 << 2) | (1 << 4), game.Notes[Empty]);
    }

    [Fact]
    public void FillNotes_AgainChangesNothing()
    {
        SudokuGame game = TestGrids.NewGame();
        game.FillNotes();
        int[] notes = (int[])game.Notes.Clone();

        Assert.False(game.FillNotes());

        Assert.Equal(notes, game.Notes);
        Assert.True(game.Undo());
        Assert.False(game.Undo());
    }

    [Fact]
    public void FillNotes_UndoRestoresPreviousNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        game.ToggleNote(Empty, 9);

        game.FillNotes();

        Assert.True(game.Undo());
        Assert.Equal(1 << 9, game.Notes[Empty]);
        Assert.Equal(0, game.Notes[Empty + 1]);
    }

    [Fact]
    public void FillNotes_LargeLayoutUsesValuesUpToSixteen()
    {
        var game = new SudokuGame();
        game.NewGame(SudokuLayout.Large, Difficulty.Easy, new Random(5));

        Assert.True(game.FillNotes());

        for (int cell = 0; cell < SudokuLayout.Large.CellCount; cell++)
        {
            if (game.Values[cell] == 0)
            {
                Assert.NotEqual(0, game.Notes[cell] & (1 << game.Solution[cell]));
                Assert.Equal(0, game.Notes[cell] & 1);
            }
        }
    }

    [Fact]
    public void Erase_ClearsValueAndNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);

        Assert.True(game.Erase(Empty));
        Assert.Equal(0, game.Values[Empty]);

        game.ToggleNote(Empty, 2);
        Assert.True(game.Erase(Empty));
        Assert.Equal(0, game.Notes[Empty]);
    }

    [Fact]
    public void Erase_NothingToEraseReturnsFalse()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.False(game.Erase(Empty));
        Assert.False(game.Erase(GivenCell));
        Assert.False(game.Undo());
    }

    [Fact]
    public void Undo_EmptyHistoryReturnsFalse()
    {
        Assert.False(TestGrids.NewGame().Undo());
    }

    [Fact]
    public void Undo_RestoresValuesAndNotesInReverseOrder()
    {
        SudokuGame game = TestGrids.NewGame();
        game.ToggleNote(Empty, 4);
        game.SetValue(Empty, 4);
        game.SetValue(Empty, 7);

        Assert.True(game.Undo());
        Assert.Equal(4, game.Values[Empty]);

        Assert.True(game.Undo());
        Assert.Equal(0, game.Values[Empty]);
        Assert.Equal(1 << 4, game.Notes[Empty]);

        Assert.True(game.Undo());
        Assert.Equal(0, game.Notes[Empty]);

        Assert.False(game.Undo());
    }

    [Fact]
    public void Undo_RestoresPeerNotesClearedByPlacement()
    {
        SudokuGame game = TestGrids.NewGame();
        const int rowPeer = 3;
        game.ToggleNote(rowPeer, 4);
        game.SetValue(Empty, 4);

        game.Undo();

        Assert.Equal(1 << 4, game.Notes[rowPeer]);
    }

    [Fact]
    public void Hint_FillsPreferredWrongCellAndLocksIt()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 9);

        int filled = game.Hint(Empty, new Random(1));

        Assert.Equal(Empty, filled);
        Assert.Equal(TestGrids.Solution[Empty], game.Values[Empty]);
        Assert.True(game.Hinted[Empty]);
        Assert.False(game.CanEdit(Empty));
        Assert.Equal(1, game.HintsUsed);
    }

    [Fact]
    public void Hint_PicksAnotherCellWhenPreferredIsGivenOrCorrect()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, TestGrids.Solution[Empty]);

        int fromCorrect = game.Hint(Empty, new Random(1));
        int fromGiven = game.Hint(GivenCell, new Random(1));

        Assert.NotEqual(Empty, fromCorrect);
        Assert.NotEqual(GivenCell, fromGiven);
        Assert.Equal(TestGrids.Solution[fromCorrect], game.Values[fromCorrect]);
        Assert.Equal(TestGrids.Solution[fromGiven], game.Values[fromGiven]);
        Assert.Equal(2, game.HintsUsed);
    }

    [Fact]
    public void Hint_ClearsDigitFromPeerNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        const int rowPeer = 3;
        game.ToggleNote(rowPeer, TestGrids.Solution[Empty]);

        game.Hint(Empty, new Random(1));

        Assert.Equal(0, game.Notes[rowPeer]);
    }

    [Fact]
    public void Hint_OnSolvedGridReturnsMinusOne()
    {
        var game = new SudokuGame();
        game.Load(TestGrids.Solution, TestGrids.Solution);

        Assert.Equal(-1, game.Hint(0, new Random(1)));
        Assert.Equal(0, game.HintsUsed);
    }

    [Fact]
    public void Undo_RevertsHint()
    {
        SudokuGame game = TestGrids.NewGame();
        game.Hint(Empty, new Random(1));

        game.Undo();

        Assert.Equal(0, game.Values[Empty]);
        Assert.False(game.Hinted[Empty]);
        Assert.True(game.CanEdit(Empty));
    }

    [Fact]
    public void IsConflict_DetectsDuplicateInRow()
    {
        SudokuGame game = TestGrids.NewGame();

        game.SetValue(Empty, 5); // the given in cell 0 is also 5

        Assert.True(game.IsConflict(Empty));
        Assert.True(game.IsConflict(GivenCell));
    }

    [Fact]
    public void IsConflict_FalseForEmptyAndValidCells()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, 4);

        Assert.False(game.IsConflict(Empty));
        Assert.False(game.IsConflict(Empty + 1));
        Assert.False(game.IsConflict(GivenCell));
    }

    [Fact]
    public void IsSolved_OnlyWhenEveryCellMatchesSolution()
    {
        SudokuGame game = TestGrids.NewGame();
        Assert.False(game.IsSolved);

        for (int cell = 0; cell < 81; cell++)
        {
            if (game.CanEdit(cell))
            {
                game.SetValue(cell, TestGrids.Solution[cell]);
            }
        }
        Assert.True(game.IsSolved);

        game.Erase(Empty);
        Assert.False(game.IsSolved);
    }

    [Fact]
    public void CountPlaced_CountsGivensAndEntries()
    {
        SudokuGame game = TestGrids.NewGame();
        int givenFours = TestGrids.Puzzle.Count(value => value == 4);

        game.SetValue(Empty, 4);

        Assert.Equal(givenFours + 1, game.CountPlaced(4));
    }

    [Fact]
    public void Remaining_CountsDownAsDigitsArePlaced()
    {
        SudokuGame game = TestGrids.NewGame();
        int givenFours = TestGrids.Puzzle.Count(value => value == 4);

        Assert.Equal(9 - givenFours, game.Remaining(4));
        game.SetValue(Empty, 4);
        Assert.Equal(8 - givenFours, game.Remaining(4));
        game.Undo();
        Assert.Equal(9 - givenFours, game.Remaining(4));
    }

    [Fact]
    public void Remaining_NeverBelowZero()
    {
        SudokuGame game = TestGrids.NewGame();
        for (int cell = 0; cell < 81; cell++)
        {
            game.SetValue(cell, 4);
        }

        Assert.True(game.CountPlaced(4) > 9);
        Assert.Equal(0, game.Remaining(4));
    }

    [Fact]
    public void Remaining_SolvedGridHasNoneLeft()
    {
        var game = new SudokuGame();
        game.Load(TestGrids.Solution, TestGrids.Solution);

        for (int digit = 1; digit <= 9; digit++)
        {
            Assert.Equal(0, game.Remaining(digit));
        }
    }

    [Fact]
    public void NewGame_LargeLayoutUsesSixteenValues()
    {
        var game = new SudokuGame();

        game.NewGame(SudokuLayout.Large, Difficulty.Medium, new Random(5));

        Assert.Same(SudokuLayout.Large, game.Layout);
        Assert.Equal(256, game.Values.Length);
        Assert.Equal(256, game.Notes.Length);
        Assert.True(TestGrids.IsValidSolution(game.Solution, SudokuLayout.Large));
        Assert.Equal(game.Values.Count(value => value != 0), game.GivenCount);
        Assert.False(game.CanEdit(256));
    }

    [Fact]
    public void LargeLayout_NotesAndPlacementUseValuesUpToSixteen()
    {
        var game = new SudokuGame();
        game.NewGame(SudokuLayout.Large, Difficulty.Easy, new Random(5));
        int cell = Array.IndexOf(game.Values, 0);
        int peer = Array.Find(SudokuLayout.Large.Peers[cell], other => game.Values[other] == 0);

        Assert.True(game.ToggleNote(peer, 16));
        Assert.True(game.SetValue(cell, 16));

        Assert.Equal(16, game.Values[cell]);
        Assert.Equal(0, game.Notes[peer]);
    }

    [Fact]
    public void Load_SwitchesLayoutByGridSize()
    {
        var game = new SudokuGame();
        game.NewGame(SudokuLayout.Large, Difficulty.Easy, new Random(5));

        game.Load(TestGrids.Puzzle, TestGrids.Solution);

        Assert.Same(SudokuLayout.Classic, game.Layout);
        Assert.Equal(81, game.Values.Length);
        Assert.Equal(81, game.Hinted.Length);
    }

    private static int WrongDigit(int cell)
    {
        return TestGrids.Solution[cell] % 9 + 1;
    }

    [Fact]
    public void IsWrong_OnlyForDigitsThatDifferFromSolution()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.False(game.IsWrong(Empty));
        Assert.False(game.IsWrong(GivenCell));
        game.SetValue(Empty, TestGrids.Solution[Empty]);
        Assert.False(game.IsWrong(Empty));
        game.SetValue(Empty, WrongDigit(Empty));
        Assert.True(game.IsWrong(Empty));
    }

    [Fact]
    public void Check_MarksWrongCellsAndCountsThem()
    {
        SudokuGame game = TestGrids.NewGame();
        int correct = Empty + 1;
        game.SetValue(Empty, WrongDigit(Empty));
        game.SetValue(correct, TestGrids.Solution[correct]);

        Assert.Equal(1, game.Check());
        Assert.True(game.Checked[Empty]);
        Assert.False(game.Checked[correct]);
        Assert.Equal(1, game.Checked.Count(marked => marked));
    }

    [Fact]
    public void Check_NoMistakes_ReturnsZero()
    {
        SudokuGame game = TestGrids.NewGame();

        Assert.Equal(0, game.Check());
        Assert.DoesNotContain(true, game.Checked);
    }

    [Fact]
    public void Check_IsNotUndone()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));
        game.Check();

        Assert.True(game.Undo());
        Assert.False(game.Undo());
    }

    [Fact]
    public void ShowsMistake_NeedsCheckOrAutoCheck()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));

        Assert.False(game.ShowsMistake(Empty, false));
        Assert.True(game.ShowsMistake(Empty, true));
        game.Check();
        Assert.True(game.ShowsMistake(Empty, false));
        Assert.False(game.ShowsMistake(GivenCell, true));
    }

    [Fact]
    public void SetValue_ClearsCheckMark()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));
        game.Check();

        game.SetValue(Empty, WrongDigit(Empty) % 9 + 1);

        Assert.False(game.Checked[Empty]);
    }

    [Fact]
    public void Erase_ClearsCheckMark()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));
        game.Check();

        game.Erase(Empty);

        Assert.False(game.Checked[Empty]);
    }

    [Fact]
    public void Undo_ShowsCheckedMistakeAgain()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));
        game.Check();
        game.Erase(Empty);

        game.Undo();

        Assert.False(game.Checked[Empty]);
        Assert.False(game.ShowsMistake(Empty, false));
        Assert.True(game.ShowsMistake(Empty, true));
    }

    [Fact]
    public void HasWrongNotes_TrueOnlyWhenNotesMissTheSolution()
    {
        SudokuGame game = TestGrids.NewGame();
        int other = Empty + 1;

        Assert.False(game.HasWrongNotes(Empty));
        game.ToggleNote(Empty, WrongDigit(Empty));
        Assert.True(game.HasWrongNotes(Empty));
        game.ToggleNote(Empty, TestGrids.Solution[Empty]);
        Assert.False(game.HasWrongNotes(Empty));
        Assert.False(game.HasWrongNotes(GivenCell));
        game.SetValue(other, WrongDigit(other));
        Assert.False(game.HasWrongNotes(other));
    }

    [Fact]
    public void Check_MarksCellsWithWrongNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        int correct = Empty + 1;
        game.ToggleNote(Empty, WrongDigit(Empty));
        game.ToggleNote(correct, TestGrids.Solution[correct]);
        game.ToggleNote(correct, WrongDigit(correct));

        Assert.Equal(1, game.Check());
        Assert.True(game.Checked[Empty]);
        Assert.False(game.Checked[correct]);
    }

    [Fact]
    public void ShowsMistake_WrongNotesOnlyAfterCheck()
    {
        SudokuGame game = TestGrids.NewGame();
        game.ToggleNote(Empty, WrongDigit(Empty));

        Assert.False(game.ShowsMistake(Empty, true));
        game.Check();
        Assert.True(game.ShowsMistake(Empty, false));
        Assert.True(game.ShowsMistake(Empty, true));
    }

    [Fact]
    public void ToggleNote_ClearsCheckMark()
    {
        SudokuGame game = TestGrids.NewGame();
        game.ToggleNote(Empty, WrongDigit(Empty));
        game.Check();

        game.ToggleNote(Empty, TestGrids.Solution[Empty]);

        Assert.False(game.Checked[Empty]);
        Assert.False(game.ShowsMistake(Empty, false));
    }

    [Fact]
    public void FillNotes_ClearsCheckMarksOfChangedNotes()
    {
        SudokuGame game = TestGrids.NewGame();
        int wrongCell = Empty + 1;
        game.ToggleNote(Empty, WrongDigit(Empty));
        game.SetValue(wrongCell, WrongDigit(wrongCell));
        game.Check();

        game.FillNotes();

        Assert.False(game.Checked[Empty]);
        Assert.True(game.Checked[wrongCell]);
    }

    [Fact]
    public void Load_ClearsCheckMarks()
    {
        SudokuGame game = TestGrids.NewGame();
        game.SetValue(Empty, WrongDigit(Empty));
        game.Check();

        game.Load(TestGrids.Puzzle, TestGrids.Solution);

        Assert.DoesNotContain(true, game.Checked);
    }
}
