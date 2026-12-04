using System;
using Godot;

namespace Sudoku;

/// <summary>
/// Root of the game scene: builds the UI in code and routes input to the <see cref="SudokuGame"/>.
/// </summary>
public partial class Main : Control
{
    private const int OuterMargin = 16;
    private const int ControlGap = 6;

    private const string HelpText =
        "Tap a cell, then a number. Keys: {0}, arrows, Backspace, N notes, H hint, Ctrl+Z undo.";

    /// <summary>
    /// Layouts offered in the size picker, in its item order.
    /// </summary>
    private static readonly SudokuLayout[] Layouts = { SudokuLayout.Classic, SudokuLayout.Large };

    private readonly SudokuGame _game = new();
    private readonly Random _random = new();
    private Button[] _digitButtons = Array.Empty<Button>();

    private SudokuBoard _board;
    private OptionButton _difficulty;
    private OptionButton _size;
    private GridContainer _pad;
    private Button _notesButton;
    private Button[] _actionButtons = Array.Empty<Button>();
    private Label _timerLabel;
    private Label _statusLabel;
    private VBoxContainer _actions;

    private double _elapsed;
    private int _shownSeconds = -1;
    private bool _solved;

    public override void _Ready()
    {
        BuildUi();
        Resized += UpdateControlSizes;
        StartNewGame();
    }

