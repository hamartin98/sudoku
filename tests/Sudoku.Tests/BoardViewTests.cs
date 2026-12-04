namespace Sudoku.Tests;

public class BoardViewTests
{
    private const float Tolerance = 0.001f;

    private static BoardView NewView(float side = 900f)
    {
        var view = new BoardView();
        view.Resize(side);
        return view;
    }

    [Fact]
    public void NewView_IsNotZoomed()
    {
        BoardView view = NewView();

        Assert.Equal(BoardView.MinZoom, view.Zoom);
        Assert.False(view.IsZoomed);
        Assert.Equal(0f, view.OffsetX);
        Assert.Equal(0f, view.OffsetY);
        Assert.Equal(100f, view.CellSize(9), Tolerance);
    }

    [Fact]
    public void ZoomAt_KeepsPointUnderCursor()
    {
        BoardView view = NewView();

        view.ZoomAt(2f, 300f, 450f);

        Assert.True(view.IsZoomed);
        Assert.Equal(2f, view.Zoom, Tolerance);
        Assert.Equal(300f, view.OffsetX, Tolerance);
        Assert.Equal(450f, view.OffsetY, Tolerance);
        Assert.Equal(200f, view.CellSize(9), Tolerance);
    }

    [Fact]
    public void ZoomAt_ClampsZoomToLimits()
    {
        BoardView view = NewView();

        view.ZoomAt(100f, 0f, 0f);
        Assert.Equal(BoardView.MaxZoom, view.Zoom);

        view.ZoomAt(0.001f, 0f, 0f);
        Assert.Equal(BoardView.MinZoom, view.Zoom);
        Assert.Equal(0f, view.OffsetX);
        Assert.Equal(0f, view.OffsetY);
    }

    [Fact]
    public void ZoomAt_KeepsBoardCoveringControl()
    {
        BoardView view = NewView();

        view.ZoomAt(2f, 900f, 900f);
        view.ZoomAt(0.75f, 0f, 0f);

        // At 1.5× the offset may not exceed half the side.
        Assert.Equal(1.5f, view.Zoom, Tolerance);
        Assert.Equal(450f, view.OffsetX, Tolerance);
        Assert.Equal(450f, view.OffsetY, Tolerance);
    }

    [Fact]
    public void Pan_MovesBoardWithinBounds()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 450f, 450f);

        view.Pan(-100f, 50f);
        Assert.Equal(550f, view.OffsetX, Tolerance);
        Assert.Equal(400f, view.OffsetY, Tolerance);

        view.Pan(-10000f, 10000f);
        Assert.Equal(900f, view.OffsetX, Tolerance);
        Assert.Equal(0f, view.OffsetY, Tolerance);
    }

    [Fact]
    public void Pan_WhenNotZoomed_DoesNothing()
    {
        BoardView view = NewView();

        view.Pan(100f, -100f);

        Assert.Equal(0f, view.OffsetX);
        Assert.Equal(0f, view.OffsetY);
    }

    [Fact]
    public void Reset_RestoresWholeBoard()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 600f, 600f);

        view.Reset();

        Assert.False(view.IsZoomed);
        Assert.Equal(0f, view.OffsetX);
        Assert.Equal(0f, view.OffsetY);
    }

    [Fact]
    public void Resize_ScalesOffset()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 300f, 600f);

        view.Resize(450f);

        Assert.Equal(450f, view.Side);
        Assert.Equal(150f, view.OffsetX, Tolerance);
        Assert.Equal(300f, view.OffsetY, Tolerance);
    }

    [Fact]
    public void Resize_ClampsNegativeSide()
    {
        BoardView view = NewView();

        view.Resize(-5f);

        Assert.Equal(0f, view.Side);
        Assert.Equal(-1, view.CellAt(0f, 0f, 9));
    }

    [Fact]
    public void CellAt_MapsPointsToCells()
    {
        BoardView view = NewView();

        Assert.Equal(0, view.CellAt(0f, 0f, 9));
        Assert.Equal(9 + 2, view.CellAt(250f, 150f, 9));
        Assert.Equal(80, view.CellAt(899.99f, 899.99f, 9));
    }

    [Fact]
    public void CellAt_UsesZoomAndOffset()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 900f, 900f);

        // The bottom-right quarter of the board fills the control.
        Assert.Equal(4 * 9 + 4, view.CellAt(10f, 10f, 9));
        Assert.Equal(80, view.CellAt(899f, 899f, 9));
    }

    [Theory]
    [InlineData(-1f, 10f)]
    [InlineData(10f, -1f)]
    [InlineData(900f, 10f)]
    [InlineData(10f, 900f)]
    public void CellAt_OutsideControl_ReturnsMinusOne(float x, float y)
    {
        BoardView view = NewView();

        Assert.Equal(-1, view.CellAt(x, y, 9));
    }

    [Fact]
    public void Reveal_PansJustEnoughToShowCell()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 0f, 0f);

        // Cells are 200 px; cell (6, 5) spans 1000-1200 down and 1200-1400 across.
        view.Reveal(5, 6, 9);
        Assert.Equal(500f, view.OffsetX, Tolerance);
        Assert.Equal(300f, view.OffsetY, Tolerance);

        view.Reveal(0, 1, 9);
        Assert.Equal(200f, view.OffsetX, Tolerance);
        Assert.Equal(0f, view.OffsetY, Tolerance);
    }

    [Fact]
    public void Reveal_VisibleCell_DoesNotPan()
    {
        BoardView view = NewView();
        view.ZoomAt(2f, 450f, 450f);

        view.Reveal(4, 4, 9);

        Assert.Equal(450f, view.OffsetX, Tolerance);
        Assert.Equal(450f, view.OffsetY, Tolerance);
    }
}
