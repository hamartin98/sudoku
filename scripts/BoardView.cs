using System;

namespace Sudoku;

/// <summary>
/// Zoom and pan of the board, in the board control's pixels. The board is drawn
/// <see cref="Zoom"/> times larger than the control's <see cref="Side"/>, and
/// (<see cref="OffsetX"/>, <see cref="OffsetY"/>) is the point of that enlarged board shown at the
/// control's top-left corner. The offset is kept so the board always covers the control.
/// </summary>
public sealed class BoardView
{
    public const float MinZoom = 1f;
    public const float MaxZoom = 3f;

    public float Side { get; private set; }
    public float Zoom { get; private set; } = MinZoom;
    public float OffsetX { get; private set; }
    public float OffsetY { get; private set; }

    public bool IsZoomed => Zoom > MinZoom;

    /// <summary>
    /// Sets the control's side length, scaling the offset so the same part of the board stays in
    /// view.
    /// </summary>
    public void Resize(float side)
    {
        side = Math.Max(0f, side);
        if (Side > 0f)
        {
            float scale = side / Side;
            OffsetX *= scale;
            OffsetY *= scale;
        }
        Side = side;
        ClampOffset();
    }

    /// <summary>
    /// The side of one cell on screen for a grid of <paramref name="size"/> × <paramref name="size"/>.
    /// </summary>
    public float CellSize(int size)
    {
        return Side * Zoom / size;
    }

    /// <summary>
    /// Multiplies the zoom by <paramref name="factor"/> (kept within <see cref="MinZoom"/> and
    /// <see cref="MaxZoom"/>), keeping the board point under (<paramref name="x"/>,
    /// <paramref name="y"/>) in place where the bounds allow it.
    /// </summary>
    public void ZoomAt(float factor, float x, float y)
    {
        float zoom = Math.Clamp(Zoom * factor, MinZoom, MaxZoom);
        float boardX = (OffsetX + x) / Zoom,
            boardY = (OffsetY + y) / Zoom;
        Zoom = zoom;
        OffsetX = boardX * zoom - x;
        OffsetY = boardY * zoom - y;
        ClampOffset();
    }

    /// <summary>
    /// Moves the board by (<paramref name="deltaX"/>, <paramref name="deltaY"/>) on screen, as when
    /// dragging it.
    /// </summary>
    public void Pan(float deltaX, float deltaY)
    {
        OffsetX -= deltaX;
        OffsetY -= deltaY;
        ClampOffset();
    }

    public void Reset()
    {
        Zoom = MinZoom;
        OffsetX = 0f;
        OffsetY = 0f;
    }

    /// <summary>
    /// The cell under the control point (<paramref name="x"/>, <paramref name="y"/>), or -1 if
    /// the point is outside the control.
    /// </summary>
    public int CellAt(float x, float y, int size)
    {
        if (x < 0f || y < 0f || x >= Side || y >= Side)
        {
            return -1;
        }
        float cellSize = CellSize(size);
        int col = Math.Min(size - 1, (int)((OffsetX + x) / cellSize)),
            row = Math.Min(size - 1, (int)((OffsetY + y) / cellSize));
        return row * size + col;
    }

    /// <summary>
    /// Pans by the least amount that shows the whole cell at <paramref name="row"/>,
    /// <paramref name="col"/>.
    /// </summary>
    public void Reveal(int row, int col, int size)
    {
        float cellSize = CellSize(size);
        OffsetX = Math.Max((col + 1) * cellSize - Side, Math.Min(OffsetX, col * cellSize));
        OffsetY = Math.Max((row + 1) * cellSize - Side, Math.Min(OffsetY, row * cellSize));
        ClampOffset();
    }

    private void ClampOffset()
    {
        float max = Side * (Zoom - 1f);
        OffsetX = Math.Clamp(OffsetX, 0f, max);
        OffsetY = Math.Clamp(OffsetY, 0f, max);
    }
}
