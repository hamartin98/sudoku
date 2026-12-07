using System;
using System.Threading.Tasks;
using Godot;

namespace Sudoku;

/// <summary>
/// Root of the game scene: builds the UI in code and routes input to the <see cref="SudokuGame"/>.
/// </summary>
public partial class Main : Control
{
    private const int OuterMargin = 16;
    private const int ControlGap = 6;
    private const float KeyZoomStep = 1.5f;

    /// <summary>
    /// How long a number pad button must be held to enter its number even in notes mode.
    /// </summary>
    private const double LongPressSeconds = 0.5;

    /// <summary>
    /// How long the phone vibrates when a long press enters a number, in milliseconds.
    /// </summary>
    private const int LongPressVibrationMs = 40;

    /// <summary>
    /// Where the game in progress is kept between runs (see SaveProgress).
    /// </summary>
    private const string SavePath = "user://savegame.json";

    /// <summary>
    /// Where the player's settings are kept (see SaveSettings).
    /// </summary>
    private const string SettingsPath = "user://settings.json";

    /// <summary>
    /// Layouts offered in the size picker, in its item order.
    /// </summary>
    private static readonly SudokuLayout[] Layouts = [SudokuLayout.Classic, SudokuLayout.Large];

    private readonly SudokuGame _game = new();
    private readonly Random _random = new();
    private GameSettings _settings = new();
    private Button[] _digitButtons = [];

    /// <summary>
    /// The small count in the corner of each number pad button: how many of that value are
    /// still to be placed.
    /// </summary>
    private Label[] _remainingLabels = [];

    /// <summary>
    /// Fires when a number pad button has been held for LongPressSeconds (see StartLongPress).
    /// </summary>
    private Timer _longPressTimer;
    private int _longPressValue;

    /// <summary>
    /// Whether the current press of a number pad button was a long press that already entered
    /// its number, so releasing the button does nothing.
    /// </summary>
    private bool _longPressDone;

    private SudokuBoard _board;
    private OptionButton _difficulty;
    private OptionButton _size;
    private GridContainer _pad;
    private Button _notesButton;
    private Button[] _actionButtons = [];
    private Label _timerLabel;
    private Button _pauseButton;
    private Texture2D _pauseIcon;
    private Texture2D _playIcon;

    /// <summary>
    /// Covers the board while the game is paused, so it can't be studied with the clock stopped;
    /// pressing it resumes the game.
    /// </summary>
    private Button _pausedOverlay;
    private Label _statusLabel;
    private Button _continueButton;
    private Button _startButton;
    private bool _generating;
    private VBoxContainer _actions;
    private MarginContainer _margin;
    private ColorRect _background;

    // Screens: children of _margin, one visible at a time (see ShowScreen).
    private Control _menuScreen;
    private Control _newGameScreen;
    private Control _settingsScreen;
    private Control _gameScreen;

    /// <summary>
    /// The screen the settings screen goes back to: the main menu or the game it was opened from.
    /// </summary>
    private Control _settingsReturnScreen;
    private Button _settingsBackButton;

    private double _elapsed;
    private int _shownSeconds = -1;
    private bool _solved;

    /// <summary>
    /// Whether the player has paused the game: the clock stops, the board is covered and no
    /// moves can be made until it is resumed (see SetPaused).
    /// </summary>
    private bool _paused;

    /// <summary>
    /// Whether moves can be made: the game is neither solved nor paused.
    /// </summary>
    private bool CanPlay => !_solved && !_paused;

    /// <summary>
    /// True once a game has been started or continued in this run, so there is one to save.
    /// </summary>
    private bool _hasGame;

    public override void _Ready()
    {
        LoadSettings();
        BuildUi();
        Resized += OnResized;
        // The Android back button steps back through the screens (see GoBack) instead of
        // quitting the app straight away.
        GetTree().QuitOnGoBack = false;
        ShowScreen(_menuScreen);
    }

