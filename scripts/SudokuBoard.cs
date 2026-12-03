using System;
using Godot;

namespace Sudoku;

/// <summary>Draws the 9x9 grid from a <see cref="SudokuGame"/> and handles cell selection by click/tap.</summary>
public partial class SudokuBoard : Control
{
	private static readonly Color BoardBg = new("2a2f38");
	private static readonly Color PeerBg = new("343b47");
	private static readonly Color SameDigitBg = new("3d5170");
	private static readonly Color SelectedBg = new("4a6fa5");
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
		Selected = Math.Clamp(index, 0, 80);
		QueueRedraw();
		CellSelected?.Invoke(Selected);
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
			return;

		float cell = Side / 9f;
		int c = (int)(mb.Position.X / cell), r = (int)(mb.Position.Y / cell);
		if (r is >= 0 and < 9 && c is >= 0 and < 9)
		{
			Select(r * 9 + c);
			AcceptEvent();
		}
	}

	private float Side => Mathf.Min(Size.X, Size.Y);

	public override void _Draw()
	{
		if (Game == null)
			return;

		float side = Side, cs = side / 9f;
		Font font = ThemeDB.FallbackFont;
		int digitSize = Mathf.Max(8, (int)(cs * 0.62f));
		int noteSize = Mathf.Max(6, (int)(cs * 0.26f));
		int selectedValue = Selected >= 0 ? Game.Values[Selected] : 0;

		DrawRect(new Rect2(0, 0, side, side), BoardBg);

		for (int i = 0; i < 81; i++)
		{
			int r = i / 9, c = i % 9;
			var rect = new Rect2(c * cs, r * cs, cs, cs);
			int v = Game.Values[i];
			bool conflict = Game.IsConflict(i);

			Color? bg = null;
			if (Selected >= 0 && SudokuGame.ArePeers(Selected, i))
				bg = PeerBg;
			if (selectedValue != 0 && v == selectedValue)
				bg = SameDigitBg;
			if (conflict && !Game.Given[i])
				bg = ConflictBg;
			if (i == Selected)
				bg = SelectedBg;
			if (bg is Color fill)
				DrawRect(rect, fill);

			if (v != 0)
			{
				Color color = conflict && !Game.Given[i] ? ConflictText
					: Game.Given[i] ? GivenText
					: Game.Hinted[i] ? HintText
					: UserText;
				DrawCentered(font, rect, v.ToString(), digitSize, color);
			}
			else if (Game.Notes[i] != 0)
			{
				float sub = cs / 3f;
				for (int d = 1; d <= 9; d++)
				{
					if ((Game.Notes[i] & (1 << d)) == 0)
						continue;
					var subRect = new Rect2(rect.Position.X + (d - 1) % 3 * sub, rect.Position.Y + (d - 1) / 3 * sub, sub, sub);
					DrawCentered(font, subRect, d.ToString(), noteSize, d == selectedValue ? NoteHighlight : NoteText);
				}
			}
		}

		// Thin lines first, then the thick 3x3 box borders on top.
		for (int k = 1; k < 9; k++)
		{
			if (k % 3 == 0)
				continue;
			DrawLine(new Vector2(k * cs, 0), new Vector2(k * cs, side), ThinLine, 1f);
			DrawLine(new Vector2(0, k * cs), new Vector2(side, k * cs), ThinLine, 1f);
		}
		for (int k = 0; k <= 9; k += 3)
		{
			float p = Mathf.Clamp(k * cs, 1.5f, side - 1.5f);
			DrawLine(new Vector2(p, 0), new Vector2(p, side), ThickLine, 3f);
			DrawLine(new Vector2(0, p), new Vector2(side, p), ThickLine, 3f);
		}
	}

	private void DrawCentered(Font font, Rect2 rect, string text, int size, Color color)
	{
		float ascent = font.GetAscent(size), descent = font.GetDescent(size);
		float baseline = rect.Position.Y + (rect.Size.Y + ascent - descent) / 2f;
		DrawString(font, new Vector2(rect.Position.X, baseline), text, HorizontalAlignment.Center, rect.Size.X, size, color);
	}
}
