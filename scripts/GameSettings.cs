using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sudoku;

/// <summary>
/// The app's colour scheme.
/// </summary>
public enum ColorTheme
{
    Dark,
    Light,
}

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

    /// <summary>
    /// Draw each value on the board in its own colour (see <see cref="DigitColors"/>).
    /// </summary>
    public bool ColoredDigits { get; set; }

    /// <summary>
    /// The colour scheme, written by name (<c>"Dark"</c>, <c>"Light"</c>).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ColorTheme>))]
    public ColorTheme Theme { get; set; }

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
            GameSettings settings = JsonSerializer.Deserialize(
                json,
                GameSettingsJsonContext.Default.GameSettings
            );
            return settings is not null && Enum.IsDefined(settings.Theme)
                ? settings
                : new GameSettings();
        }
        catch (JsonException)
        {
            return new GameSettings();
        }
    }
}

[JsonSerializable(typeof(GameSettings))]
internal sealed partial class GameSettingsJsonContext : JsonSerializerContext { }
