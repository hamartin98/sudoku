using System;
using System.Collections.Generic;

namespace Sudoku;

/// <summary>
/// The colour of each symbol when digits are coloured, as hex RGB, one list per theme. Colours
/// belong to symbols, not values, so "1" has the same colour on a 9×9 and a 16×16 board (where
/// value 1 is shown as "0"). Pure C#; <see cref="Palette"/> turns them into Godot colours.
/// </summary>
/// <remarks>
/// The colours were chosen to be told apart at a glance, not spread evenly round the colour
/// wheel: the first 9 (symbols 1-9, all a 9×9 board uses) each have a different colour name (black or white,
/// blue, cyan, green, olive or yellow, orange, brown or tan, purple, pink), and vary in lightness
/// as well as hue. The last 7, for 0 and A-F on 16×16 only, are the colours furthest from those already
/// chosen. Red is left out because it marks mistakes, and grey because notes are grey. Every
/// colour keeps readable contrast on every cell background (plain, peer, given, given peer and
/// selected).
/// <c>DigitColorsTests</c> checks these rules; re-run it after changing a colour.
/// </remarks>
public static class DigitColors
{
    /// <summary>
    /// The symbols in the order of the colour lists.
    /// </summary>
    public const string Symbols = "1234567890ABCDEF";

    /// <summary>
    /// Colours for the light board, darker than the white background.
    /// </summary>
    public static readonly IReadOnlyList<string> Light =
    [
        "1f242c", // 1: black
        "2448c8", // 2: blue
        "0098c0", // 3: cyan
        "128232", // 4: green
        "949000", // 5: olive
        "d07000", // 6: orange
        "72401c", // 7: brown
        "9640d8", // 8: purple
        "d8389e", // 9: pink
        "771177", // 0: plum
        "005566", // A: dark teal
        "ee00ff", // B: magenta
        "aa7788", // C: mauve
        "5577ff", // D: light blue
        "6600ff", // E: violet
        "335500", // F: dark olive
    ];

    /// <summary>
    /// Colours for the dark board, lighter than the dark background.
    /// </summary>
    public static readonly IReadOnlyList<string> Dark =
    [
        "f2f4f7", // 1: white
        "4f9cff", // 2: blue
        "30e6e6", // 3: cyan
        "55d65a", // 4: green
        "ffe84a", // 5: yellow
        "ff9810", // 6: orange
        "e0c4a8", // 7: tan
        "c08cff", // 8: purple
        "ff7ad0", // 9: pink
        "ffbbff", // 0: light pink
        "99ff00", // A: lime
        "77aa77", // B: sage
        "aaffbb", // C: mint
        "ccbb00", // D: mustard
        "aaccff", // E: light blue
        "00bbcc", // F: teal
    ];

    /// <summary>
    /// The hex colour of <paramref name="symbol"/> (1-9, 0 or A-F, either case) in
    /// <paramref name="theme"/>.
    /// </summary>
    public static string Hex(ColorTheme theme, char symbol)
    {
        int index = Symbols.IndexOf(char.ToUpperInvariant(symbol));
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(symbol), symbol, "Not a board symbol.");
        }
        IReadOnlyList<string> colors = theme == ColorTheme.Light ? Light : Dark;
        return colors[index];
    }
}
