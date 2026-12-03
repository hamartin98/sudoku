using System;
using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// State of one game: givens, the player's entries, pencil-mark notes, hints and undo history.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public class SudokuGame
{
    /// <summary>
    /// For each cell, the 20 other cells sharing its row, column or box.
    /// </summary>
    public static readonly int[][] Peers = BuildPeers();

    public int[] Solution { get; private set; } = new int[81];
    public int[] Values { get; private set; } = new int[81];

    /// <summary>
    /// Bit d (1..9) set = note d is marked.
    /// </summary>
    public int[] Notes { get; private set; } = new int[81];
    public bool[] Given { get; private set; } = new bool[81];
    public bool[] Hinted { get; private set; } = new bool[81];
    public Difficulty Difficulty { get; private set; }
    public int HintsUsed { get; private set; }
    public int GivenCount { get; private set; }

    private readonly Stack<(int[] Values, int[] Notes, bool[] Hinted)> _undo = new();

    public void NewGame(Difficulty difficulty, Random random)
    {
        var (puzzle, solution) = SudokuGenerator.Generate(difficulty, random);
        Load(puzzle, solution);
        Difficulty = difficulty;
    }

    public void Load(int[] puzzle, int[] solution)
    {
        Solution = (int[])solution.Clone();
        Values = (int[])puzzle.Clone();
        Notes = new int[81];
        Hinted = new bool[81];
        Given = new bool[81];
        GivenCount = 0;
        for (int cell = 0; cell < 81; cell++)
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

    public bool CanEdit(int cell) => cell >= 0 && cell < 81 && !Given[cell] && !Hinted[cell];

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
            var candidates = new List<int>();
            for (int cell = 0; cell < 81; cell++)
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
    /// True if the cell's digit also appears in its row, column or box.
    /// </summary>
    public bool IsConflict(int cell)
    {
        int value = Values[cell];
        if (value == 0)
        {
            return false;
        }
        foreach (int peer in Peers[cell])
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
            for (int cell = 0; cell < 81; cell++)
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

    public static bool ArePeers(int first, int second)
    {
        int firstRow = first / 9,
            firstCol = first % 9,
            secondRow = second / 9,
            secondCol = second % 9;
        return firstRow == secondRow
            || firstCol == secondCol
            || (firstRow / 3 == secondRow / 3 && firstCol / 3 == secondCol / 3);
    }

    private void ClearNoteFromPeers(int cell, int digit)
    {
        foreach (int peer in Peers[cell])
        {
            Notes[peer] &= ~(1 << digit);
        }
    }

    private void PushUndo() =>
        _undo.Push(((int[])Values.Clone(), (int[])Notes.Clone(), (bool[])Hinted.Clone()));

    private static int[][] BuildPeers()
    {
        var peers = new int[81][];
        for (int cell = 0; cell < 81; cell++)
        {
            var list = new List<int>(20);
            for (int other = 0; other < 81; other++)
            {
                if (other != cell && ArePeers(cell, other))
                {
                    list.Add(other);
                }
            }
            peers[cell] = list.ToArray();
        }
        return peers;
    }
}
