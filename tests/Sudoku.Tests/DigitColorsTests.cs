using System.Globalization;

namespace Sudoku.Tests;

/// <summary>
/// Checks that the digit colours stay easy to tell apart and to read. Distances are in OkLab,
/// where about 0.1 is a clearly visible difference; contrast is the WCAG ratio.
/// </summary>
public class DigitColorsTests
{
    /// <summary>
    /// The smallest OkLab distance between any two of the 9 colours of a 9×9 board.
    /// </summary>
    private const double MinClassicDistance = 0.12;

    /// <summary>
    /// The smallest OkLab distance between any two of the 16 colours of a 16×16 board.
    /// </summary>
    private const double MinLargeDistance = 0.11;

    private const double MinMistakeDistance = 0.12;
    private const double MinNoteDistance = 0.1;
    private const double MinContrast = 2.3;

    /// <summary>
    /// Colours from <c>Palette</c> (a Godot class, so not compiled here); keep them in step.
    /// </summary>
    private sealed record ThemeColors(
        string[] CellBackgrounds,
        string ConflictText,
        string NoteText
    );

    private static readonly Dictionary<ColorTheme, ThemeColors> Reference = new()
    {
        [ColorTheme.Light] = new(
            ["ffffff", "e2e7ef", "f4ead6", "dcd6cc", "c6d9f5"],
            "d32f2f",
            "687180"
        ),
        [ColorTheme.Dark] = new(
            ["1f232a", "3a4352", "33302a", "4c4b4a", "34588f"],
            "ff6b6b",
            "9aa4b2"
        ),
    };

    public static TheoryData<ColorTheme> Themes => [ColorTheme.Light, ColorTheme.Dark];

    [Theory]
    [MemberData(nameof(Themes))]
    public void Colors_AreSixteenHexColours(ColorTheme theme)
    {
        string[] colors = Colors(theme, SudokuLayout.Large);

        Assert.Equal(16, colors.Length);
        Assert.All(colors, color => Assert.Matches("^[0-9a-f]{6}$", color));
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Colors_OfAClassicBoard_AreFarApart(ColorTheme theme)
    {
        AssertFarApart(Colors(theme, SudokuLayout.Classic), MinClassicDistance);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Colors_OfALargeBoard_AreFarApart(ColorTheme theme)
    {
        AssertFarApart(Colors(theme, SudokuLayout.Large), MinLargeDistance);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Colors_StayAwayFromMistakeRedAndNoteGrey(ColorTheme theme)
    {
        ThemeColors reference = Reference[theme];
        foreach (string color in Colors(theme, SudokuLayout.Large))
        {
            Assert.True(
                Distance(color, reference.ConflictText) >= MinMistakeDistance,
                $"{color} looks like a mistake"
            );
            Assert.True(
                Distance(color, reference.NoteText) >= MinNoteDistance,
                $"{color} looks like a note"
            );
        }
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Colors_AreReadableOnEveryCellBackground(ColorTheme theme)
    {
        foreach (string color in Colors(theme, SudokuLayout.Large))
        {
            foreach (string background in Reference[theme].CellBackgrounds)
            {
                Assert.True(
                    Contrast(color, background) >= MinContrast,
                    $"{color} on {background}: {Contrast(color, background):0.0}"
                );
            }
        }
    }

    [Fact]
    public void Hex_PicksTheThemesListBySymbol()
    {
        Assert.Equal(DigitColors.Light[0], DigitColors.Hex(ColorTheme.Light, '1'));
        Assert.Equal(DigitColors.Light[9], DigitColors.Hex(ColorTheme.Light, '0'));
        Assert.Equal(DigitColors.Dark[15], DigitColors.Hex(ColorTheme.Dark, 'F'));
        Assert.Equal(DigitColors.Dark[10], DigitColors.Hex(ColorTheme.Dark, 'a'));
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Hex_SameSymbol_SameColourOnBothBoardSizes(ColorTheme theme)
    {
        SudokuLayout classic = SudokuLayout.Classic,
            large = SudokuLayout.Large;
        for (int value = 1; value <= classic.Size; value++)
        {
            string symbol = classic.Symbol(value);
            int largeValue = large.ValueOf(symbol[0]);

            Assert.Equal(
                DigitColors.Hex(theme, symbol[0]),
                DigitColors.Hex(theme, large.Symbol(largeValue)[0])
            );
        }
    }

    [Theory]
    [InlineData(' ')]
    [InlineData('G')]
    public void Hex_NotASymbol_Throws(char symbol)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DigitColors.Hex(ColorTheme.Light, symbol));
    }

    /// <summary>
    /// The colours of every symbol of <paramref name="layout"/>.
    /// </summary>
    private static string[] Colors(ColorTheme theme, SudokuLayout layout)
    {
        string[] colors = new string[layout.Size];
        for (int value = 1; value <= layout.Size; value++)
        {
            colors[value - 1] = DigitColors.Hex(theme, layout.Symbol(value)[0]);
        }
        return colors;
    }

    private static void AssertFarApart(string[] colors, double minimum)
    {
        for (int first = 0; first < colors.Length; first++)
        {
            for (int second = first + 1; second < colors.Length; second++)
            {
                double distance = Distance(colors[first], colors[second]);
                Assert.True(
                    distance >= minimum,
                    $"{colors[first]} and {colors[second]} look alike ({distance:0.000})"
                );
            }
        }
    }

    private static double[] Linear(string hex)
    {
        double[] channels = new double[3];
        for (int index = 0; index < 3; index++)
        {
            double value = int.Parse(hex.AsSpan(index * 2, 2), NumberStyles.HexNumber) / 255.0;
            channels[index] =
                value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
        return channels;
    }

    /// <summary>
    /// Euclidean distance in OkLab (https://bottosson.github.io/posts/oklab/).
    /// </summary>
    private static double Distance(string first, string second)
    {
        double[] one = OkLab(first),
            two = OkLab(second);
        return Math.Sqrt(
            Math.Pow(one[0] - two[0], 2)
                + Math.Pow(one[1] - two[1], 2)
                + Math.Pow(one[2] - two[2], 2)
        );
    }

    private static double[] OkLab(string hex)
    {
        double[] rgb = Linear(hex);
        double longCone = Math.Cbrt(
                0.4122214708 * rgb[0] + 0.5363325363 * rgb[1] + 0.0514459929 * rgb[2]
            ),
            mediumCone = Math.Cbrt(
                0.2119034982 * rgb[0] + 0.6806995451 * rgb[1] + 0.1073969566 * rgb[2]
            ),
            shortCone = Math.Cbrt(
                0.0883024619 * rgb[0] + 0.2817188376 * rgb[1] + 0.6299787005 * rgb[2]
            );
        return
        [
            0.2104542553 * longCone + 0.7936177850 * mediumCone - 0.0040720468 * shortCone,
            1.9779984951 * longCone - 2.4285922050 * mediumCone + 0.4505937099 * shortCone,
            0.0259040371 * longCone + 0.7827717662 * mediumCone - 0.8086757660 * shortCone,
        ];
    }

    /// <summary>
    /// The WCAG contrast ratio of two colours (1 to 21).
    /// </summary>
    private static double Contrast(string first, string second)
    {
        double one = Luminance(first),
            two = Luminance(second);
        return (Math.Max(one, two) + 0.05) / (Math.Min(one, two) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double[] rgb = Linear(hex);
        return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
    }
}
