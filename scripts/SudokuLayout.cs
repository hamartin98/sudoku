using System;
using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// Shape of a grid: <see cref="BoxSize"/> × <see cref="BoxSize"/> boxes of
/// <see cref="BoxSize"/> × <see cref="BoxSize"/> cells. Cell values are 1..<see cref="Size"/>
/// (0 = empty) for every size; only the symbols shown for them differ.
/// Pure C# (no Godot types) so it can be tested outside the engine.
/// </summary>
public sealed class SudokuLayout
{
    private const string LargeSymbols = "0123456789ABCDEF";

    /// <summary>
    /// The classic 9×9 grid, using the symbols 1-9.
    /// </summary>
    public static readonly SudokuLayout Classic = new(3);

    /// <summary>
    /// A 16×16 grid, using the hexadecimal symbols 0-9 and A-F.
    /// </summary>
    public static readonly SudokuLayout Large = new(4);

    public int BoxSize { get; }

    /// <summary>
    /// Cells per row, column and box, which is also the number of distinct values.
    /// </summary>
    public int Size { get; }
    public int CellCount { get; }

    /// <summary>
    /// Bits 1..<see cref="Size"/> set: every value a cell can hold.
    /// </summary>
    public int AllValues { get; }

    /// <summary>
    /// For each cell, the other cells sharing its row, column or box.
    /// </summary>
    public int[][] Peers { get; }

    /// <summary>
    /// The cells of every row (units 0..Size-1), then every column, then every box, each in
    /// row-major order.
    /// </summary>
    public int[][] Units { get; }

    private SudokuLayout(int boxSize)
    {
        BoxSize = boxSize;
        Size = boxSize * boxSize;
        CellCount = Size * Size;
        AllValues = ((1 << Size) - 1) << 1;
        Peers = BuildPeers();
        Units = BuildUnits();
    }

    /// <summary>
    /// The layout of a grid with <paramref name="cellCount"/> cells.
    /// </summary>
    public static SudokuLayout ForCells(int cellCount)
    {
        return cellCount switch
        {
            81 => Classic,
            256 => Large,
            _ => throw new ArgumentException($"No layout has {cellCount} cells."),
        };
    }

    public int Row(int cell)
    {
        return cell / Size;
    }

    public int Col(int cell)
    {
        return cell % Size;
    }

    public int Box(int cell)
    {
        return Row(cell) / BoxSize * BoxSize + Col(cell) / BoxSize;
    }

    public bool ArePeers(int first, int second)
    {
        return Row(first) == Row(second) || Col(first) == Col(second) || Box(first) == Box(second);
    }

    /// <summary>
    /// The symbol shown for <paramref name="value"/> (1..<see cref="Size"/>).
    /// </summary>
    public string Symbol(int value)
    {
        return Size == 9 ? value.ToString() : LargeSymbols[value - 1].ToString();
    }

    /// <summary>
    /// The value a typed symbol stands for (case-insensitive), or 0 if it is not a symbol of this layout.
    /// </summary>
    public int ValueOf(char symbol)
    {
        if (Size == 9)
        {
            return symbol is >= '1' and <= '9' ? symbol - '0' : 0;
        }
        return LargeSymbols.IndexOf(char.ToUpperInvariant(symbol)) + 1;
    }

    private int[][] BuildPeers()
    {
        int[][] peers = new int[CellCount][];
        for (int cell = 0; cell < CellCount; cell++)
        {
            List<int> list = [];
            for (int other = 0; other < CellCount; other++)
            {
                if (other != cell && ArePeers(cell, other))
                {
                    list.Add(other);
                }
            }
            peers[cell] = [.. list];
        }
        return peers;
    }

    private int[][] BuildUnits()
    {
        int[][] units = new int[3 * Size][];
        for (int unit = 0; unit < units.Length; unit++)
        {
            units[unit] = new int[Size];
        }
        int[] filled = new int[3 * Size];
        for (int cell = 0; cell < CellCount; cell++)
        {
            int[] owners = [Row(cell), Size + Col(cell), 2 * Size + Box(cell)];
            foreach (int owner in owners)
            {
                units[owner][filled[owner]++] = cell;
            }
        }
        return units;
    }
}