    /// <summary>
    /// Saves the game when the window is closed or, on mobile, when the app goes to the
    /// background (it may be killed there without a close notification); going to the
    /// background also pauses a game in progress. The Android back
    /// button goes back one screen, and quits from the main menu.
    /// </summary>
    public override void _Notification(int what)
    {
        if (what is (int)NotificationWMCloseRequest or (int)NotificationApplicationPaused)
        {
            SaveProgress();
            // Coming back to the app shows the game paused, so the player finds the board
            // covered and the clock stopped instead of losing track of the game.
            if (
                what == NotificationApplicationPaused
                && _gameScreen.Visible
                && !_solved
                && !_paused
            )
            {
                SetPaused(true);
            }
        }
        else if (what == NotificationWMGoBackRequest && !GoBack())
        {
            SaveProgress();
            GetTree().Quit();
        }
    }

    /// <summary>
    /// Returns from the game or the new game screen to the main menu, and from the settings
    /// screen to where it was opened from (Escape, Android back). Returns false, doing nothing,
    /// if the main menu is already shown.
    /// </summary>
    private bool GoBack()
    {
        if (_menuScreen.Visible)
        {
            return false;
        }
        ShowScreen(_settingsScreen.Visible ? _settingsReturnScreen : _menuScreen);
        return true;
    }

    /// <summary>
    /// Shows the settings screen, whose back button then returns to <paramref name="from"/>.
    /// </summary>
    private void OpenSettings(Control from)
    {
        _settingsReturnScreen = from;
        _settingsBackButton.Text = from == _gameScreen ? "Back to game" : "Back to menu";
        ShowScreen(_settingsScreen);
    }

