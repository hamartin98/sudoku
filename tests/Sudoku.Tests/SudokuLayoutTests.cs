namespace Sudoku.Tests;

public class SudokuLayoutTests
{
    [Fact]
    public void Classic_Is9By9()
    {
        SudokuLayout layout = SudokuLayout.Classic;

        Assert.Equal(3, layout.BoxSize);
        Assert.Equal(9, layout.Size);
        Assert.Equal(81, layout.CellCount);
        Assert.Equal(0b11_1111_1110, layout.AllValues);
    }

    [Fact]
    public void Large_Is16By16()
    {
        SudokuLayout layout = SudokuLayout.Large;

        Assert.Equal(4, layout.BoxSize);
        Assert.Equal(16, layout.Size);
        Assert.Equal(256, layout.CellCount);
        Assert.Equal(0x1FFFE, layout.AllValues);
    }

    [Fact]
    public void ForCells_PicksLayoutByCellCount()
    {
        Assert.Same(SudokuLayout.Classic, SudokuLayout.ForCells(81));
        Assert.Same(SudokuLayout.Large, SudokuLayout.ForCells(256));
        Assert.Throws<ArgumentException>(() => SudokuLayout.ForCells(100));
    }

    [Theory]
    [InlineData(81, 20)]
    [InlineData(256, 39)]
    public void Peers_EachCellHasDistinctSymmetricPeers(int cells, int peerCount)
    {
        var layout = SudokuLayout.ForCells(cells);
        for (int cell = 0; cell < cells; cell++)
        {
            int[] peers = layout.Peers[cell];
            Assert.Equal(peerCount, peers.Length);
            Assert.Equal(peerCount, peers.Distinct().Count());
            Assert.DoesNotContain(cell, peers);
            foreach (int peer in peers)
            {
                Assert.Contains(cell, layout.Peers[peer]);
            }
        }
    }

    [Theory]
    [InlineData(81)]
    [InlineData(256)]
    public void Units_AreRowsThenColumnsThenBoxes(int cells)
    {
        var layout = SudokuLayout.ForCells(cells);
        int size = layout.Size;

        Assert.Equal(3 * size, layout.Units.Length);
        for (int index = 0; index < size; index++)
        {
            Assert.All(layout.Units[index], cell => Assert.Equal(index, layout.Row(cell)));
            Assert.All(layout.Units[size + index], cell => Assert.Equal(index, layout.Col(cell)));
            Assert.All(
                layout.Units[2 * size + index],
                cell => Assert.Equal(index, layout.Box(cell))
            );
        }
        Assert.All(layout.Units, unit => Assert.Equal(size, unit.Distinct().Count()));
    }

    [Theory]
    [InlineData(81, 0, 8, true)] // same row
    [InlineData(81, 0, 72, true)] // same column
    [InlineData(81, 0, 20, true)] // same box
    [InlineData(81, 0, 30, false)]
    [InlineData(81, 40, 80, false)]
    [InlineData(256, 0, 15, true)] // same row
    [InlineData(256, 0, 240, true)] // same column
    [InlineData(256, 0, 51, true)] // same box (row 3, column 3)
    [InlineData(256, 0, 68, false)] // row 4, column 4
    public void ArePeers_MatchesRowColumnAndBox(int cells, int first, int second, bool expected)
    {
        var layout = SudokuLayout.ForCells(cells);

        Assert.Equal(expected, layout.ArePeers(first, second));
        Assert.Equal(expected, layout.ArePeers(second, first));
    }

    [Theory]
    [InlineData(256, 0, 0, 0, 0)]
    [InlineData(256, 255, 15, 15, 15)]
    [InlineData(256, 68, 4, 4, 5)]
    [InlineData(81, 40, 4, 4, 4)]
    public void RowColAndBox_OfCell(int cells, int cell, int row, int col, int box)
    {
        var layout = SudokuLayout.ForCells(cells);

        Assert.Equal(row, layout.Row(cell));
        Assert.Equal(col, layout.Col(cell));
        Assert.Equal(box, layout.Box(cell));
    }

    [Fact]
    public void Symbols_ClassicUsesDigitsOneToNine()
    {
        SudokuLayout layout = SudokuLayout.Classic;
        for (int value = 1; value <= 9; value++)
        {
            string symbol = layout.Symbol(value);
            Assert.Equal(value.ToString(), symbol);
            Assert.Equal(value, layout.ValueOf(symbol[0]));
        }
        Assert.Equal(0, layout.ValueOf('0'));
        Assert.Equal(0, layout.ValueOf('A'));
    }

    [Fact]
    public void Symbols_LargeUsesHexDigits()
    {
        SudokuLayout layout = SudokuLayout.Large;
        const string expected = "0123456789ABCDEF";
        for (int value = 1; value <= 16; value++)
        {
            string symbol = layout.Symbol(value);
            Assert.Equal(expected[value - 1].ToString(), symbol);
            Assert.Equal(value, layout.ValueOf(symbol[0]));
        }
        Assert.Equal(11, layout.ValueOf('a'));
        Assert.Equal(16, layout.ValueOf('f'));
        Assert.Equal(0, layout.ValueOf('G'));
        Assert.Equal(0, layout.ValueOf(' '));
    }
}
