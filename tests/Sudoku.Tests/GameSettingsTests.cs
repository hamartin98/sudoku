namespace Sudoku.Tests;

public class GameSettingsTests
{
    [Fact]
    public void Defaults_AutoCheckOff()
    {
        Assert.False(new GameSettings().AutoCheck);
    }

    [Fact]
    public void Json_RoundTrips()
    {
        var settings = new GameSettings { AutoCheck = true };

        GameSettings read = GameSettings.FromJson(settings.ToJson());

        Assert.True(read.AutoCheck);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"AutoCheck\": 3}")]
    public void FromJson_BadText_ReturnsDefaults(string json)
    {
        GameSettings settings = GameSettings.FromJson(json);

        Assert.NotNull(settings);
        Assert.False(settings.AutoCheck);
    }

    [Fact]
    public void FromJson_MissingSetting_KeepsDefault()
    {
        Assert.False(GameSettings.FromJson("{}").AutoCheck);
    }
}
