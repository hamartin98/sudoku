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
/// Generates puzzles with exactly one solution. Grids are flat int[81] arrays, row-major, 0 = empty.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public static class SudokuGenerator
{
	private const int AllDigits = 0b11_1111_1110; // bits 1..9

	/// <summary>Number of givens aimed for. Removal stops early if no more cells can go without losing uniqueness.</summary>
	public static int TargetClues(Difficulty difficulty) => difficulty switch
	{
		Difficulty.Easy => 40,
		Difficulty.Medium => 32,
		_ => 25,
	};

	public static (int[] Puzzle, int[] Solution) Generate(Difficulty difficulty, Random rng)
	{
		var solution = new int[81];
		FillRandom(solution, 0, rng);

		var puzzle = (int[])solution.Clone();
		int clues = 81;
		int target = TargetClues(difficulty);

		foreach (int i in Shuffled(81, rng))
		{
			if (clues <= target)
				break;

			int kept = puzzle[i];
			puzzle[i] = 0;
			if (CountSolutions(puzzle, 2) == 1)
				clues--;
			else
				puzzle[i] = kept;
		}

		return (puzzle, solution);
	}

	/// <summary>Counts solutions of a grid, stopping once <paramref name="limit"/> is reached.</summary>
	public static int CountSolutions(int[] grid, int limit)
	{
		var g = (int[])grid.Clone();
		var rows = new int[9];
		var cols = new int[9];
		var boxes = new int[9];

		for (int i = 0; i < 81; i++)
		{
			if (g[i] == 0)
				continue;
			int r = i / 9, c = i % 9, b = Box(r, c), bit = 1 << g[i];
			if (((rows[r] | cols[c] | boxes[b]) & bit) != 0)
				return 0; // givens already contradict each other
			rows[r] |= bit;
			cols[c] |= bit;
			boxes[b] |= bit;
		}

		int count = 0;
		Search(g, rows, cols, boxes, ref count, limit);
		return count;
	}

	private static void Search(int[] g, int[] rows, int[] cols, int[] boxes, ref int count, int limit)
	{
		// Pick the empty cell with the fewest candidates.
		int best = -1, bestMask = 0, bestCount = 10;
		for (int i = 0; i < 81; i++)
		{
			if (g[i] != 0)
				continue;
			int r = i / 9, c = i % 9;
			int mask = ~(rows[r] | cols[c] | boxes[Box(r, c)]) & AllDigits;
			int n = BitOperations.PopCount((uint)mask);
			if (n == 0)
				return; // dead end
			if (n < bestCount)
			{
				best = i;
				bestMask = mask;
				bestCount = n;
				if (n == 1)
					break;
			}
		}

		if (best == -1)
		{
			count++;
			return;
		}

		int br = best / 9, bc = best % 9, bb = Box(br, bc);
		while (bestMask != 0 && count < limit)
		{
			int bit = bestMask & -bestMask;
			bestMask &= bestMask - 1;

			g[best] = BitOperations.TrailingZeroCount(bit);
			rows[br] |= bit;
			cols[bc] |= bit;
			boxes[bb] |= bit;

			Search(g, rows, cols, boxes, ref count, limit);

			rows[br] &= ~bit;
			cols[bc] &= ~bit;
			boxes[bb] &= ~bit;
			g[best] = 0;
		}
	}

	private static bool FillRandom(int[] g, int pos, Random rng)
	{
		if (pos == 81)
			return true;

		foreach (int d in Shuffled(9, rng))
		{
			int digit = d + 1;
			if (!CanPlace(g, pos, digit))
				continue;
			g[pos] = digit;
			if (FillRandom(g, pos + 1, rng))
				return true;
		}

		g[pos] = 0;
		return false;
	}

	/// <summary>True if no other cell in the row, column or box of <paramref name="index"/> holds <paramref name="digit"/>.</summary>
	public static bool CanPlace(int[] g, int index, int digit)
	{
		int r = index / 9, c = index % 9, br = r / 3 * 3, bc = c / 3 * 3;
		for (int k = 0; k < 9; k++)
		{
			int rowCell = r * 9 + k, colCell = k * 9 + c, boxCell = (br + k / 3) * 9 + bc + k % 3;
			if ((rowCell != index && g[rowCell] == digit) ||
				(colCell != index && g[colCell] == digit) ||
				(boxCell != index && g[boxCell] == digit))
				return false;
		}
		return true;
	}

	private static int Box(int r, int c) => r / 3 * 3 + c / 3;

	private static int[] Shuffled(int n, Random rng)
	{
		var a = new int[n];
		for (int i = 0; i < n; i++)
			a[i] = i;
		rng.Shuffle(a);
		return a;
	}
}
