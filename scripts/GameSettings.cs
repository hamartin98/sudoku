using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sudoku;

/// <summary>
/// The player's settings as they are written to disk. Pure C# (no Godot types); <c>Main</c> does
/// the file access.
/// </summary>
public sealed class GameSettings
{
    /// <summary>
    /// Show every wrong digit as soon as it is entered, instead of only after Check.
    /// </summary>
    public bool AutoCheck { get; set; }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, GameSettingsJsonContext.Default.GameSettings);
    }

    /// <summary>
    /// Reads settings written by <see cref="ToJson"/>; the defaults if the text is not valid JSON.
    /// Settings missing from the text keep their defaults.
    /// </summary>
    public static GameSettings FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, GameSettingsJsonContext.Default.GameSettings)
                ?? new GameSettings();
        }
        catch (JsonException)
        {
            return new GameSettings();
        }
    }
}

[JsonSerializable(typeof(GameSettings))]
internal sealed partial class GameSettingsJsonContext : JsonSerializerContext { }
