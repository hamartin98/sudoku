using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// The colour of each value when digits are coloured, as hex RGB, one list per theme. Pure C#;
/// <see cref="Palette"/> turns them into Godot colours.
/// </summary>
/// <remarks>
/// The colours were chosen to be told apart at a glance, not spread evenly round the colour
/// wheel: the first 9 (all a 9×9 board uses) each have a different colour name (black or white,
/// blue, cyan, green, olive or yellow, orange, brown or tan, purple, pink), and vary in lightness
/// as well as hue. The last 7, used only on 16×16, are the colours furthest from those already
/// chosen. Red is left out because it marks mistakes, and grey because notes are grey. Every
/// colour keeps readable contrast on the plain, peer and selected cell backgrounds.
/// <c>DigitColorsTests</c> checks these rules; re-run it after changing a colour.
/// </remarks>
public static class DigitColors
{
    /// <summary>
    /// Colours for the light board, darker than the white background.
    /// </summary>
    public static readonly IReadOnlyList<string> Light =
    [
        "1f242c", // black
        "2448c8", // blue
        "0098c0", // cyan
        "128232", // green
        "949000", // olive
        "d07000", // orange
        "72401c", // brown
        "9640d8", // purple
        "d8389e", // pink
        "771177", // plum
        "005566", // dark teal
        "ee00ff", // magenta
        "aa7788", // mauve
        "5577ff", // light blue
        "6600ff", // violet
        "335500", // dark olive
    ];

    /// <summary>
    /// Colours for the dark board, lighter than the dark background.
    /// </summary>
    public static readonly IReadOnlyList<string> Dark =
    [
        "f2f4f7", // white
        "4f9cff", // blue
        "30e6e6", // cyan
        "55d65a", // green
        "ffe84a", // yellow
        "ff9810", // orange
        "e0c4a8", // tan
        "c08cff", // purple
        "ff7ad0", // pink
        "ffbbff", // light pink
        "99ff00", // lime
        "77aa77", // sage
        "aaffbb", // mint
        "ccbb00", // mustard
        "aaccff", // light blue
        "00bbcc", // teal
    ];

    /// <summary>
    /// The hex colour of <paramref name="value"/> (1..16) in <paramref name="theme"/>.
    /// </summary>
    public static string Hex(ColorTheme theme, int value)
    {
        IReadOnlyList<string> colors = theme == ColorTheme.Light ? Light : Dark;
        return colors[value - 1];
    }
}
