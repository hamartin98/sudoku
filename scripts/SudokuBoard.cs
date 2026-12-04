using System;
using Godot;

namespace Sudoku;

/// <summary>
/// Draws the grid from a <see cref="SudokuGame"/> and handles cell selection by click/tap.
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

    public SudokuGame Game { get; set; }
    public int Selected { get; private set; } = -1;

    public event Action<int> CellSelected;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(270, 270);
    }

    public void Select(int index)
    {
        Selected = Math.Clamp(index, 0, Game.Layout.CellCount - 1);
        QueueRedraw();
        CellSelected?.Invoke(Selected);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (
            @event
            is not InputEventMouseButton
            {
                Pressed: true,
                ButtonIndex: MouseButton.Left
            } mouseButton
        )
        {
            return;
        }

        int size = Game.Layout.Size;
        float cellSize = Side / size;
        int col = (int)(mouseButton.Position.X / cellSize),
            row = (int)(mouseButton.Position.Y / cellSize);
        if (row >= 0 && row < size && col >= 0 && col < size)
        {
            Select(row * size + col);
            AcceptEvent();
        }
    }

    private float Side => Mathf.Min(Size.X, Size.Y);

    public override void _Draw()
    {
        if (Game == null)
        {
            return;
        }

        SudokuLayout layout = Game.Layout;
        int size = layout.Size,
            boxSize = layout.BoxSize;
        float side = Side,
            cellSize = side / size;
        Font font = ThemeDB.FallbackFont;
        int digitSize = Mathf.Max(8, (int)(cellSize * 0.62f));
        int noteSize = Mathf.Max(6, (int)(cellSize * 0.78f / boxSize));
        int selectedValue = Selected >= 0 ? Game.Values[Selected] : 0;

        DrawRect(new Rect2(0, 0, side, side), BoardBg);

        for (int cell = 0; cell < layout.CellCount; cell++)
        {
            int row = layout.Row(cell),
                col = layout.Col(cell);
            var rect = new Rect2(col * cellSize, row * cellSize, cellSize, cellSize);
            int value = Game.Values[cell];
            bool conflict = Game.IsConflict(cell);

            Color? background = null;
            if (Selected >= 0 && layout.ArePeers(Selected, cell))
            {
                background = PeerBg;
            }
            if (selectedValue != 0 && value == selectedValue)
            {
                background = SameDigitBg;
            }
            if (conflict && !Game.Given[cell])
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
                    conflict && !Game.Given[cell] ? ConflictText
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

        // Thin lines first, then the thick box borders on top.
        for (int line = 1; line < size; line++)
        {
            if (line % boxSize == 0)
            {
                continue;
            }
            DrawLine(
                new Vector2(line * cellSize, 0),
                new Vector2(line * cellSize, side),
                ThinLine,
                1f
            );
            DrawLine(
                new Vector2(0, line * cellSize),
                new Vector2(side, line * cellSize),
                ThinLine,
                1f
            );
        }
        for (int line = 0; line <= size; line += boxSize)
        {
            float pos = Mathf.Clamp(line * cellSize, 1.5f, side - 1.5f);
            DrawLine(new Vector2(pos, 0), new Vector2(pos, side), ThickLine, 3f);
            DrawLine(new Vector2(0, pos), new Vector2(side, pos), ThickLine, 3f);
        }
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