    public override void _Process(double delta)
    {
        if (!CanPlay || !_gameScreen.Visible)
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
        if (!_gameScreen.Visible)
        {
            if (code == Key.Escape && GoBack())
            {
                GetViewport().SetInputAsHandled();
            }
            return;
        }

        bool handled = true;

        if (code == Key.Escape)
        {
            GoBack();
        }
        else if (code == Key.P && !key.Echo)
        {
            OnPauseToggled();
        }
        else if (_paused)
        {
            // Nothing else works until the game is resumed.
            handled = false;
        }
        else if (code is Key.Up or Key.Down or Key.Left or Key.Right)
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
        else if (code is Key.Plus or Key.Equal or Key.KpAdd || key.Unicode == '+')
        {
            _board.ZoomBy(KeyZoomStep);
        }
        else if (code is Key.Minus or Key.KpSubtract || key.Unicode == '-')
        {
            _board.ZoomBy(1f / KeyZoomStep);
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
        else if (code == Key.C)
        {
            OnCheck();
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

    /// <summary>
    /// Generates a puzzle on a worker thread (hard 16×16 puzzles can take a few seconds), with
    /// the Start button showing that it is busy, then enters the game unless the player has left
    /// the new game screen meanwhile.
    /// </summary>
    private async void StartNewGame()
    {
        if (_generating)
        {
            return;
        }
        var difficulty = (Difficulty)_difficulty.Selected;
        SudokuLayout layout = Layouts[_size.Selected];
        var random = new Random(_random.Next());
        _generating = true;
        _startButton.Disabled = true;
        _startButton.Text = "Generating…";
        (int[] puzzle, int[] solution) = await Task.Run(() =>
            SudokuGenerator.Generate(layout, difficulty, random)
        );
        _generating = false;
        _startButton.Disabled = false;
        _startButton.Text = "Start";
        if (!_newGameScreen.Visible)
        {
            return;
        }
        _game.Load(puzzle, solution, difficulty);
        EnterGame(
            0,
            $"New {difficulty} {layout.Size}×{layout.Size} puzzle with {_game.GivenCount} givens."
        );
    }

    /// <summary>
    /// Continues the game saved in <see cref="SavePath"/>. If the file is missing or unreadable
    /// it is deleted and Continue is disabled.
    /// </summary>
    private void ContinueGame()
    {
        string json = FileAccess.FileExists(SavePath) ? FileAccess.GetFileAsString(SavePath) : "";
        var save = SavedGame.FromJson(json);
        if (save is null || !_game.Restore(save))
        {
            DeleteSave();
            return;
        }
        SudokuLayout layout = _game.Layout;
        EnterGame(
            save.Elapsed,
            $"Continuing a {_game.Difficulty} {layout.Size}×{layout.Size} puzzle."
        );
    }

    /// <summary>
    /// Shows the game screen for the game just loaded into <see cref="_game"/>, with the clock
    /// at <paramref name="elapsed"/> seconds, the zoom reset and the first empty cell selected.
    /// </summary>
    private void EnterGame(double elapsed, string status)
    {
        SudokuLayout layout = _game.Layout;
        if (_digitButtons.Length != layout.Size)
        {
            BuildPad();
        }
        _hasGame = true;
        _elapsed = elapsed;
        _shownSeconds = -1;
        _solved = false;
        SetPaused(false);
        _notesButton.ButtonPressed = false;

        _board.ResetZoom();
        int firstEmpty = Array.IndexOf(_game.Values, 0);
        _board.Select(firstEmpty >= 0 ? firstEmpty : layout.CellCount / 2);
        SetStatus(status);
        ShowScreen(_gameScreen);
        AfterMove();
    }

    /// <summary>
    /// Writes the current game to <see cref="SavePath"/>, or deletes the save once the game is
    /// solved, so Continue only offers an unfinished game.
    /// </summary>
    private void SaveProgress()
    {
        if (!_hasGame)
        {
            return;
        }
        if (_solved)
        {
            DeleteSave();
            return;
        }
        using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushWarning($"Could not save the game: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(_game.Save(_elapsed).ToJson());
        _continueButton.Disabled = false;
    }

    /// <summary>
    /// Reads <see cref="SettingsPath"/>; the defaults if it is missing or unreadable.
    /// </summary>
    private void LoadSettings()
    {
        string json = FileAccess.FileExists(SettingsPath)
            ? FileAccess.GetFileAsString(SettingsPath)
            : "";
        _settings = GameSettings.FromJson(json);
    }

    private void SaveSettings()
    {
        using var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushWarning($"Could not save the settings: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(_settings.ToJson());
    }

    private void OnAutoCheckToggled(bool on)
    {
        _settings.AutoCheck = on;
        _board.AutoCheck = on;
        SaveSettings();
        _board.QueueRedraw();
    }

    private void OnColoredDigitsToggled(bool on)
    {
        _settings.ColoredDigits = on;
        _board.ColoredDigits = on;
        SaveSettings();
        ColorPad();
        _board.QueueRedraw();
    }

    private void OnThemeSelected(long index)
    {
        _settings.Theme = (ColorTheme)index;
        SaveSettings();
        ApplyTheme();
    }

    /// <summary>
    /// Colours the background, the controls and the board with the palette of the theme in the
    /// settings.
    /// </summary>
    private void ApplyTheme()
    {
        var palette = Palette.For(_settings.Theme);
        Theme = palette.BuildTheme();
        _background.Color = palette.Background;
        _notesButton.AddThemeColorOverride("icon_pressed_color", palette.Accent);
        _notesButton.AddThemeColorOverride("icon_hover_pressed_color", palette.Accent);
        var overlayStyle = new StyleBoxFlat
        {
            BgColor = palette.BoardBg,
            BorderColor = palette.ThickLine,
        };
        overlayStyle.SetBorderWidthAll(3);
        string[] overlayStates = ["normal", "hover", "pressed", "hover_pressed", "focus"];
        foreach (string state in overlayStates)
        {
            _pausedOverlay.AddThemeStyleboxOverride(state, overlayStyle);
        }
        _board.Palette = palette;
        ColorPad();
        _board.QueueRedraw();
    }

    /// <summary>
    /// Gives each number pad button the colour of its symbol on the board when coloured numbers
    /// are on (faded while the button is disabled), or the theme's text colour when they are off.
    /// </summary>
    private void ColorPad()
    {
        string[] states = ["", "_hover", "_pressed", "_hover_pressed", "_focus", "_disabled"];
        var palette = Palette.For(_settings.Theme);
        foreach (Button button in _digitButtons)
        {
            foreach (string state in states)
            {
                string name = $"font{state}_color";
                if (!_settings.ColoredDigits)
                {
                    button.RemoveThemeColorOverride(name);
                    continue;
                }
                Color color = palette.Digit(button.Text[0]);
                button.AddThemeColorOverride(
                    name,
                    state == "_disabled" ? color with { A = 0.35f } : color
                );
            }
        }
    }

    private void DeleteSave()
    {
        if (FileAccess.FileExists(SavePath))
        {
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(SavePath));
        }
        _continueButton.Disabled = true;
    }

    /// <summary>
    /// Shows one screen (menu, new game options or the game) and hides the others. The timer
    /// only runs while the game screen is shown.
    /// </summary>
    private void ShowScreen(Control screen)
    {
        if (_gameScreen.Visible && screen != _gameScreen)
        {
            SaveProgress();
        }
        _menuScreen.Visible = screen == _menuScreen;
        _newGameScreen.Visible = screen == _newGameScreen;
        _settingsScreen.Visible = screen == _settingsScreen;
        _gameScreen.Visible = screen == _gameScreen;
    }

    private void OnDigit(int digit)
    {
        if (!CanPlay || _board.Selected < 0)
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

    /// <summary>
    /// A number pad button went down: holding it for LongPressSeconds enters its number (see
    /// OnLongPress); releasing it sooner acts like a key press (see OnPadReleased).
    /// </summary>
    private void StartLongPress(int digit)
    {
        _longPressValue = digit;
        _longPressDone = false;
        _longPressTimer.Start();
    }

    /// <summary>
    /// A number pad button was held: enters its number, even in notes mode, with a short
    /// vibration on phones.
    /// </summary>
    private void OnLongPress()
    {
        _longPressDone = true;
        if (CanPlay && _board.Selected >= 0 && _game.SetValue(_board.Selected, _longPressValue))
        {
            // A short buzz on phones (needs the Android vibrate permission), so the player
            // feels that the number went in without lifting their finger.
            Input.VibrateHandheld(LongPressVibrationMs);
            AfterMove();
        }
    }

    /// <summary>
    /// A number pad button was released after a short press: enters its number or, in notes
    /// mode, toggles its note.
    /// </summary>
    private void OnPadReleased()
    {
        if (!_longPressDone)
        {
            OnDigit(_longPressValue);
        }
    }

    private void OnErase()
    {
        if (CanPlay && _game.Erase(_board.Selected))
        {
            AfterMove();
        }
    }

    private void OnUndo()
    {
        if (CanPlay && _game.Undo())
        {
            AfterMove();
        }
    }

    private void OnHint()
    {
        if (!CanPlay)
        {
            return;
        }
        int cell = _game.Hint(_board.Selected, _random);
        if (cell < 0)
        {
            return;
        }
        _board.Select(cell);
        SudokuLayout layout = _game.Layout;
        SetStatus(
            $"Hint: row {layout.Row(cell) + 1}, column {layout.Col(cell) + 1} is "
                + $"{layout.Symbol(_game.Values[cell])}."
        );
        AfterMove();
    }

    /// <summary>
    /// Fills every empty cell's notes with its candidates; one move, undone as a whole.
    /// </summary>
    private void OnFillNotes()
    {
        if (!CanPlay)
        {
            return;
        }
        if (_game.FillNotes())
        {
            SetStatus("Notes filled in. Undo to take them back.");
            AfterMove();
        }
        else
        {
            SetStatus("The notes are already complete.");
        }
    }

    /// <summary>
    /// Marks the wrong digits on the board until they are changed. Not a move: nothing is undone
    /// or saved.
    /// </summary>
    private void OnCheck()
    {
        if (!CanPlay)
        {
            return;
        }
        int mistakes = _game.Check();
        SetStatus(
            mistakes switch
            {
                0 => "No mistakes so far.",
                1 => "1 mistake marked.",
                _ => $"{mistakes} mistakes marked.",
            }
        );
        _board.QueueRedraw();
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
                $"Solved in {FormatTime((int)_elapsed)} with {hints}! Go back to the menu to play again."
            );
        }
        SaveProgress();
        Refresh();
    }

    private void MoveSelection(Key direction)
    {
        SudokuLayout layout = _game.Layout;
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
            int remaining = _game.Remaining(value);
            _digitButtons[value - 1].Disabled = !CanPlay || remaining == 0;
            // A finished value's button is disabled already; a 0 in its corner adds nothing.
            _remainingLabels[value - 1].Text = remaining > 0 ? remaining.ToString() : "";
        }
        foreach (Button button in _actionButtons)
        {
            button.Disabled = _paused;
        }
        _pauseButton.Disabled = _solved;
    }

    private void OnPauseToggled()
    {
        if (!_solved)
        {
            SetPaused(!_paused);
        }
    }

    /// <summary>
    /// Pauses or resumes the game: while paused the clock stops, the board is covered and the
    /// number pad and actions are disabled. Not saved; a game always starts or continues running.
    /// </summary>
    private void SetPaused(bool paused)
    {
        _paused = paused;
        _longPressTimer.Stop();
        _pauseButton.Icon = paused ? _playIcon : _pauseIcon;
        _pauseButton.TooltipText = paused ? "Resume (P)" : "Pause (P)";
        _pausedOverlay.Visible = paused;
        Refresh();
    }

    private void SetStatus(string text)
    {
        _statusLabel.Text = text;
    }

    private static string FormatTime(int seconds)
    {
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    /// <summary>
    /// Sizes the square digit buttons from the window: the pad takes about 24% of its height
    /// (3 rows of 8% for 9×9, 4 rows of 6% for 16×16), so the board keeps most of the space, but
    /// the buttons stay small enough that the pad columns and the 2-button-wide action column fit
    /// across narrow windows. The action column is stretched to the pad's height.
    /// </summary>
    private void UpdateControlSizes()
    {
        int columns = _pad.Columns;
        float available =
            Size.X
            - _margin.GetThemeConstant("margin_left")
            - _margin.GetThemeConstant("margin_right")
            - (columns + 1) * ControlGap;
        float side = Mathf.Max(44f, Mathf.Min(Size.Y * 0.24f / columns, available / (columns + 2)));
        foreach (Button button in _digitButtons)
        {
            button.CustomMinimumSize = new Vector2(side, side);
            button.AddThemeFontSizeOverride("font_size", (int)(side * 0.42f));
        }
        foreach (Label label in _remainingLabels)
        {
            label.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(side * 0.18f)));
            label.OffsetRight = -side * 0.08f;
            label.OffsetBottom = -side * 0.04f;
        }
        _actions.CustomMinimumSize = new Vector2(side * 2, 0);
        foreach (Button button in _actionButtons)
        {
            button.AddThemeConstantOverride("icon_max_width", (int)(side * 0.4f));
        }
    }

    /// <summary>
    /// Sets the outer margins to OuterMargin plus, on mobile, the parts of the screen covered by
    /// the status bar, a camera cutout or the navigation bar. The game runs edge to edge
    /// (immersive mode), so without this the top bar is drawn under the notification bar. The
    /// safe area is in screen pixels, so it is scaled to the stretched viewport. On desktop the
    /// safe area is the monitor's usable area, unrelated to the window, so it is ignored.
    /// </summary>
    private void ApplySafeArea()
    {
        float left = 0,
            top = 0,
            right = 0,
            bottom = 0;
        Vector2I screen = DisplayServer.WindowGetSize();
        if (OS.HasFeature("mobile") && screen.X > 0 && screen.Y > 0)
        {
            Rect2I safe = DisplayServer.GetDisplaySafeArea();
            Vector2 scale = Size / screen;
            left = Mathf.Max(0, safe.Position.X) * scale.X;
            top = Mathf.Max(0, safe.Position.Y) * scale.Y;
            right = Mathf.Max(0, screen.X - safe.End.X) * scale.X;
            bottom = Mathf.Max(0, screen.Y - safe.End.Y) * scale.Y;
        }
        _margin.AddThemeConstantOverride("margin_left", OuterMargin + (int)left);
        _margin.AddThemeConstantOverride("margin_top", OuterMargin + (int)top);
        _margin.AddThemeConstantOverride("margin_right", OuterMargin + (int)right);
        _margin.AddThemeConstantOverride("margin_bottom", OuterMargin + (int)bottom);
    }

    private void OnResized()
    {
        ApplySafeArea();
        UpdateControlSizes();
    }

    // ---------- UI construction ----------

    private void BuildUi()
    {
        // Colours are set in ApplyTheme.
        _background = new ColorRect();
        AddChild(_background);
        _background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // Margins are set in ApplySafeArea.
        _margin = new MarginContainer();
        AddChild(_margin);
        _margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ApplySafeArea();

        _menuScreen = BuildMenuScreen();
        _margin.AddChild(_menuScreen);
        _newGameScreen = BuildNewGameScreen();
        _margin.AddChild(_newGameScreen);
        _settingsScreen = BuildSettingsScreen();
        _margin.AddChild(_settingsScreen);

        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 12);
        _margin.AddChild(layout);
        _gameScreen = layout;

        // Top bar: back to the menu and the title on the left, the timer and its pause button
        // in the middle, settings on the right.
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        layout.AddChild(top);

        top.AddChild(MakeTopBarButton("back", "Back to main menu (Esc)", () => GoBack()));

        var title = new Label { Text = "Sudoku", VerticalAlignment = VerticalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 28);
        top.AddChild(title);

        top.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _timerLabel = new Label
        {
            Text = "00:00",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _timerLabel.AddThemeFontSizeOverride("font_size", 22);
        top.AddChild(_timerLabel);
        _pauseIcon = GD.Load<Texture2D>("res://icons/pause.svg");
        _playIcon = GD.Load<Texture2D>("res://icons/play.svg");
        _pauseButton = MakeTopBarButton("pause", "Pause (P)", OnPauseToggled);
        top.AddChild(_pauseButton);
        top.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        top.AddChild(MakeTopBarButton("settings", "Settings", () => OpenSettings(_gameScreen)));

        // Board, kept square.
        var aspect = new AspectRatioContainer
        {
            Ratio = 1f,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        layout.AddChild(aspect);
        _board = new SudokuBoard
        {
            Game = _game,
            AutoCheck = _settings.AutoCheck,
            ColoredDigits = _settings.ColoredDigits,
        };
        aspect.AddChild(_board);
        // Drawn over the board while paused; its colours are set in ApplyTheme.
        _pausedOverlay = MakeButton("Paused\nTap to resume", OnPauseToggled);
        _pausedOverlay.TooltipText = "Resume (P)";
        _pausedOverlay.Visible = false;
        _pausedOverlay.AddThemeFontSizeOverride("font_size", 28);
        aspect.AddChild(_pausedOverlay);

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
        _longPressTimer = new Timer { OneShot = true, WaitTime = LongPressSeconds };
        _longPressTimer.Timeout += OnLongPress;
        AddChild(_longPressTimer);

        // Actions, stacked beside the number pad and stretched to its height.
        _actions = new VBoxContainer();
        _actions.AddThemeConstantOverride("separation", ControlGap);
        controls.AddChild(_actions);
        _notesButton = MakeIconButton("notes", "Notes (N)", null);
        _notesButton.ToggleMode = true;
        _actionButtons =
        [
            MakeIconButton("undo", "Undo (Ctrl+Z)", OnUndo),
            MakeIconButton("erase", "Erase (Backspace)", OnErase),
            _notesButton,
            MakeIconButton("fillnotes", "Fill notes", OnFillNotes),
            MakeIconButton("hint", "Hint (H)", OnHint),
            MakeIconButton("check", "Check (C)", OnCheck),
        ];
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
        ApplyTheme();
    }

    /// <summary>
    /// The main menu: the title and a column of Continue, New game and Settings buttons, centred.
    /// Continue resumes the saved game and is disabled when there is none. The app version (<c>application/config/version</c>) is shown below the buttons.
    /// </summary>
    private Control BuildMenuScreen()
    {
        VBoxContainer column = MakeMenuColumn("Sudoku", 48);
        _continueButton = MakeMenuButton("Continue", ContinueGame);
        _continueButton.Disabled = !FileAccess.FileExists(SavePath);
        column.AddChild(_continueButton);
        column.AddChild(MakeMenuButton("New game", () => ShowScreen(_newGameScreen)));
        column.AddChild(MakeMenuButton("Settings", () => OpenSettings(_menuScreen)));

        string version = ProjectSettings.GetSetting("application/config/version").AsString();
        var versionLabel = new Label
        {
            Text = $"v{version}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = new Color(1, 1, 1, 0.5f),
        };
        versionLabel.AddThemeFontSizeOverride("font_size", 16);
        column.AddChild(versionLabel);
        return WrapCentered(column);
    }

    /// <summary>
    /// The new game screen: difficulty and board size pickers, a button that starts a game with
    /// them and one that returns to the main menu. The pickers keep their choice between games.
    /// </summary>
    private Control BuildNewGameScreen()
    {
        VBoxContainer column = MakeMenuColumn("New game", 36);

        var options = new GridContainer { Columns = 2 };
        options.AddThemeConstantOverride("h_separation", 16);
        options.AddThemeConstantOverride("v_separation", 12);
        column.AddChild(options);

        _difficulty = MakeMenuPicker();
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            _difficulty.AddItem(difficulty.ToString(), (int)difficulty);
        }
        _difficulty.Selected = (int)Difficulty.Medium;
        options.AddChild(MakeMenuLabel("Difficulty"));
        options.AddChild(_difficulty);

        _size = MakeMenuPicker();
        foreach (SudokuLayout option in Layouts)
        {
            _size.AddItem($"{option.Size}×{option.Size}");
        }
        _size.Selected = 0;
        options.AddChild(MakeMenuLabel("Board size"));
        options.AddChild(_size);

        _startButton = MakeMenuButton("Start", StartNewGame);
        column.AddChild(_startButton);
        column.AddChild(MakeMenuButton("Back to menu", () => ShowScreen(_menuScreen)));
        return WrapCentered(column);
    }

    /// <summary>
    /// The settings screen: a theme picker and the Coloured numbers and Auto-check toggles, saved
    /// as soon as they change, and a button that returns to the main menu.
    /// </summary>
    private Control BuildSettingsScreen()
    {
        VBoxContainer column = MakeMenuColumn("Settings", 36);

        var options = new GridContainer { Columns = 2 };
        options.AddThemeConstantOverride("h_separation", 16);
        column.AddChild(options);
        OptionButton theme = MakeMenuPicker();
        foreach (ColorTheme option in Enum.GetValues<ColorTheme>())
        {
            theme.AddItem(option.ToString(), (int)option);
        }
        theme.Selected = (int)_settings.Theme;
        theme.ItemSelected += OnThemeSelected;
        options.AddChild(MakeMenuLabel("Theme"));
        options.AddChild(theme);

        column.AddChild(
            MakeMenuToggle(
                "Coloured numbers",
                "Draw each number in its own colour. Given numbers are bold; hinted cells have "
                    + "a green dot.",
                _settings.ColoredDigits,
                OnColoredDigitsToggled
            )
        );
        column.AddChild(
            MakeMenuToggle(
                "Auto-check mistakes",
                "Show wrong digits as soon as they are entered.",
                _settings.AutoCheck,
                OnAutoCheckToggled
            )
        );

        // The text and target are set by OpenSettings.
        _settingsBackButton = MakeMenuButton(
            "Back to menu",
            () => ShowScreen(_settingsReturnScreen)
        );
        column.AddChild(_settingsBackButton);
        return WrapCentered(column);
    }

    /// <summary>
    /// A square icon button for the game screen's top bar (back, pause, settings).
    /// </summary>
    private static Button MakeTopBarButton(string icon, string tooltip, Action onPressed)
    {
        Button button = MakeIconButton(icon, tooltip, onPressed);
        button.CustomMinimumSize = new Vector2(44, 44);
        button.AddThemeConstantOverride("icon_max_width", 24);
        return button;
    }

    private static CheckButton MakeMenuToggle(
        string text,
        string tooltip,
        bool on,
        Action<bool> onToggled
    )
    {
        var toggle = new CheckButton
        {
            Text = text,
            ButtonPressed = on,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 48),
            TooltipText = tooltip,
        };
        toggle.AddThemeFontSizeOverride("font_size", 20);
        toggle.Toggled += pressed => onToggled(pressed);
        return toggle;
    }

