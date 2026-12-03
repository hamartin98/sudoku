using System;
using Godot;

namespace Sudoku;

/// <summary>
/// Root of the game scene: builds the UI in code and routes input to the <see cref="SudokuGame"/>.
/// </summary>
public partial class Main : Control
{
    private const string HelpText =
        "Tap a cell, then a number. Keys: 1-9, arrows, Backspace, N notes, H hint, Ctrl+Z undo.";

    private readonly SudokuGame _game = new();
    private readonly Random _random = new();
    private readonly Button[] _digitButtons = new Button[9];

    private SudokuBoard _board;
    private OptionButton _difficulty;
    private Button _notesButton;
    private Label _timerLabel;
    private Label _statusLabel;

    private double _elapsed;
    private int _shownSeconds = -1;
    private bool _solved;

    public override void _Ready()
    {
        BuildUi();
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
        else if (code is >= Key.Key1 and <= Key.Key9)
        {
            OnDigit((int)code - (int)Key.Key0);
        }
        else if (code is >= Key.Kp1 and <= Key.Kp9)
        {
            OnDigit((int)code - (int)Key.Kp0);
        }
        else if (key.Unicode is >= '1' and <= '9')
        {
            OnDigit((int)key.Unicode - '0');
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

    private void StartNewGame()
    {
        var difficulty = (Difficulty)_difficulty.Selected;
        _game.NewGame(difficulty, _random);
        _elapsed = 0;
        _shownSeconds = -1;
        _solved = false;
        _notesButton.ButtonPressed = false;

        int firstEmpty = Array.IndexOf(_game.Values, 0);
        _board.Select(firstEmpty >= 0 ? firstEmpty : 40);
        SetStatus($"New {difficulty} puzzle with {_game.GivenCount} givens. {HelpText}");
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
        SetStatus($"Hint: row {cell / 9 + 1}, column {cell % 9 + 1} is {_game.Values[cell]}.");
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
        int cell = Math.Max(_board.Selected, 0),
            row = cell / 9,
            col = cell % 9;
        switch (direction)
        {
            case Key.Up:
                row = (row + 8) % 9;
                break;
            case Key.Down:
                row = (row + 1) % 9;
                break;
            case Key.Left:
                col = (col + 8) % 9;
                break;
            case Key.Right:
                col = (col + 1) % 9;
                break;
        }
        _board.Select(row * 9 + col);
    }

    private void Refresh()
    {
        _board.QueueRedraw();
        for (int digit = 1; digit <= 9; digit++)
        {
            _digitButtons[digit - 1].Disabled = _solved || _game.CountPlaced(digit) >= 9;
        }
    }

    private void SetStatus(string text) => _statusLabel.Text = text;

    private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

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
            margin.AddThemeConstantOverride($"margin_{side}", 16);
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

        // Number pad.
        var pad = new HBoxContainer();
        pad.AddThemeConstantOverride("separation", 6);
        layout.AddChild(pad);
        for (int digit = 1; digit <= 9; digit++)
        {
            int pressedDigit = digit;
            var button = MakeButton(digit.ToString(), () => OnDigit(pressedDigit), expand: true);
            button.CustomMinimumSize = new Vector2(0, 56);
            button.AddThemeFontSizeOverride("font_size", 26);
            _digitButtons[digit - 1] = button;
            pad.AddChild(button);
        }

        // Actions.
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 6);
        layout.AddChild(actions);
        actions.AddChild(MakeButton("Undo", OnUndo, expand: true));
        actions.AddChild(MakeButton("Erase", OnErase, expand: true));
        _notesButton = MakeButton("Notes", null, expand: true);
        _notesButton.ToggleMode = true;
        _notesButton.Toggled += isOn => _notesButton.Text = isOn ? "Notes: ON" : "Notes";
        actions.AddChild(_notesButton);
        actions.AddChild(MakeButton("Hint", OnHint, expand: true));

        _statusLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 48),
        };
        layout.AddChild(_statusLabel);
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
}
