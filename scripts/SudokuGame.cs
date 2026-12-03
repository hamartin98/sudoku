using System;
using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// State of one game: givens, the player's entries, pencil-mark notes, hints and undo history.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public class SudokuGame
{
	/// <summary>For each cell, the 20 other cells sharing its row, column or box.</summary>
	public static readonly int[][] Peers = BuildPeers();

	public int[] Solution { get; private set; } = new int[81];
	public int[] Values { get; private set; } = new int[81];
	/// <summary>Bit d (1..9) set = note d is marked.</summary>
	public int[] Notes { get; private set; } = new int[81];
	public bool[] Given { get; private set; } = new bool[81];
	public bool[] Hinted { get; private set; } = new bool[81];
	public Difficulty Difficulty { get; private set; }
	public int HintsUsed { get; private set; }
	public int GivenCount { get; private set; }

	private readonly Stack<(int[] Values, int[] Notes, bool[] Hinted)> _undo = new();

	public void NewGame(Difficulty difficulty, Random rng)
	{
		var (puzzle, solution) = SudokuGenerator.Generate(difficulty, rng);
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
		for (int i = 0; i < 81; i++)
		{
			Given[i] = puzzle[i] != 0;
			if (Given[i])
				GivenCount++;
		}
		HintsUsed = 0;
		_undo.Clear();
	}

	public bool CanEdit(int i) => i >= 0 && i < 81 && !Given[i] && !Hinted[i];

	/// <summary>Places a digit; entering the digit already in the cell clears it. Returns whether anything changed.</summary>
	public bool SetValue(int i, int digit)
	{
		if (!CanEdit(i))
			return false;
		PushUndo();
		Values[i] = Values[i] == digit ? 0 : digit;
		Notes[i] = 0;
		if (Values[i] != 0)
			ClearNoteFromPeers(i, Values[i]);
		return true;
	}

	public bool ToggleNote(int i, int digit)
	{
		if (!CanEdit(i) || Values[i] != 0)
			return false;
		PushUndo();
		Notes[i] ^= 1 << digit;
		return true;
	}

	public bool Erase(int i)
	{
		if (!CanEdit(i) || (Values[i] == 0 && Notes[i] == 0))
			return false;
		PushUndo();
		Values[i] = 0;
		Notes[i] = 0;
		return true;
	}

	public bool Undo()
	{
		if (_undo.Count == 0)
			return false;
		(Values, Notes, Hinted) = _undo.Pop();
		return true;
	}

	/// <summary>
	/// Fills in the correct digit at <paramref name="preferred"/> if it is empty or wrong, otherwise at a
	/// random empty or wrong cell. Returns the filled cell, or -1 if the grid is already solved.
	/// </summary>
	public int Hint(int preferred, Random rng)
	{
		int target = -1;
		if (CanEdit(preferred) && Values[preferred] != Solution[preferred])
		{
			target = preferred;
		}
		else
		{
			var candidates = new List<int>();
			for (int i = 0; i < 81; i++)
				if (CanEdit(i) && Values[i] != Solution[i])
					candidates.Add(i);
			if (candidates.Count > 0)
				target = candidates[rng.Next(candidates.Count)];
		}

		if (target < 0)
			return -1;

		PushUndo();
		Values[target] = Solution[target];
		Notes[target] = 0;
		Hinted[target] = true;
		ClearNoteFromPeers(target, Values[target]);
		HintsUsed++;
		return target;
	}

	/// <summary>True if the cell's digit also appears in its row, column or box.</summary>
	public bool IsConflict(int i)
	{
		int v = Values[i];
		if (v == 0)
			return false;
		foreach (int p in Peers[i])
			if (Values[p] == v)
				return true;
		return false;
	}

	public bool IsSolved
	{
		get
		{
			for (int i = 0; i < 81; i++)
				if (Values[i] != Solution[i])
					return false;
			return true;
		}
	}

	public int CountPlaced(int digit)
	{
		int n = 0;
		foreach (int v in Values)
			if (v == digit)
				n++;
		return n;
	}

	public static bool ArePeers(int a, int b)
	{
		int ra = a / 9, ca = a % 9, rb = b / 9, cb = b % 9;
		return ra == rb || ca == cb || (ra / 3 == rb / 3 && ca / 3 == cb / 3);
	}

	private void ClearNoteFromPeers(int i, int digit)
	{
		foreach (int p in Peers[i])
			Notes[p] &= ~(1 << digit);
	}

	private void PushUndo() =>
		_undo.Push(((int[])Values.Clone(), (int[])Notes.Clone(), (bool[])Hinted.Clone()));

	private static int[][] BuildPeers()
	{
		var peers = new int[81][];
		for (int i = 0; i < 81; i++)
		{
			var list = new List<int>(20);
			for (int j = 0; j < 81; j++)
				if (j != i && ArePeers(i, j))
					list.Add(j);
			peers[i] = list.ToArray();
		}
		return peers;
	}
}
