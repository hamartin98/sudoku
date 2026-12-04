using System;
using System.Collections.Generic;
using Godot;

namespace Sudoku;

/// <summary>
/// Draws the grid from a <see cref="SudokuGame"/> and handles cell selection by click/tap, and
/// zooming and panning: mouse wheel, trackpad pinch, two-finger pinch on touch screens, and
/// dragging the zoomed board. A cell is selected when a press is released without dragging.
/// </summary>
public partial class SudokuBoard : Control
{
    private static readonly Color BoardBg = new("1f232a");
    private static readonly Color PeerBg = new("3a4352");
    private static readonly Color SameDigitBg = new("34588f");
    private static readonly Color SelectedBg = new("5282c8");
    private static readonly Color ConflictBg = new("5a2f36");
    private static readonly Color ThinLine = new("4a5160");
    private static readonly Color ThickLine = new("c9d1dc");
    private static readonly Color GivenText = new("eef1f5");
    private static readonly Color UserText = new("7fb8ff");
    private static readonly Color HintText = new("7fd99a");
    private static readonly Color ConflictText = new("ff6b6b");
    private static readonly Color NoteText = new("9aa4b2");
    private static readonly Color NoteHighlight = new("ffd479");

    /// <summary>
    /// How far, in pixels, a press may move and still count as a tap that selects a cell.
    /// </summary>
    private const float TapSlop = 10f;
    private const float WheelZoomStep = 1.15f;
    private const float PanGestureSpeed = 8f;

    /// <summary>
    /// Pointer id of the left mouse button; touch points use their non-negative index.
    /// </summary>
    private const int MousePointer = -1;

    private readonly BoardView _view = new();

    /// <summary>
    /// Last position of each mouse button or finger currently pressed on the board.
    /// </summary>
    private readonly Dictionary<int, Vector2> _pointers = [];
    private Vector2 _pressPosition;
    private bool _tapCancelled;

    public SudokuGame Game { get; set; }
    public int Selected { get; private set; } = -1;

    /// <summary>
    /// Show every wrong digit as a mistake, not only those marked by the last check.
    /// </summary>
    public bool AutoCheck { get; set; }

