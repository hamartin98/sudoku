using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sudoku;

/// <summary>
/// A game in progress as it is written to disk, so it can be continued after the app restarts.
/// Made by <see cref="SudokuGame.Save"/> and applied by <see cref="SudokuGame.Restore"/>. The undo
/// history is not kept. Pure C# (no Godot types); <c>Main</c> does the file access.
/// </summary>
public sealed class SavedGame
{
    /// <summary>
    /// Written by name, so saves stay readable when levels are added or reordered.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<Difficulty>))]
    public Difficulty Difficulty { get; set; }

    /// <summary>
    /// The givens, 0 for the cells the player fills; its length picks the layout.
    /// </summary>
    public int[] Puzzle { get; set; } = [];
    public int[] Solution { get; set; } = [];
    public int[] Values { get; set; } = [];
    public int[] Notes { get; set; } = [];
    public bool[] Hinted { get; set; } = [];
    public int HintsUsed { get; set; }

    /// <summary>
    /// Seconds played so far.
    /// </summary>
    public double Elapsed { get; set; }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, SavedGameJsonContext.Default.SavedGame);
    }

    /// <summary>
    /// Reads a save written by <see cref="ToJson"/>; null if the text is not valid JSON or does
    /// not describe a consistent game (see <see cref="IsValid"/>).
    /// </summary>
    public static SavedGame FromJson(string json)
    {
        SavedGame save;
        try
        {
            save = JsonSerializer.Deserialize(json, SavedGameJsonContext.Default.SavedGame);
        }
        catch (JsonException)
        {
            return null;
        }
        return save is not null && save.IsValid() ? save : null;
    }

    /// <summary>
    /// True if the arrays match one layout and describe a game <see cref="SudokuGame"/> could
    /// have produced: givens and hinted cells hold the solution, every value and note is in range.
    /// </summary>
    public bool IsValid()
    {
        if (
            Puzzle is null
            || Solution is null
            || Values is null
            || Notes is null
            || Hinted is null
            || Puzzle.Length is not (81 or 256)
            || !Enum.IsDefined(Difficulty)
            || HintsUsed < 0
            || !double.IsFinite(Elapsed)
            || Elapsed < 0
        )
        {
            return false;
        }
        var layout = SudokuLayout.ForCells(Puzzle.Length);
        int cellCount = layout.CellCount;
        if (
            Solution.Length != cellCount
            || Values.Length != cellCount
            || Notes.Length != cellCount
            || Hinted.Length != cellCount
        )
        {
            return false;
        }
        for (int cell = 0; cell < cellCount; cell++)
        {
            int solution = Solution[cell];
            int given = Puzzle[cell];
            int value = Values[cell];
            if (
                solution < 1
                || solution > layout.Size
                || value < 0
                || value > layout.Size
                || (given != 0 && (given != solution || value != given))
                || (Hinted[cell] && (given != 0 || value != solution))
                || (Notes[cell] & ~layout.AllValues) != 0
            )
            {
                return false;
            }
        }
        return true;
    }
}

[JsonSerializable(typeof(SavedGame))]
internal sealed partial class SavedGameJsonContext : JsonSerializerContext { }
