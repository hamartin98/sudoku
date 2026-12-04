using System;
using System.Collections.Generic;
using System.Numerics;

namespace Sudoku;

/// <summary>
/// Solving techniques a person uses, easiest first. <see cref="LogicSolver"/> always tries them
/// in this order, so a later one is only used when every earlier one is stuck.
/// </summary>
public enum Technique
{
    /// <summary>
    /// A value fits in only one cell of a row, column or box (a full house included).
    /// </summary>
    HiddenSingle,

    /// <summary>
    /// A cell has only one candidate left.
    /// </summary>
    NakedSingle,

    /// <summary>
    /// Pointing and claiming: a value's candidates in a box all lie on one row or column (or
    /// those of a row or column all lie in one box), so it goes from the rest of that line or box.
    /// </summary>
    LockedCandidates,
    NakedPair,
    HiddenPair,
    NakedTriple,
    HiddenTriple,
    XWing,
    Swordfish,

    /// <summary>
    /// A two-candidate pivot {a, b} sees pincers {a, c} and {b, c}: one of the pincers is c, so
    /// c goes from every cell that sees both.
    /// </summary>
    XYWing,
}

/// <summary>
/// Solves a puzzle the way a person does, with pencil-mark <see cref="Technique"/>s and no
/// guessing, and records the hardest technique it needed. Every step only removes candidates
/// that cannot be right, so a puzzle it solves has exactly one solution. Values and candidate
/// bits follow <see cref="SudokuGame"/>: values 1..Size, bit v = candidate v.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public sealed class LogicSolver
{
    private readonly SudokuLayout _layout;
    private readonly int[] _values;
    private readonly int[] _candidates;
    private int _empty;

    /// <summary>
    /// Starts from <paramref name="puzzle"/> (0 = empty); the layout is taken from its length.
    /// </summary>
    public LogicSolver(int[] puzzle)
    {
        _layout = SudokuLayout.ForCells(puzzle.Length);
        _values = new int[puzzle.Length];
        _candidates = new int[puzzle.Length];
        _empty = puzzle.Length;
        Array.Fill(_candidates, _layout.AllValues);
        for (int cell = 0; cell < puzzle.Length; cell++)
        {
            if (puzzle[cell] != 0)
            {
                Place(cell, puzzle[cell]);
            }
        }
    }

    /// <summary>
    /// The grid as far as it is solved, 0 for the cells still empty.
    /// </summary>
    public int[] Values => (int[])_values.Clone();

    /// <summary>
    /// The hardest technique <see cref="Solve"/> used so far, or null if it used none.
    /// </summary>
    public Technique? Hardest { get; private set; }

    /// <summary>
    /// Applies the techniques up to <paramref name="hardestAllowed"/>, easiest first, until the
    /// grid is full or none of them makes progress. True if the grid was solved.
    /// </summary>
    public bool Solve(Technique hardestAllowed)
    {
        while (_empty > 0)
        {
            Technique? used = Step(hardestAllowed);
            if (used is null)
            {
                return false;
            }
            if (Hardest is null || used > Hardest)
            {
                Hardest = used;
            }
        }
        return true;
    }

    private Technique? Step(Technique hardestAllowed)
    {
        for (Technique technique = Technique.HiddenSingle; technique <= hardestAllowed; technique++)
        {
            if (Apply(technique))
            {
                return technique;
            }
        }
        return null;
    }

    private bool Apply(Technique technique)
    {
        return technique switch
        {
            Technique.HiddenSingle => HiddenSingles(),
            Technique.NakedSingle => NakedSingles(),
            Technique.LockedCandidates => LockedCandidates(),
            Technique.NakedPair => NakedSubset(2),
            Technique.HiddenPair => HiddenSubset(2),
            Technique.NakedTriple => NakedSubset(3),
            Technique.HiddenTriple => HiddenSubset(3),
            Technique.XWing => Fish(2),
            Technique.Swordfish => Fish(3),
            _ => XYWing(),
        };
    }

    private void Place(int cell, int value)
    {
        _values[cell] = value;
        _candidates[cell] = 0;
        _empty--;
        int bit = 1 << value;
        foreach (int peer in _layout.Peers[cell])
        {
            _candidates[peer] &= ~bit;
        }
    }

    /// <summary>
    /// Removes the candidates in <paramref name="mask"/> from a cell; true if any were there.
    /// </summary>
    private bool Remove(int cell, int mask)
    {
        if ((_candidates[cell] & mask) == 0)
        {
            return false;
        }
        _candidates[cell] &= ~mask;
        return true;
    }

    private static int Count(int mask)
    {
        return BitOperations.PopCount((uint)mask);
    }

    /// <summary>
    /// Places every hidden single it finds in one pass over the units.
    /// </summary>
    private bool HiddenSingles()
    {
        bool placed = false;
        foreach (int[] unit in _layout.Units)
        {
            int once = 0;
            int twice = 0;
            foreach (int cell in unit)
            {
                twice |= once & _candidates[cell];
                once |= _candidates[cell];
            }
            int unique = once & ~twice;
            while (unique != 0)
            {
                int value = BitOperations.TrailingZeroCount(unique);
                unique &= unique - 1;
                // An earlier placement in this pass may have taken the value's only cell.
                foreach (int cell in unit)
                {
                    if ((_candidates[cell] & (1 << value)) != 0)
                    {
                        Place(cell, value);
                        placed = true;
                        break;
                    }
                }
            }
        }
        return placed;
    }

    /// <summary>
    /// Places every naked single it finds in one pass over the cells.
    /// </summary>
    private bool NakedSingles()
    {
        bool placed = false;
        for (int cell = 0; cell < _candidates.Length; cell++)
        {
            if (Count(_candidates[cell]) == 1)
            {
                Place(cell, BitOperations.TrailingZeroCount(_candidates[cell]));
                placed = true;
            }
        }
        return placed;
    }

    private bool LockedCandidates()
    {
        int size = _layout.Size;
        for (int value = 1; value <= size; value++)
        {
            int bit = 1 << value;
            for (int unit = 0; unit < _layout.Units.Length; unit++)
            {
                int rows = 0;
                int cols = 0;
                int boxes = 0;
                foreach (int cell in _layout.Units[unit])
                {
                    if ((_candidates[cell] & bit) != 0)
                    {
                        rows |= 1 << _layout.Row(cell);
                        cols |= 1 << _layout.Col(cell);
                        boxes |= 1 << _layout.Box(cell);
                    }
                }
                if (rows == 0)
                {
                    continue;
                }
                bool changed =
                    unit < 2 * size
                        // A row or column: pointing into one box.
                        ? Count(boxes) == 1 && RemoveOutside(2 * size + Bit(boxes), unit, bit)
                        // A box: claimed by one row or one column.
                        : (Count(rows) == 1 && RemoveOutside(Bit(rows), unit, bit))
                            || (Count(cols) == 1 && RemoveOutside(size + Bit(cols), unit, bit));
                if (changed)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static int Bit(int mask)
    {
        return BitOperations.TrailingZeroCount(mask);
    }

    /// <summary>
    /// Removes <paramref name="bit"/> from the cells of unit <paramref name="target"/> that are not
    /// in unit <paramref name="keep"/>; true if any had it.
    /// </summary>
    private bool RemoveOutside(int target, int keep, int bit)
    {
        bool changed = false;
        foreach (int cell in _layout.Units[target])
        {
            if (Array.IndexOf(_layout.Units[keep], cell) < 0)
            {
                changed |= Remove(cell, bit);
            }
        }
        return changed;
    }

    /// <summary>
    /// <paramref name="size"/> cells of a unit whose candidates together hold only
    /// <paramref name="size"/> values: those values go from the unit's other cells.
    /// </summary>
    private bool NakedSubset(int size)
    {
        foreach (int[] unit in _layout.Units)
        {
            List<int> pool = [];
            foreach (int cell in unit)
            {
                int count = Count(_candidates[cell]);
                if (count >= 2 && count <= size)
                {
                    pool.Add(cell);
                }
            }
            bool changed = ForEachCombination(
                pool,
                size,
                chosen =>
                {
                    int union = 0;
                    foreach (int cell in chosen)
                    {
                        union |= _candidates[cell];
                    }
                    if (Count(union) != size)
                    {
                        return false;
                    }
                    bool removed = false;
                    foreach (int cell in unit)
                    {
                        if (Array.IndexOf(chosen, cell) < 0)
                        {
                            removed |= Remove(cell, union);
                        }
                    }
                    return removed;
                }
            );
            if (changed)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// <paramref name="size"/> values that fit in only <paramref name="size"/> cells of a unit:
    /// those cells lose every other candidate.
    /// </summary>
    private bool HiddenSubset(int size)
    {
        int[] places = new int[_layout.Size + 1];
        foreach (int[] unit in _layout.Units)
        {
            Array.Clear(places);
            for (int index = 0; index < unit.Length; index++)
            {
                int mask = _candidates[unit[index]];
                while (mask != 0)
                {
                    places[Bit(mask)] |= 1 << index;
                    mask &= mask - 1;
                }
            }
            List<int> pool = [];
            for (int value = 1; value <= _layout.Size; value++)
            {
                int count = Count(places[value]);
                if (count >= 2 && count <= size)
                {
                    pool.Add(value);
                }
            }
            bool changed = ForEachCombination(
                pool,
                size,
                chosen =>
                {
                    int cells = 0;
                    int values = 0;
                    foreach (int value in chosen)
                    {
                        cells |= places[value];
                        values |= 1 << value;
                    }
                    if (Count(cells) != size)
                    {
                        return false;
                    }
                    bool removed = false;
                    for (; cells != 0; cells &= cells - 1)
                    {
                        removed |= Remove(unit[Bit(cells)], ~values);
                    }
                    return removed;
                }
            );
            if (changed)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// X-Wing (<paramref name="size"/> 2) and Swordfish (3): a value's candidates in
    /// <paramref name="size"/> rows lie in only <paramref name="size"/> columns, so the value goes
    /// from those columns' other cells; and the same with rows and columns swapped.
    /// </summary>
    private bool Fish(int size)
    {
        int lines = _layout.Size;
        int[] spots = new int[lines];
        for (int value = 1; value <= lines; value++)
        {
            int bit = 1 << value;
            for (int across = 0; across < 2; across++)
            {
                bool byRow = across == 0;
                List<int> pool = [];
                for (int line = 0; line < lines; line++)
                {
                    spots[line] = 0;
                    for (int spot = 0; spot < lines; spot++)
                    {
                        if ((_candidates[CellAt(byRow, line, spot)] & bit) != 0)
                        {
                            spots[line] |= 1 << spot;
                        }
                    }
                    int count = Count(spots[line]);
                    if (count >= 2 && count <= size)
                    {
                        pool.Add(line);
                    }
                }
                bool changed = ForEachCombination(
                    pool,
                    size,
                    chosen =>
                    {
                        int union = 0;
                        foreach (int line in chosen)
                        {
                            union |= spots[line];
                        }
                        if (Count(union) != size)
                        {
                            return false;
                        }
                        bool removed = false;
                        for (int line = 0; line < lines; line++)
                        {
                            if (Array.IndexOf(chosen, line) >= 0)
                            {
                                continue;
                            }
                            for (int spot = union; spot != 0; spot &= spot - 1)
                            {
                                removed |= Remove(CellAt(byRow, line, Bit(spot)), bit);
                            }
                        }
                        return removed;
                    }
                );
                if (changed)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private int CellAt(bool byRow, int line, int spot)
    {
        return byRow ? line * _layout.Size + spot : spot * _layout.Size + line;
    }

    private bool XYWing()
    {
        for (int pivot = 0; pivot < _candidates.Length; pivot++)
        {
            int pivotMask = _candidates[pivot];
            if (Count(pivotMask) != 2)
            {
                continue;
            }
            foreach (int first in _layout.Peers[pivot])
            {
                int firstMask = _candidates[first];
                int shared = firstMask & pivotMask;
                if (Count(firstMask) != 2 || Count(shared) != 1)
                {
                    continue;
                }
                int eliminated = firstMask & ~shared;
                int secondMask = (pivotMask & ~shared) | eliminated;
                foreach (int second in _layout.Peers[pivot])
                {
                    if (_candidates[second] != secondMask)
                    {
                        continue;
                    }
                    bool removed = false;
                    foreach (int cell in _layout.Peers[first])
                    {
                        if (cell != second && _layout.ArePeers(cell, second))
                        {
                            removed |= Remove(cell, eliminated);
                        }
                    }
                    if (removed)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Calls <paramref name="action"/> with each combination of <paramref name="size"/> items of
    /// <paramref name="pool"/>, in order, until it returns true; true if it did.
    /// </summary>
    private static bool ForEachCombination(List<int> pool, int size, Func<int[], bool> action)
    {
        int[] chosen = new int[size];
        return Combine(pool, chosen, 0, 0, action);
    }

    private static bool Combine(
        List<int> pool,
        int[] chosen,
        int depth,
        int start,
        Func<int[], bool> action
    )
    {
        if (depth == chosen.Length)
        {
            return action(chosen);
        }
        for (int index = start; index <= pool.Count - (chosen.Length - depth); index++)
        {
            chosen[depth] = pool[index];
            if (Combine(pool, chosen, depth + 1, index + 1, action))
            {
                return true;
            }
        }
        return false;
    }
}