    private static VBoxContainer MakeMenuColumn(string heading, int fontSize)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(260, 0) };
        column.AddThemeConstantOverride("separation", 16);
        var label = new Label { Text = heading, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        column.AddChild(label);
        return column;
    }

    private static CenterContainer WrapCentered(Control content)
    {
        var center = new CenterContainer();
        center.AddChild(content);
        return center;
    }

    private static Button MakeMenuButton(string text, Action onPressed)
    {
        Button button = MakeButton(text, onPressed);
        button.CustomMinimumSize = new Vector2(0, 56);
        button.AddThemeFontSizeOverride("font_size", 22);
        return button;
    }

    private static Label MakeMenuLabel(string text)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 20);
        return label;
    }

    private static OptionButton MakeMenuPicker()
    {
        var picker = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(140, 48),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        picker.AddThemeFontSizeOverride("font_size", 20);
        return picker;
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
        SudokuLayout layout = _game.Layout;
        _pad.Columns = layout.BoxSize;
        _digitButtons = new Button[layout.Size];
        _remainingLabels = new Label[layout.Size];
        for (int value = 1; value <= layout.Size; value++)
        {
            int pressedValue = value;
            Button button = MakeButton(layout.Symbol(value), OnPadReleased);
            button.ButtonDown += () => StartLongPress(pressedValue);
            button.ButtonUp += _longPressTimer.Stop;
            _digitButtons[value - 1] = button;
            _pad.AddChild(button);

            // Fills the button and sits in its bottom-right corner; margins and font size are
            // set in UpdateControlSizes.
            var remaining = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Modulate = new Color(1, 1, 1, 0.6f),
            };
            button.AddChild(remaining);
            remaining.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _remainingLabels[value - 1] = remaining;
        }
        ColorPad();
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
        if (onPressed is not null)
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
        Button button = MakeButton("", onPressed);
        button.Icon = GD.Load<Texture2D>($"res://icons/{name}.svg");
        button.IconAlignment = HorizontalAlignment.Center;
        button.ExpandIcon = true;
        button.TooltipText = tooltip;
        return button;
    }
}
