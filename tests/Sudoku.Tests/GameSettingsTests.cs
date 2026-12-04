namespace Sudoku.Tests;

public class GameSettingsTests
{
    [Fact]
    public void Defaults_AutoCheckOffAndDarkTheme()
    {
        var settings = new GameSettings();

        Assert.False(settings.AutoCheck);
        Assert.False(settings.ColoredDigits);
        Assert.Equal(ColorTheme.Dark, settings.Theme);
    }

    [Fact]
    public void Json_RoundTrips()
    {
        var settings = new GameSettings
        {
            AutoCheck = true,
            ColoredDigits = true,
            Theme = ColorTheme.Light,
        };

        var read = GameSettings.FromJson(settings.ToJson());

        Assert.True(read.AutoCheck);
        Assert.True(read.ColoredDigits);
        Assert.Equal(ColorTheme.Light, read.Theme);
    }

    [Fact]
    public void ToJson_WritesThemeByName()
    {
        string json = new GameSettings { Theme = ColorTheme.Light }.ToJson();

        Assert.Contains("\"Light\"", json);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"AutoCheck\": 3}")]
    [InlineData("{\"ColoredDigits\": \"yes\"}")]
    [InlineData("{\"AutoCheck\": true, \"Theme\": \"Purple\"}")]
    [InlineData("{\"AutoCheck\": true, \"Theme\": 7}")]
    public void FromJson_BadText_ReturnsDefaults(string json)
    {
        var settings = GameSettings.FromJson(json);

        Assert.NotNull(settings);
        Assert.False(settings.AutoCheck);
        Assert.False(settings.ColoredDigits);
        Assert.Equal(ColorTheme.Dark, settings.Theme);
    }

    [Fact]
    public void FromJson_MissingSetting_KeepsDefault()
    {
        var settings = GameSettings.FromJson("{}");

        Assert.False(settings.AutoCheck);
        Assert.False(settings.ColoredDigits);
        Assert.Equal(ColorTheme.Dark, settings.Theme);
    }
}
