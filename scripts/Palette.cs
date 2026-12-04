using Godot;

namespace Sudoku;

/// <summary>
/// The colours of one <see cref="ColorTheme"/>: the app background, the board drawn by
/// <see cref="SudokuBoard"/>, and the theme of the controls (buttons, labels, pickers).
/// </summary>
public sealed class Palette
{
    public static readonly Palette Dark = new()
    {
        Background = new Color("1e2229"),
        Accent = new Color("ffd479"),
        BoardBg = new Color("1f232a"),
        PeerBg = new Color("3a4352"),
        GivenBg = new Color("33302a"),
        GivenPeerBg = new Color("4c4b4a"),
        SameDigitBg = new Color("34588f"),
        SelectedBg = new Color("5282c8"),
        ConflictBg = new Color("5a2f36"),
        ThinLine = new Color("4a5160"),
        ThickLine = new Color("c9d1dc"),
        GivenText = new Color("eef1f5"),
        UserText = new Color("7fb8ff"),
        HintText = new Color("7fd99a"),
        ConflictText = new Color("ff6b6b"),
        NoteText = new Color("9aa4b2"),
        NoteHighlight = new Color("ffd479"),
        Theme = ColorTheme.Dark,
    };

    public static readonly Palette Light = new()
    {
        Background = new Color("eef0f3"),
        Accent = new Color("c27c0e"),
        BoardBg = new Color("ffffff"),
        PeerBg = new Color("e2e7ef"),
        GivenBg = new Color("f4ead6"),
        GivenPeerBg = new Color("dcd6cc"),
        SameDigitBg = new Color("c6d9f5"),
        SelectedBg = new Color("9cbdf0"),
        ConflictBg = new Color("f8d3d3"),
        ThinLine = new Color("c3c9d2"),
        ThickLine = new Color("2b313b"),
        GivenText = new Color("1a1e24"),
        UserText = new Color("1d5cc0"),
        HintText = new Color("1c8443"),
        ConflictText = new Color("d32f2f"),
        NoteText = new Color("687180"),
        NoteHighlight = new Color("b8730a"),
        Theme = ColorTheme.Light,
        Controls = new ControlColors
        {
            Text = new Color("1f242c"),
            DisabledText = new Color("1f242c", 0.35f),
            Button = new Color("ffffff"),
            ButtonHover = new Color("f2f5f9"),
            ButtonPressed = new Color("d8e2f0"),
            ButtonDisabled = new Color("f6f7f9"),
            Border = new Color("c9ced6"),
            Popup = new Color("ffffff"),
            PopupHover = new Color("dde7f5"),
        },
    };

    /// <summary>
    /// Behind every screen.
    /// </summary>
    public Color Background { get; init; }

    /// <summary>
    /// The icon of the pressed Notes button.
    /// </summary>
    public Color Accent { get; init; }

    public Color BoardBg { get; init; }
    public Color PeerBg { get; init; }

    /// <summary>
    /// Behind a given digit: a warm tone, set apart from the cool peer and selection fills.
    /// </summary>
    public Color GivenBg { get; init; }

    /// <summary>
    /// Behind a given digit among the selected cell's peers.
    /// </summary>
    public Color GivenPeerBg { get; init; }
    public Color SameDigitBg { get; init; }
    public Color SelectedBg { get; init; }
    public Color ConflictBg { get; init; }
    public Color ThinLine { get; init; }
    public Color ThickLine { get; init; }
    public Color GivenText { get; init; }
    public Color UserText { get; init; }
    public Color HintText { get; init; }
    public Color ConflictText { get; init; }
    public Color NoteText { get; init; }
    public Color NoteHighlight { get; init; }

    /// <summary>
    /// The theme these colours are for; picks the <see cref="DigitColors"/> list.
    /// </summary>
    public ColorTheme Theme { get; init; }

    /// <summary>
    /// Colours for the controls, or null to keep Godot's default (dark) control theme.
    /// </summary>
    public ControlColors Controls { get; init; }

    /// <summary>
    /// The colour of <paramref name="symbol"/> when digits are coloured.
    /// </summary>
    public Color Digit(char symbol)
    {
        return new Color(DigitColors.Hex(Theme, symbol));
    }

    public static Palette For(ColorTheme theme)
    {
        return theme == ColorTheme.Light ? Light : Dark;
    }

    /// <summary>
    /// The control theme to set on the root control, or null for Godot's default theme.
    /// </summary>
    public Theme BuildTheme()
    {
        if (Controls is null)
        {
            return null;
        }
        ControlColors colors = Controls;
        var theme = new Theme();

        string[] buttonTypes = ["Button", "OptionButton"];
        foreach (string type in buttonTypes)
        {
            theme.SetStylebox("normal", type, MakeBox(colors.Button, colors.Border));
            theme.SetStylebox("hover", type, MakeBox(colors.ButtonHover, colors.Border));
            theme.SetStylebox("pressed", type, MakeBox(colors.ButtonPressed, colors.Border));
            theme.SetStylebox("hover_pressed", type, MakeBox(colors.ButtonPressed, colors.Border));
            theme.SetStylebox("disabled", type, MakeBox(colors.ButtonDisabled, colors.Border));
        }
        theme.SetConstant("modulate_arrow", "OptionButton", 1);
        // CheckButton would otherwise inherit the Button boxes and look pressed when on. One
        // tinted card in every state keeps the default (pale) switch icon visible.
        string[] checkStates = ["normal", "hover", "pressed", "hover_pressed", "disabled"];
        foreach (string state in checkStates)
        {
            theme.SetStylebox(state, "CheckButton", MakeBox(colors.ButtonPressed, colors.Border));
        }

        string[] textTypes = ["Button", "OptionButton", "CheckButton"];
        string[] textStates = ["", "_hover", "_pressed", "_hover_pressed", "_focus"];
        foreach (string type in textTypes)
        {
            foreach (string state in textStates)
            {
                theme.SetColor($"font{state}_color", type, colors.Text);
            }
            theme.SetColor("font_disabled_color", type, colors.DisabledText);
        }
        string[] iconStates = ["normal", "hover", "pressed", "hover_pressed", "focus"];
        foreach (string state in iconStates)
        {
            theme.SetColor($"icon_{state}_color", "Button", colors.Text);
        }
        theme.SetColor("icon_disabled_color", "Button", colors.DisabledText);

        theme.SetColor("font_color", "Label", colors.Text);

        theme.SetStylebox("panel", "PopupMenu", MakeBox(colors.Popup, colors.Border));
        theme.SetStylebox("hover", "PopupMenu", MakeBox(colors.PopupHover, colors.PopupHover));
        theme.SetColor("font_color", "PopupMenu", colors.Text);
        theme.SetColor("font_hover_color", "PopupMenu", colors.Text);
        theme.SetColor("font_disabled_color", "PopupMenu", colors.DisabledText);

        theme.SetStylebox("panel", "TooltipPanel", MakeBox(colors.Popup, colors.Border));
        theme.SetColor("font_color", "TooltipLabel", colors.Text);
        return theme;
    }

    private static StyleBoxFlat MakeBox(Color fill, Color border)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.SetContentMarginAll(6);
        return box;
    }
}

/// <summary>
/// The colours a <see cref="Palette"/> gives the controls.
/// </summary>
public sealed class ControlColors
{
    public Color Text { get; init; }
    public Color DisabledText { get; init; }
    public Color Button { get; init; }
    public Color ButtonHover { get; init; }
    public Color ButtonPressed { get; init; }
    public Color ButtonDisabled { get; init; }
    public Color Border { get; init; }
    public Color Popup { get; init; }
    public Color PopupHover { get; init; }
}
