using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Model.Blocks;
using System.Drawing;
using System.Runtime;

namespace SequenceBlocker.Tests.AppLogic;

public class UserSettingsTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Load_MissingFile_GivesDefaults()
    {
        var s = UserSettings.Load(_dir.FilePath("none.json"));
        Assert.True(s.ShowGrid);
        Assert.True(s.ShowFrames);
        Assert.Null(s.WindowWidth);
    }

    [Fact]
    public void SaveAndLoad_RoundTrip()
    {
        string path = _dir.FilePath(Path.Combine("sub", "settings.json"));
        var original = new UserSettings
        {
            ShowGrid = false,
            ShowFrames = false,
            WindowMaximized = true,
            WindowX = 10,
            WindowY = 20,
            WindowWidth = 1000,
            WindowHeight = 700
        };

        Assert.True(original.Save(path));
        var loaded = UserSettings.Load(path);

        Assert.False(loaded.ShowGrid);
        Assert.False(loaded.ShowFrames);
        Assert.True(loaded.WindowMaximized);
        Assert.Equal((10, 20, 1000, 700),
            (loaded.WindowX, loaded.WindowY, loaded.WindowWidth, loaded.WindowHeight));
    }

    [Fact]
    public void Load_CorruptFile_GivesDefaults()
    {
        string path = _dir.FilePath("settings.json");
        File.WriteAllText(path, "{ definitely not json");

        var s = UserSettings.Load(path);

        Assert.True(s.ShowGrid);
        Assert.Null(s.WindowX);
    }

    [Fact]
    public void Load_AbsurdWindowBounds_AreDropped()
    {
        string path = _dir.FilePath("settings.json");
        File.WriteAllText(path, """{ "windowX": 5, "windowY": 5, "windowWidth": 10, "windowHeight": 10 }""");

        var s = UserSettings.Load(path);

        Assert.Null(s.WindowX);
        Assert.Null(s.WindowWidth);
    }

    [Fact]
    public void Save_ToUnwritableLocation_ReturnsFalse()
    {
        string blocker = _dir.FilePath("file.txt");
        File.WriteAllText(blocker, "x");

        Assert.False(new UserSettings().Save(Path.Combine(blocker, "settings.json")));
    }

    [Fact]
    public void ConfirmDiscardMessages_IsOffByDefault_AndRoundTrips()
    {
        Assert.False(new UserSettings().ConfirmDataLoss);

        string path = _dir.FilePath("settings.json");
        new UserSettings { ConfirmDataLoss = true }.Save(path);
        Assert.True(UserSettings.Load(path).ConfirmDataLoss);
    }

    [Fact]
    public void ColorsAndRenderSettings_SurviveSaving()
    {
        string path = _dir.FilePath("settings.json");
        var s = new UserSettings { Render = new() { CellWidth = 180 } };
        s.Editor.ErrorColor = Color.Blue;
        s.Save(path);

        var loaded = UserSettings.Load(path);

        Assert.Equal(180, loaded.Render.CellWidth);
        Assert.Equal(Color.Blue.ToArgb(), loaded.Editor.ErrorColor.ToArgb());
    }
}