    public event Action<int> CellSelected;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.None;
        ClipContents = true;
        CustomMinimumSize = new Vector2(270, 270);
        Resized += OnResized;
    }

    /// <summary>
    /// Selects a cell and pans the zoomed board so it is in view.
    /// </summary>
    public void Select(int index)
    {
        SudokuLayout layout = Game.Layout;
        Selected = Math.Clamp(index, 0, layout.CellCount - 1);
        _view.Reveal(layout.Row(Selected), layout.Col(Selected), layout.Size);
        QueueRedraw();
        CellSelected?.Invoke(Selected);
    }

    /// <summary>
    /// Zooms by <paramref name="factor"/> around the selected cell (the board centre if none),
    /// keeping the selected cell in view.
    /// </summary>
    public void ZoomBy(float factor)
    {
        SudokuLayout layout = Game.Layout;
        if (Selected < 0)
        {
            ZoomAt(factor, new Vector2(_view.Side, _view.Side) / 2f);
            return;
        }
        float cellSize = _view.CellSize(layout.Size);
        Vector2 center =
            new Vector2(layout.Col(Selected) + 0.5f, layout.Row(Selected) + 0.5f) * cellSize
            - new Vector2(_view.OffsetX, _view.OffsetY);
        ZoomAt(factor, center);
        _view.Reveal(layout.Row(Selected), layout.Col(Selected), layout.Size);
    }

    public void ResetZoom()
    {
        _view.Reset();
        QueueRedraw();
    }

    private void ZoomAt(float factor, Vector2 position)
    {
        _view.ZoomAt(factor, position.X, position.Y);
        QueueRedraw();
    }

    private void OnResized()
    {
        _view.Resize(Side);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation }:
                // Mouse events made up from touches: the touches themselves are handled below.
                return;
            case InputEventMouseButton
            {
                Pressed: true,
                ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown
            } wheel:
                float step =
                    wheel.ButtonIndex == MouseButton.WheelUp ? WheelZoomStep : 1f / WheelZoomStep;
                ZoomAt(step, wheel.Position);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                OnPointerButton(MousePointer, button.Pressed, button.Position);
                break;
            case InputEventMouseMotion motion:
                OnPointerMoved(MousePointer, motion.Position);
                break;
            case InputEventScreenTouch touch:
                OnPointerButton(touch.Index, touch.Pressed, touch.Position);
                break;
            case InputEventScreenDrag drag:
                OnPointerMoved(drag.Index, drag.Position);
                break;
            case InputEventMagnifyGesture magnify:
                ZoomAt(magnify.Factor, magnify.Position);
                break;
            case InputEventPanGesture pan:
                _view.Pan(-pan.Delta.X * PanGestureSpeed, -pan.Delta.Y * PanGestureSpeed);
                QueueRedraw();
                break;
            default:
                return;
        }
        AcceptEvent();
    }

    /// <summary>
    /// Tracks presses and releases. A gesture starts with the first press and ends when the last
    /// pointer is released; it selects the cell under the release point unless it was dragged
    /// or used more than one finger.
    /// </summary>
    private void OnPointerButton(int pointer, bool pressed, Vector2 position)
    {
        if (pressed)
        {
            if (_pointers.Count == 0)
            {
                _pressPosition = position;
                _tapCancelled = false;
            }
            else
            {
                _tapCancelled = true;
            }
            _pointers[pointer] = position;
            return;
        }
        if (!_pointers.Remove(pointer) || _pointers.Count > 0 || _tapCancelled)
        {
            return;
        }
        int cell = _view.CellAt(position.X, position.Y, Game.Layout.Size);
        if (cell >= 0)
        {
            Select(cell);
        }
    }

    /// <summary>
    /// One pointer drags the zoomed board once it moves past <see cref="TapSlop"/>; two pinch to
    /// zoom around their midpoint and pan with it.
    /// </summary>
    private void OnPointerMoved(int pointer, Vector2 position)
    {
        if (!_pointers.TryGetValue(pointer, out Vector2 previous))
        {
            return;
        }
        if (_pointers.Count == 1)
        {
            if (!_tapCancelled && position.DistanceTo(_pressPosition) < TapSlop)
            {
                return;
            }
            _tapCancelled = true;
            _view.Pan(position.X - previous.X, position.Y - previous.Y);
        }
        else if (_pointers.Count == 2)
        {
            Vector2 other = previous;
            foreach ((int id, Vector2 point) in _pointers)
            {
                if (id != pointer)
                {
                    other = point;
                }
            }
            float before = previous.DistanceTo(other),
                after = position.DistanceTo(other);
            Vector2 oldMiddle = (previous + other) / 2f,
                newMiddle = (position + other) / 2f;
            if (before > 0f)
            {
                _view.ZoomAt(after / before, oldMiddle.X, oldMiddle.Y);
            }
            _view.Pan(newMiddle.X - oldMiddle.X, newMiddle.Y - oldMiddle.Y);
        }
        _pointers[pointer] = position;
        QueueRedraw();
    }

    private float Side => Mathf.Min(Size.X, Size.Y);

    public override void _Draw()
    {
        if (Game is null)
        {
            return;
        }

        SudokuLayout layout = Game.Layout;
        int size = layout.Size,
            boxSize = layout.BoxSize;
        float cellSize = _view.CellSize(size),
            side = cellSize * size;
        var origin = new Vector2(-_view.OffsetX, -_view.OffsetY);
        Font font = ThemeDB.FallbackFont;
        int digitSize = Mathf.Max(8, (int)(cellSize * 0.62f));
        int noteSize = Mathf.Max(6, (int)(cellSize * 0.78f / boxSize));
        int selectedValue = Selected >= 0 ? Game.Values[Selected] : 0;

        DrawRect(new Rect2(origin, side, side), BoardBg);

        for (int cell = 0; cell < layout.CellCount; cell++)
        {
            int row = layout.Row(cell),
                col = layout.Col(cell);
            var rect = new Rect2(
                origin + new Vector2(col * cellSize, row * cellSize),
                cellSize,
                cellSize
            );
            int value = Game.Values[cell];
            bool error =
                (Game.IsConflict(cell) && !Game.Given[cell]) || Game.ShowsMistake(cell, AutoCheck);

            Color? background = null;
            if (Selected >= 0 && layout.ArePeers(Selected, cell))
            {
                background = PeerBg;
            }
            if (selectedValue != 0 && value == selectedValue)
            {
                background = SameDigitBg;
            }
            if (error)
            {
                background = ConflictBg;
            }
            if (cell == Selected)
            {
                background = SelectedBg;
            }
            if (background is Color fill)
            {
                DrawRect(rect, fill);
            }

            if (value != 0)
            {
                Color color =
                    error ? ConflictText
                    : Game.Given[cell] ? GivenText
                    : Game.Hinted[cell] ? HintText
                    : UserText;
                DrawCentered(font, rect, layout.Symbol(value), digitSize, color);
            }
            else if (Game.Notes[cell] != 0)
            {
                float noteCellSize = cellSize / boxSize;
                for (int digit = 1; digit <= size; digit++)
                {
                    if ((Game.Notes[cell] & (1 << digit)) == 0)
                    {
                        continue;
                    }
                    var noteRect = new Rect2(
                        rect.Position.X + (digit - 1) % boxSize * noteCellSize,
                        rect.Position.Y + (digit - 1) / boxSize * noteCellSize,
                        noteCellSize,
                        noteCellSize
                    );
                    DrawCentered(
                        font,
                        noteRect,
                        layout.Symbol(digit),
                        noteSize,
                        digit == selectedValue ? NoteHighlight : NoteText
                    );
                }
            }
        }

        // Thin lines first, then the thick box borders on top; the outer border is inset so it
        // is not half clipped.
        for (int line = 1; line < size; line++)
        {
            if (line % boxSize == 0)
            {
                continue;
            }
            DrawGridLine(origin, side, line * cellSize, ThinLine, 1f);
        }
        for (int line = 0; line <= size; line += boxSize)
        {
            float inset =
                line == 0 ? 1.5f
                : line == size ? -1.5f
                : 0f;
            DrawGridLine(origin, side, line * cellSize + inset, ThickLine, 3f);
        }
    }

    /// <summary>
    /// Draws a vertical and a horizontal line across the board, <paramref name="pos"/> from its
    /// top-left corner.
    /// </summary>
    private void DrawGridLine(Vector2 origin, float side, float pos, Color color, float width)
    {
        DrawLine(origin + new Vector2(pos, 0), origin + new Vector2(pos, side), color, width);
        DrawLine(origin + new Vector2(0, pos), origin + new Vector2(side, pos), color, width);
    }

    private void DrawCentered(Font font, Rect2 rect, string text, int size, Color color)
    {
        float ascent = font.GetAscent(size),
            descent = font.GetDescent(size);
        float baseline = rect.Position.Y + (rect.Size.Y + ascent - descent) / 2f;
        DrawString(
            font,
            new Vector2(rect.Position.X, baseline),
            text,
            HorizontalAlignment.Center,
            rect.Size.X,
            size,
            color
        );
    }
}