    public override void _Process(double delta)
    {
        if (_solved)
        {
            return;
        }
        _elapsed += delta;
        int seconds = (int)_elapsed;
        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            _timerLabel.Text = FormatTime(seconds);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        Key code = key.Keycode;
        bool handled = true;

        if (code is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            MoveSelection(code);
        }
        else if (key.Echo)
        {
            handled = false;
        }
        else if (key.CtrlPressed && code == Key.Z)
        {
            OnUndo();
        }
        else if (ValueOfKey(key) is var value and > 0)
        {
            OnDigit(value);
        }
        else if (code is Key.Backspace or Key.Delete or Key.Key0 or Key.Kp0)
        {
            OnErase();
        }
        else if (code == Key.N)
        {
            _notesButton.ButtonPressed = !_notesButton.ButtonPressed;
        }
        else if (code == Key.H)
        {
            OnHint();
        }
        else
        {
            handled = false;
        }

        if (handled)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// The value a key enters in the current layout, or 0 if it is not one of its symbols.
    /// Digit and keypad keys are read from the keycode so they work on any keyboard layout;
    /// everything else (the letters A-F of the 16×16 grid) from the typed character.
    /// </summary>
    private int ValueOfKey(InputEventKey key)
    {
        char symbol = key.Keycode switch
        {
            >= Key.Key0 and <= Key.Key9 => (char)('0' + (key.Keycode - Key.Key0)),
            >= Key.Kp0 and <= Key.Kp9 => (char)('0' + (key.Keycode - Key.Kp0)),
            _ => (char)key.Unicode,
        };
        return _game.Layout.ValueOf(symbol);
    }

    private void StartNewGame()
    {
        var difficulty = (Difficulty)_difficulty.Selected;
        var layout = Layouts[_size.Selected];
        _game.NewGame(layout, difficulty, _random);
        if (_digitButtons.Length != layout.Size)
        {
            BuildPad();
        }
        _elapsed = 0;
        _shownSeconds = -1;
        _solved = false;
        _notesButton.ButtonPressed = false;

        int firstEmpty = Array.IndexOf(_game.Values, 0);
        _board.Select(firstEmpty >= 0 ? firstEmpty : layout.CellCount / 2);
        string keys = layout.Size == 9 ? "1-9" : "0-9, A-F";
        SetStatus(
            $"New {difficulty} {layout.Size}×{layout.Size} puzzle with {_game.GivenCount} givens. "
                + string.Format(HelpText, keys)
        );
        Refresh();
    }

    private void OnDigit(int digit)
    {
        if (_solved || _board.Selected < 0)
        {
            return;
        }
        bool changed = _notesButton.ButtonPressed
            ? _game.ToggleNote(_board.Selected, digit)
            : _game.SetValue(_board.Selected, digit);
        if (changed)
        {
            AfterMove();
        }
    }

    private void OnErase()
    {
        if (!_solved && _game.Erase(_board.Selected))
        {
            AfterMove();
        }
    }

    private void OnUndo()
    {
        if (!_solved && _game.Undo())
        {
            AfterMove();
        }
    }

    private void OnHint()
    {
        if (_solved)
        {
            return;
        }
        int cell = _game.Hint(_board.Selected, _random);
        if (cell < 0)
        {
            return;
        }
        _board.Select(cell);
        var layout = _game.Layout;
        SetStatus(
            $"Hint: row {layout.Row(cell) + 1}, column {layout.Col(cell) + 1} is "
                + $"{layout.Symbol(_game.Values[cell])}."
        );
        AfterMove();
    }

    private void AfterMove()
    {
        if (_game.IsSolved)
        {
            _solved = true;
            string hints = _game.HintsUsed switch
            {
                0 => "no hints",
                1 => "1 hint",
                var count => $"{count} hints",
            };
            SetStatus(
                $"Solved in {FormatTime((int)_elapsed)} with {hints}! Press New game to play again."
            );
        }
        Refresh();
    }

    private void MoveSelection(Key direction)
    {
        var layout = _game.Layout;
        int size = layout.Size,
            cell = Math.Max(_board.Selected, 0),
            row = layout.Row(cell),
            col = layout.Col(cell);
        switch (direction)
        {
            case Key.Up:
                row = (row + size - 1) % size;
                break;
            case Key.Down:
                row = (row + 1) % size;
                break;
            case Key.Left:
                col = (col + size - 1) % size;
                break;
            case Key.Right:
                col = (col + 1) % size;
                break;
        }
        _board.Select(row * size + col);
    }

    private void Refresh()
    {
        _board.QueueRedraw();
        for (int value = 1; value <= _digitButtons.Length; value++)
        {
            _digitButtons[value - 1].Disabled =
                _solved || _game.CountPlaced(value) >= _game.Layout.Size;
        }
    }

    private void SetStatus(string text) => _statusLabel.Text = text;

    private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    /// <summary>
    /// Sizes the square digit buttons from the window: the pad takes about 24% of its height
    /// (3 rows of 8% for 9×9, 4 rows of 6% for 16×16), so the board keeps most of the space, but
    /// the buttons stay small enough that the pad columns and the 2-button-wide action column fit
    /// across narrow windows. The action column is stretched to the pad's height.
    /// </summary>
    private void UpdateControlSizes()
    {
        int columns = _pad.Columns;
        float available = Size.X - 2 * OuterMargin - (columns + 1) * ControlGap;
        float side = Mathf.Max(44f, Mathf.Min(Size.Y * 0.24f / columns, available / (columns + 2)));
        foreach (Button button in _digitButtons)
        {
            button.CustomMinimumSize = new Vector2(side, side);
            button.AddThemeFontSizeOverride("font_size", (int)(side * 0.42f));
        }
        _actions.CustomMinimumSize = new Vector2(side * 2, 0);
        foreach (Button button in _actionButtons)
        {
            button.AddThemeConstantOverride("icon_max_width", (int)(side * 0.4f));
        }
    }

    // ---------- UI construction ----------

    private void BuildUi()
    {
        var background = new ColorRect { Color = new Color("1e2229") };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var margin = new MarginContainer();
        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", OuterMargin);
        }

        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 12);
        margin.AddChild(layout);

        // Top bar: title, timer, difficulty, new game.
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        layout.AddChild(top);

        var title = new Label { Text = "Sudoku", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 28);
        top.AddChild(title);

