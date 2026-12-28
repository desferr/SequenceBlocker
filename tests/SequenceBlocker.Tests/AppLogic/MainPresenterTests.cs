using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Serialization;

namespace SequenceBlocker.Tests.AppLogic;

public class MainPresenterTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly FakeView _view = new();
    private readonly FakeDialogs _dialogs = new();

    public void Dispose() => _dir.Dispose();

    private MainPresenter Create() => new(_view, _dialogs);

    private MainPresenter WithNewDiagram(string name = "Order")
    {
        var p = Create();
        _dialogs.NewRequest = new NewDiagramRequest(name, 8, 20, "desc");
        p.NewDiagram();
        return p;
    }

    private static void MakeDirty(MainPresenter p)
        => Assert.True(p.Editor!.SetBlock(1, 1, new Activity(ActivityType.Single)).IsSuccess);

    private string SavedFile(string fileName = "saved.seqd", string diagramName = "Saved")
    {
        string path = _dir.FilePath(fileName);
        DiagramSerializer.Save(Diagram.CreateEmpty(diagramName, 6, 8), path);
        return path;
    }

    [Fact]
    public void Initially_NoDiagram_PlainTitle_CommandsDisabled()
    {
        var p = Create();
        Assert.Null(p.Editor);
        Assert.False(p.IsDirty);
        Assert.Equal("SequenceBlocker", _view.Title);
        Assert.False(_view.CommandsEnabled);
    }

    [Fact]
    public void New_CreatesDiagramFromRequest()
    {
        var p = WithNewDiagram();

        Assert.NotNull(_view.Diagram);
        Assert.Equal("Order", _view.Diagram!.Name);
        Assert.Equal("desc", _view.Diagram.Description);
        Assert.Equal(8, _view.Diagram.Canvas.SizeWidth);
        Assert.Equal(20, _view.Diagram.Canvas.SizeHeight);
        Assert.Same(_view.Diagram, p.Editor!.Diagram);
        Assert.False(p.IsDirty);
        Assert.Equal("Order - SequenceBlocker", _view.Title);
        Assert.True(_view.CommandsEnabled);
    }

    [Fact]
    public void New_Cancelled_DoesNothing()
    {
        var p = Create();
        _dialogs.NewRequest = null;
        p.NewDiagram();

        Assert.Null(p.Editor);
        Assert.Equal(0, _view.SetDiagramCalls);
    }

    [Fact]
    public void Change_MarksDirty_AddsStar_RefreshesView()
    {
        var p = WithNewDiagram();
        int before = _view.RefreshCalls;

        MakeDirty(p);

        Assert.True(p.IsDirty);
        Assert.Equal("*Order - SequenceBlocker", _view.Title);
        Assert.Equal(before + 1, _view.RefreshCalls);
    }

    [Fact]
    public void FailedOperation_DoesNotMarkDirty()
    {
        var p = WithNewDiagram();
        Assert.False(p.Editor!.SetBlock(99, 99, new Activity(ActivityType.Single)).IsSuccess);
        Assert.False(p.IsDirty);
    }

    [Fact]
    public void Save_Untitled_AsksForPath_WritesFile_ClearsDirty()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.SavePath = _dir.FilePath("x.seqd");

        Assert.True(p.Save());

        Assert.True(File.Exists(_dialogs.SavePath));
        Assert.Equal(_dialogs.SavePath, p.FilePath);
        Assert.False(p.IsDirty);
        Assert.Equal("x.seqd - SequenceBlocker", _view.Title);
        Assert.Equal("Order.seqd", _dialogs.LastSuggestedName);
    }

    [Fact]
    public void Save_Untitled_PathCancelled_ReturnsFalse_StaysDirty()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.SavePath = null;

        Assert.False(p.Save());
        Assert.True(p.IsDirty);
        Assert.Null(p.FilePath);
    }

    [Fact]
    public void Save_WithKnownPath_DoesNotAskAgain()
    {
        var p = WithNewDiagram();
        _dialogs.SavePath = _dir.FilePath("x.seqd");
        Assert.True(p.Save());

        MakeDirty(p);
        Assert.True(p.Save());

        Assert.Equal(1, _dialogs.SaveAsked);
        Assert.False(p.IsDirty);
    }

    [Fact]
    public void SaveAs_AlwaysAsks_AndSwitchesPath()
    {
        var p = WithNewDiagram();
        _dialogs.SavePath = _dir.FilePath("a.seqd");
        p.Save();

        _dialogs.SavePath = _dir.FilePath("b.seqd");
        Assert.True(p.SaveAs());

        Assert.Equal(2, _dialogs.SaveAsked);
        Assert.Equal("a.seqd", _dialogs.LastSuggestedName);
        Assert.Equal(_dir.FilePath("b.seqd"), p.FilePath);
        Assert.True(File.Exists(_dir.FilePath("b.seqd")));
    }

    [Fact]
    public void Save_ToMissingFolder_ShowsError_StaysDirty()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.SavePath = _dir.FilePath(Path.Combine("no-such-folder", "x.seqd"));

        Assert.False(p.Save());

        Assert.Single(_dialogs.Errors);
        Assert.True(p.IsDirty);
        Assert.Null(p.FilePath);
    }

    [Fact]
    public void SuggestedFileName_ReplacesInvalidCharacters()
    {
        var p = WithNewDiagram("a/b:c");
        _dialogs.SavePath = null;
        p.Save();
        Assert.Equal("a_b_c.seqd", _dialogs.LastSuggestedName);
    }

    [Fact]
    public void Save_WithoutDiagram_ReturnsFalse()
        => Assert.False(Create().Save());

    [Fact]
    public void Open_ValidFile_LoadsDiagram_NotDirty()
    {
        var p = Create();
        _dialogs.OpenPath = SavedFile();

        p.Open();

        Assert.Equal("Saved", _view.Diagram!.Name);
        Assert.Equal(_dialogs.OpenPath, p.FilePath);
        Assert.False(p.IsDirty);
        Assert.Equal("saved.seqd - SequenceBlocker", _view.Title);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public void Open_CorruptFile_ShowsError_KeepsCurrentDiagram()
    {
        var p = WithNewDiagram();
        string bad = _dir.FilePath("bad.seqd");
        File.WriteAllText(bad, "this is not json");
        _dialogs.OpenPath = bad;

        p.Open();

        Assert.Single(_dialogs.Errors);
        Assert.Equal("Order", _view.Diagram!.Name);
    }

    [Fact]
    public void Open_MissingFile_ShowsError()
    {
        var p = Create();
        _dialogs.OpenPath = _dir.FilePath("missing.seqd");

        p.Open();

        Assert.Single(_dialogs.Errors);
        Assert.Null(p.Editor);
    }

    [Fact]
    public void Open_Cancelled_DoesNothing()
    {
        var p = WithNewDiagram();
        _dialogs.OpenPath = null;

        p.Open();

        Assert.Equal("Order", _view.Diagram!.Name);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public void OpenPath_LoadsWithoutAskingForPath()
    {
        var p = Create();
        p.OpenPath(SavedFile());

        Assert.Equal(0, _dialogs.OpenAsked);
        Assert.Equal("Saved", _view.Diagram!.Name);
    }

    [Fact]
    public void Open_ReplacesEditor_OldEditorNoLongerMarksDirty()
    {
        var p = WithNewDiagram();
        var oldEditor = p.Editor!;
        _dialogs.OpenPath = SavedFile();
        p.Open();

        Assert.True(oldEditor.SetBlock(1, 1, new Activity(ActivityType.Single)).IsSuccess);

        Assert.False(p.IsDirty);
    }

    [Fact]
    public void Open_WhenDirty_Cancel_KeepsEverythingAndDoesNotAskForPath()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Cancel;
        _dialogs.OpenPath = SavedFile();

        p.Open();

        Assert.Equal(1, _dialogs.UnsavedAsked);
        Assert.Equal(0, _dialogs.OpenAsked);
        Assert.Equal("Order", _view.Diagram!.Name);
        Assert.True(p.IsDirty);
    }

    [Fact]
    public void Open_WhenDirty_Discard_OpensWithoutSaving()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Discard;
        _dialogs.OpenPath = SavedFile();

        p.Open();

        Assert.Equal("Saved", _view.Diagram!.Name);
        Assert.Equal(0, _dialogs.SaveAsked);
    }

    [Fact]
    public void Open_WhenDirty_Save_SavesThenOpens()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Save;
        _dialogs.SavePath = _dir.FilePath("first.seqd");
        _dialogs.OpenPath = SavedFile();

        p.Open();

        Assert.True(File.Exists(_dir.FilePath("first.seqd")));
        Assert.Equal("Saved", _view.Diagram!.Name);
    }

    [Fact]
    public void Open_WhenDirty_SaveCancelled_AbortsOpening()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Save;
        _dialogs.SavePath = null;
        _dialogs.OpenPath = SavedFile();

        p.Open();

        Assert.Equal(0, _dialogs.OpenAsked);
        Assert.Equal("Order", _view.Diagram!.Name);
    }

    [Fact]
    public void New_WhenDirty_AsksFirst()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Cancel;

        p.NewDiagram();

        Assert.Equal(1, _dialogs.UnsavedAsked);
        Assert.Equal(1, _dialogs.NewAsked);
    }

    [Fact]
    public void ConfirmCanClose_Clean_ReturnsTrueWithoutAsking()
    {
        var p = WithNewDiagram();
        Assert.True(p.ConfirmCanClose());
        Assert.Equal(0, _dialogs.UnsavedAsked);

        Assert.True(Create().ConfirmCanClose());
    }

    [Theory]
    [InlineData(UnsavedChangesChoice.Discard, true)]
    [InlineData(UnsavedChangesChoice.Cancel, false)]
    public void ConfirmCanClose_Dirty_FollowsTheChoice(UnsavedChangesChoice choice, bool expected)
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = choice;

        Assert.Equal(expected, p.ConfirmCanClose());
    }

    [Fact]
    public void ConfirmCanClose_Dirty_Save_FailedSave_ReturnsFalse()
    {
        var p = WithNewDiagram();
        MakeDirty(p);
        _dialogs.Choice = UnsavedChangesChoice.Save;
        _dialogs.SavePath = null;

        Assert.False(p.ConfirmCanClose());
    }

    [Fact]
    public void Undo_BackToSavedState_ClearsDirty()
    {
        var p = WithNewDiagram();
        MakeDirty(p);

        p.Undo();
        Assert.False(p.IsDirty);
        Assert.True(p.Editor!.Canvas.GetCell(1, 1).IsEmpty);

        p.Redo();
        Assert.True(p.IsDirty);
        Assert.False(p.Editor!.Canvas.GetCell(1, 1).IsEmpty);
    }
}