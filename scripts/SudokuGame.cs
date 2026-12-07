using System;
using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// State of one game: givens, the player's entries, pencil-mark notes, hints and undo history.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public class SudokuGame
{
    public SudokuLayout Layout { get; private set; } = SudokuLayout.Classic;
    public int[] Solution { get; private set; } = new int[81];
    public int[] Values { get; private set; } = new int[81];

    /// <summary>
    /// Bit v (1..<see cref="SudokuLayout.Size"/>) set = note for value v is marked.
    /// </summary>
    public int[] Notes { get; private set; } = new int[81];
    public bool[] Given { get; private set; } = new bool[81];
    public bool[] Hinted { get; private set; } = new bool[81];

    /// <summary>
    /// Cells found wrong by the last <see cref="Check"/>. A cell's mark is cleared when the player
    /// changes or erases it; see <see cref="ShowsMistake"/>.
    /// </summary>
    public bool[] Checked { get; private set; } = new bool[81];
    public Difficulty Difficulty { get; private set; }
    public int HintsUsed { get; private set; }
    public int GivenCount { get; private set; }

    private readonly Stack<(int[] Values, int[] Notes, bool[] Hinted)> _undo = new();

    public void NewGame(SudokuLayout layout, Difficulty difficulty, Random random)
    {
        (int[] puzzle, int[] solution) = SudokuGenerator.Generate(layout, difficulty, random);
        Load(puzzle, solution, difficulty);
    }

    /// <summary>
    /// Starts a game on <paramref name="puzzle"/>, for instance one generated off the main thread;
    /// the layout is taken from its length.
    /// </summary>
    public void Load(int[] puzzle, int[] solution, Difficulty difficulty = Difficulty.Medium)
    {
        Difficulty = difficulty;
        Layout = SudokuLayout.ForCells(puzzle.Length);
        int cellCount = Layout.CellCount;
        Solution = (int[])solution.Clone();
        Values = (int[])puzzle.Clone();
        Notes = new int[cellCount];
        Hinted = new bool[cellCount];
        Checked = new bool[cellCount];
        Given = new bool[cellCount];
        GivenCount = 0;
        for (int cell = 0; cell < cellCount; cell++)
        {
            Given[cell] = puzzle[cell] != 0;
            if (Given[cell])
            {
                GivenCount++;
            }
        }
        HintsUsed = 0;
        _undo.Clear();
    }

    /// <summary>
    /// Captures the game, with <paramref name="elapsed"/> seconds played, so it can be written to
    /// disk and continued with <see cref="Restore"/>. The arrays are copies.
    /// </summary>
    public SavedGame Save(double elapsed)
    {
        int[] puzzle = new int[Layout.CellCount];
        for (int cell = 0; cell < Layout.CellCount; cell++)
        {
            puzzle[cell] = Given[cell] ? Values[cell] : 0;
        }
        return new SavedGame
        {
            Difficulty = Difficulty,
            Puzzle = puzzle,
            Solution = (int[])Solution.Clone(),
            Values = (int[])Values.Clone(),
            Notes = (int[])Notes.Clone(),
            Hinted = (bool[])Hinted.Clone(),
            HintsUsed = HintsUsed,
            Elapsed = elapsed,
        };
    }

    /// <summary>
    /// Continues a game captured by <see cref="Save"/>, with an empty undo history. Returns false
    /// and leaves the current game unchanged if <paramref name="save"/> is not valid.
    /// </summary>
    public bool Restore(SavedGame save)
    {
        if (!save.IsValid())
        {
            return false;
        }
        Load(save.Puzzle, save.Solution, save.Difficulty);
        Values = (int[])save.Values.Clone();
        Notes = (int[])save.Notes.Clone();
        Hinted = (bool[])save.Hinted.Clone();
        HintsUsed = save.HintsUsed;
        return true;
    }

    public bool CanEdit(int cell)
    {
        return cell >= 0 && cell < Layout.CellCount && !Given[cell] && !Hinted[cell];
    }

    /// <summary>
    /// Places a digit; entering the digit already in the cell clears it. Returns whether anything changed.
    /// </summary>
    public bool SetValue(int cell, int digit)
    {
        if (!CanEdit(cell))
        {
            return false;
        }
        PushUndo();
        Values[cell] = Values[cell] == digit ? 0 : digit;
        Notes[cell] = 0;
        Checked[cell] = false;
        if (Values[cell] != 0)
        {
            ClearNoteFromPeers(cell, Values[cell]);
        }
        return true;
    }

    public bool ToggleNote(int cell, int digit)
    {
        if (!CanEdit(cell) || Values[cell] != 0)
        {
            return false;
        }
        PushUndo();
        Notes[cell] ^= 1 << digit;
        Checked[cell] = false;
        return true;
    }

    public bool Erase(int cell)
    {
        if (!CanEdit(cell) || (Values[cell] == 0 && Notes[cell] == 0))
        {
            return false;
        }
        PushUndo();
        Values[cell] = 0;
        Notes[cell] = 0;
        Checked[cell] = false;
        return true;
    }

    /// <summary>
    /// Sets the notes of every empty cell to its candidates: the values not yet placed in its
    /// row, column or box. Notes the player added or removed by hand are replaced. One move, so a
    /// single <see cref="Undo"/> reverts it. Returns whether any note changed.
    /// </summary>
    public bool FillNotes()
    {
        int allValues = ((1 << Layout.Size) - 1) << 1;
        int[] notes = new int[Layout.CellCount];
        bool changed = false;
        for (int cell = 0; cell < Layout.CellCount; cell++)
        {
            if (Values[cell] != 0)
            {
                continue;
            }
            int candidates = allValues;
            foreach (int peer in Layout.Peers[cell])
            {
                candidates &= ~(1 << Values[peer]);
            }
            notes[cell] = candidates;
            changed |= candidates != Notes[cell];
        }
        if (!changed)
        {
            return false;
        }
        PushUndo();
        for (int cell = 0; cell < Layout.CellCount; cell++)
        {
            if (notes[cell] != Notes[cell])
            {
                Checked[cell] = false;
            }
        }
        Notes = notes;
        return true;
    }

    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            return false;
        }
        (Values, Notes, Hinted) = _undo.Pop();
        return true;
    }

    /// <summary>
    /// Fills in the correct digit at <paramref name="preferred"/> if it is empty or wrong, otherwise at a
    /// random empty or wrong cell. Returns the filled cell, or -1 if the grid is already solved.
    /// </summary>
    public int Hint(int preferred, Random random)
    {
        int target = -1;
        if (CanEdit(preferred) && Values[preferred] != Solution[preferred])
        {
            target = preferred;
        }
        else
        {
            List<int> candidates = [];
            for (int cell = 0; cell < Layout.CellCount; cell++)
            {
                if (CanEdit(cell) && Values[cell] != Solution[cell])
                {
                    candidates.Add(cell);
                }
            }
            if (candidates.Count > 0)
            {
                target = candidates[random.Next(candidates.Count)];
            }
        }

        if (target < 0)
        {
            return -1;
        }

        PushUndo();
        Values[target] = Solution[target];
        Notes[target] = 0;
        Hinted[target] = true;
        ClearNoteFromPeers(target, Values[target]);
        HintsUsed++;
        return target;
    }

    /// <summary>
    /// True if the cell holds a digit that differs from the solution. Givens and hints never do.
    /// </summary>
    public bool IsWrong(int cell)
    {
        return Values[cell] != 0 && Values[cell] != Solution[cell];
    }

    /// <summary>
    /// True if the cell is empty and has notes, but none of them is its solution digit.
    /// </summary>
    public bool HasWrongNotes(int cell)
    {
        return Values[cell] == 0 && Notes[cell] != 0 && (Notes[cell] & (1 << Solution[cell])) == 0;
    }

    /// <summary>
    /// Marks every cell with a wrong digit or wrong notes (see <see cref="Checked"/> and
    /// <see cref="HasWrongNotes"/>) and returns how many there are. Not a move: it is not undone
    /// and changes no values.
    /// </summary>
    public int Check()
    {
        int mistakes = 0;
        for (int cell = 0; cell < Layout.CellCount; cell++)
        {
            Checked[cell] = IsWrong(cell) || HasWrongNotes(cell);
            if (Checked[cell])
            {
                mistakes++;
            }
        }
        return mistakes;
    }

    /// <summary>
    /// True if the cell should be shown as a mistake: it holds a wrong digit and either
    /// <paramref name="autoCheck"/> is on or the last <see cref="Check"/> marked it, or it has
    /// wrong notes that the last check marked (auto-check leaves notes alone). A mark left on a
    /// cell whose wrong digit was undone back into place shows again, as it is still wrong.
    /// </summary>
    public bool ShowsMistake(int cell, bool autoCheck)
    {
        return (IsWrong(cell) && (autoCheck || Checked[cell]))
            || (HasWrongNotes(cell) && Checked[cell]);
    }

    /// <summary>
    /// True if the cell's digit also appears in its row, column or box.
    /// </summary>
    public bool IsConflict(int cell)
    {
        int value = Values[cell];
        if (value == 0)
        {
            return false;
        }
        foreach (int peer in Layout.Peers[cell])
        {
            if (Values[peer] == value)
            {
                return true;
            }
        }
        return false;
    }

    public bool IsSolved
    {
        get
        {
            for (int cell = 0; cell < Layout.CellCount; cell++)
            {
                if (Values[cell] != Solution[cell])
                {
                    return false;
                }
            }
            return true;
        }
    }

    public int CountPlaced(int digit)
    {
        int count = 0;
        foreach (int value in Values)
        {
            if (value == digit)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// How many more times <paramref name="digit"/> can be placed: the grid holds it
    /// <see cref="SudokuLayout.Size"/> times, less the cells showing it now (wrong entries
    /// included, as the player sees them), never below 0.
    /// </summary>
    public int Remaining(int digit)
    {
        return Math.Max(0, Layout.Size - CountPlaced(digit));
    }

    private void ClearNoteFromPeers(int cell, int digit)
    {
        foreach (int peer in Layout.Peers[cell])
        {
            Notes[peer] &= ~(1 << digit);
        }
    }

    private void PushUndo()
    {
        _undo.Push(((int[])Values.Clone(), (int[])Notes.Clone(), (bool[])Hinted.Clone()));
    }
}
