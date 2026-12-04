using System.Text.RegularExpressions;

namespace Sudoku.Tests;

/// <summary>
/// Checks that the version in project.godot, the Android version code in export_presets.cfg and
/// the newest CHANGELOG.md entry agree, so a version bump can't miss one of them.
/// </summary>
public class VersionTests
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void ProjectVersion_IsSemanticVersion()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", ProjectVersion());
    }

    [Fact]
    public void AndroidVersionCode_MatchesProjectVersion()
    {
        int[] parts = [.. ProjectVersion().Split('.').Select(int.Parse)];
        Assert.All(parts, part => Assert.InRange(part, 0, 99));
        int expected = (parts[0] * 10000) + (parts[1] * 100) + parts[2];

        string presets = File.ReadAllText(Path.Combine(Root, "export_presets.cfg"));
        Match match = Regex.Match(presets, @"^version/code=(\d+)$", RegexOptions.Multiline);

        Assert.True(match.Success, "export_presets.cfg has no version/code");
        Assert.Equal(expected, int.Parse(match.Groups[1].Value));
    }

    [Fact]
    public void AndroidVersionName_FallsBackToProjectVersion()
    {
        string presets = File.ReadAllText(Path.Combine(Root, "export_presets.cfg"));

        Assert.Matches(new Regex("^version/name=\"\"$", RegexOptions.Multiline), presets);
    }

    [Fact]
    public void Changelog_NewestEntryIsProjectVersion()
    {
        string changelog = File.ReadAllText(Path.Combine(Root, "CHANGELOG.md"));
        Match match = Regex.Match(changelog, @"^## (\S+)", RegexOptions.Multiline);

        Assert.True(match.Success, "CHANGELOG.md has no version entry");
        Assert.Equal(ProjectVersion(), match.Groups[1].Value);
    }

    private static string ProjectVersion()
    {
        string project = File.ReadAllText(Path.Combine(Root, "project.godot"));
        Match match = Regex.Match(project, "^config/version=\"(.*)\"$", RegexOptions.Multiline);
        Assert.True(match.Success, "project.godot has no application/config/version");
        return match.Groups[1].Value;
    }

    /// <summary>
    /// The repository root: the nearest folder above the test binaries with a project.godot.
    /// </summary>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "project.godot")))
        {
            directory =
                directory.Parent
                ?? throw new InvalidOperationException("project.godot not found above tests");
        }
        return directory.FullName;
    }
}