        _timerLabel = new Label
        {
            Text = "00:00",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _timerLabel.AddThemeFontSizeOverride("font_size", 22);
        top.AddChild(_timerLabel);

        _difficulty = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(110, 44),
        };
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            _difficulty.AddItem(difficulty.ToString(), (int)difficulty);
        }
        _difficulty.Selected = (int)Difficulty.Medium;
        top.AddChild(_difficulty);

        _size = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(80, 44),
        };
        foreach (SudokuLayout option in Layouts)
        {
            _size.AddItem($"{option.Size}×{option.Size}");
        }
        _size.Selected = 0;
        top.AddChild(_size);

        top.AddChild(MakeButton("New game", StartNewGame));

        // Board, kept square.
        var aspect = new AspectRatioContainer
        {
            Ratio = 1f,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        layout.AddChild(aspect);
        _board = new SudokuBoard { Game = _game };
        aspect.AddChild(_board);

        // Controls: number pad on the left, action column on the right, centred under the board.
        // Button sizes are set in UpdateControlSizes.
        var controls = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        controls.AddThemeConstantOverride("separation", ControlGap);
        layout.AddChild(controls);

        // Number pad: filled by BuildPad for the current layout.
        _pad = new GridContainer { Columns = 3, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _pad.AddThemeConstantOverride("h_separation", ControlGap);
        _pad.AddThemeConstantOverride("v_separation", ControlGap);
        controls.AddChild(_pad);

        // Actions, stacked beside the number pad and stretched to its height.
        _actions = new VBoxContainer();
        _actions.AddThemeConstantOverride("separation", ControlGap);
        controls.AddChild(_actions);
        _notesButton = MakeIconButton("notes", "Notes (N)", null);
        _notesButton.ToggleMode = true;
        _notesButton.AddThemeColorOverride("icon_pressed_color", new Color("ffd479"));
        _notesButton.AddThemeColorOverride("icon_hover_pressed_color", new Color("ffd479"));
        _actionButtons = new[]
        {
            MakeIconButton("undo", "Undo (Ctrl+Z)", OnUndo),
            MakeIconButton("erase", "Erase (Backspace)", OnErase),
            _notesButton,
            MakeIconButton("hint", "Hint (H)", OnHint),
        };
        foreach (Button button in _actionButtons)
        {
            button.CustomMinimumSize = new Vector2(0, 32);
            button.SizeFlagsVertical = SizeFlags.ExpandFill;
            _actions.AddChild(button);
        }

        _statusLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 48),
        };
        layout.AddChild(_statusLabel);
    }

    /// <summary>
    /// Fills the number pad with one square button per value of the current layout, in a
    /// box-sized grid: 3×3 with 1-2-3 on the top row like a phone keypad, or 4×4 for 0-F.
    /// </summary>
    private void BuildPad()
    {
        foreach (Node child in _pad.GetChildren())
        {
            _pad.RemoveChild(child);
            child.QueueFree();
        }
        var layout = _game.Layout;
        _pad.Columns = layout.BoxSize;
        _digitButtons = new Button[layout.Size];
        for (int value = 1; value <= layout.Size; value++)
        {
            int pressedValue = value;
            var button = MakeButton(layout.Symbol(value), () => OnDigit(pressedValue));
            _digitButtons[value - 1] = button;
            _pad.AddChild(button);
        }
        UpdateControlSizes();
    }

    private static Button MakeButton(string text, Action onPressed, bool expand = false)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 44),
        };
        if (expand)
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        if (onPressed != null)
        {
            button.Pressed += onPressed;
        }
        return button;
    }

    /// <summary>
    /// Makes an icon-only button from <c>res://icons/{name}.svg</c>, with the action's name and
    /// shortcut as its tooltip. The icon is scaled with the button in UpdateControlSizes.
    /// </summary>
    private static Button MakeIconButton(string name, string tooltip, Action onPressed)
    {
        var button = MakeButton("", onPressed);
        button.Icon = GD.Load<Texture2D>($"res://icons/{name}.svg");
        button.IconAlignment = HorizontalAlignment.Center;
        button.ExpandIcon = true;
        button.TooltipText = tooltip;
        return button;
    }
}
