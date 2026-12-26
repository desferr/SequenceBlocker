using System.Drawing;
using SequenceBlocker.App.Interfaces;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.AppLogic;

public class EditingPresenterTests
{
    private readonly FakeEditorView _view = new();
    private readonly FakeEditorDialogs _dialogs = new();
    private readonly UserSettings _settings = new();
    private readonly DiagramEditor _editor = NewEditor(6, 8);
    private int _changes;

    public EditingPresenterTests() => _editor.Changed += (_, _) => _changes++;

    private EditingPresenter Create() => new(_view, _dialogs, () => _editor, _settings);

    private Block? BlockAt(int x, int y) => _editor.Canvas.GetCell(x, y).Block;

    private EditingPresenter WithTool(EditorTool tool)
    {
        var p = Create();
        p.SetTool(tool);
        return p;
    }

    [Fact]
    public void Initially_SelectToolAndNoSelection()
    {
        var p = Create();
        Assert.Equal(EditorTool.Select, p.ActiveTool);
        Assert.Null(p.SelectedCell);
        Assert.False(p.HasClipboard);
    }

    [Fact]
    public void SelectTool_Click_OnlySelects()
    {
        var p = Create();
        p.CellClicked(new Point(2, 3));

        Assert.Equal(new Point(2, 3), p.SelectedCell);
        Assert.Equal(new Point(2, 3), _view.Selection);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void Click_OutsideCanvas_IsIgnored()
    {
        var p = Create();
        p.CellClicked(new Point(99, 99));
        Assert.Null(p.SelectedCell);
    }

    [Fact]
    public void SetTool_UpdatesView()
    {
        var p = Create();
        p.SetTool(EditorTool.Eraser);
        Assert.Equal(EditorTool.Eraser, _view.Tool);
        Assert.Throws<ArgumentOutOfRangeException>(() => p.SetTool((EditorTool)99));
    }

    [Fact]
    public void Escape_ReturnsToSelect_AndClearsSelection()
    {
        var p = WithTool(EditorTool.ActivitySingle);
        p.CellClicked(new Point(1, 1));

        p.Escape();

        Assert.Equal(EditorTool.Select, p.ActiveTool);
        Assert.Null(p.SelectedCell);
        Assert.Null(_view.Selection);
    }

    [Fact]
    public void Reset_ClearsSelection_KeepsToolAndClipboard()
    {
        var p = WithTool(EditorTool.ActivitySingle);
        p.CellClicked(new Point(1, 1));
        p.SetTool(EditorTool.Select);
        p.Copy();

        p.Reset();

        Assert.Null(p.SelectedCell);
        Assert.True(p.HasClipboard);
        Assert.Equal(EditorTool.Select, p.ActiveTool);
    }

    [Fact]
    public void MoveSelection_StartsAtOrigin_ClampsToCanvas_ScrollsIntoView()
    {
        var p = Create();

        p.MoveSelection(1, 0);
        Assert.Equal(new Point(0, 0), p.SelectedCell);

        for (int i = 0; i < 20; i++) p.MoveSelection(1, 0);
        Assert.Equal(new Point(5, 0), p.SelectedCell);

        for (int i = 0; i < 20; i++) p.MoveSelection(0, 1);
        Assert.Equal(new Point(5, 7), p.SelectedCell);

        p.MoveSelection(-1, -1);
        Assert.Equal(new Point(4, 6), p.SelectedCell);
        Assert.Equal(new Point(4, 6), _view.LastVisible);
    }

    [Theory]
    [InlineData(EditorTool.ActivityStart, ActivityType.Start)]
    [InlineData(EditorTool.ActivityStandard, ActivityType.Standard)]
    [InlineData(EditorTool.ActivityEnd, ActivityType.End)]
    [InlineData(EditorTool.ActivitySingle, ActivityType.Single)]
    public void ActivityTools_PlaceActivityOfTheirType_AndStayActive(EditorTool tool, ActivityType expected)
    {
        var p = WithTool(tool);
        p.CellClicked(new Point(1, 1));

        var activity = Assert.IsType<Activity>(BlockAt(1, 1));
        Assert.Equal(expected, activity.Type);
        Assert.Equal(tool, p.ActiveTool);
        Assert.Equal(new Point(1, 1), p.SelectedCell);
    }

    [Theory]
    [InlineData(EditorTool.LifelineStandard, LifelineType.Standard)]
    [InlineData(EditorTool.LifelineEnd, LifelineType.End)]
    public void PlainLifelineTools_PlaceWithoutAskingForAnObject(EditorTool tool, LifelineType expected)
    {
        var p = WithTool(tool);
        p.CellClicked(new Point(2, 2));

        Assert.Equal(expected, Assert.IsType<Lifeline>(BlockAt(2, 2)).Type);
        Assert.Equal(0, _dialogs.ObjectInfoAsked);
    }

    [Theory]
    [InlineData(EditorTool.LifelineStart, LifelineType.Start)]
    [InlineData(EditorTool.LifelineNewborn, LifelineType.Newborn)]
    public void ObjectLifelineTools_AskForObjectInfo(EditorTool tool, LifelineType expected)
    {
        _dialogs.ObjectInfoAnswer = new ObjectInfo("Order", "o");
        var p = WithTool(tool);
        p.CellClicked(new Point(2, 2));

        var lifeline = Assert.IsType<Lifeline>(BlockAt(2, 2));
        Assert.Equal(expected, lifeline.Type);
        Assert.Equal(new ObjectInfo("Order", "o"), lifeline.ObjectInfo);
        Assert.Equal(1, _dialogs.ObjectInfoAsked);
    }

    [Fact]
    public void ObjectLifeline_DialogCancelled_PlacesNothing()
    {
        _dialogs.ObjectInfoAnswer = null;
        var p = WithTool(EditorTool.LifelineStart);
        p.CellClicked(new Point(2, 2));

        Assert.Null(BlockAt(2, 2));
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void SameKindAgain_ChangesNothing_AndKeepsMessages()
    {
        _editor.Put(1, 1, ActivityType.Single, Msg(MessageType.FromLeft));
        int before = _changes;
        var p = WithTool(EditorTool.ActivitySingle);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(before, _changes);
        Assert.Single(_editor.ActivityAt(1, 1).Messages);
        Assert.Equal(MessageKind.Info, _view.LastKind);
        Assert.NotEqual("", _view.LastText);
    }

    [Fact]
    public void DifferentKind_ReplacesBlockCompletely_DiscardingMessages()
    {
        _editor.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft));
        var p = WithTool(EditorTool.ActivityEnd);

        p.CellClicked(new Point(1, 1));

        var activity = Assert.IsType<Activity>(BlockAt(1, 1));
        Assert.Equal(ActivityType.End, activity.Type);
        Assert.Empty(activity.Messages);
        Assert.Equal(0, _dialogs.ConfirmAsked);
    }

    [Fact]
    public void LifelineOverActivity_Replaces()
    {
        _editor.Put(1, 1, ActivityType.Single);
        var p = WithTool(EditorTool.LifelineStandard);
        p.CellClicked(new Point(1, 1));
        Assert.IsType<Lifeline>(BlockAt(1, 1));
    }

    [Fact]
    public void Replace_WithConfirmationOn_Declined_KeepsBlock()
    {
        _settings.ConfirmDiscardMessages = true;
        _dialogs.ConfirmAnswer = false;
        _editor.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft));
        var p = WithTool(EditorTool.ActivityEnd);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(1, _dialogs.ConfirmAsked);
        Assert.Equal(ActivityType.Start, _editor.ActivityAt(1, 1).Type);
        Assert.Single(_editor.ActivityAt(1, 1).Messages);
    }

    [Fact]
    public void Replace_WithConfirmationOn_Accepted_Replaces()
    {
        _settings.ConfirmDiscardMessages = true;
        _dialogs.ConfirmAnswer = true;
        _editor.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft));
        var p = WithTool(EditorTool.ActivityEnd);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(ActivityType.End, _editor.ActivityAt(1, 1).Type);
    }

    [Fact]
    public void Replace_WithConfirmationOn_ButNoMessages_DoesNotAsk()
    {
        _settings.ConfirmDiscardMessages = true;
        _editor.Put(1, 1, ActivityType.Start);
        var p = WithTool(EditorTool.ActivityEnd);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(0, _dialogs.ConfirmAsked);
        Assert.Equal(ActivityType.End, _editor.ActivityAt(1, 1).Type);
    }

    [Fact]
    public void LifelineWithReceivers_CountsAsHavingMessages()
    {
        _settings.ConfirmDiscardMessages = true;
        _dialogs.ConfirmAnswer = false;
        _editor.SetBlock(1, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));
        var p = WithTool(EditorTool.LifelineEnd);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(1, _dialogs.ConfirmAsked);
        Assert.Equal(LifelineType.Standard, Assert.IsType<Lifeline>(BlockAt(1, 1)).Type);
    }

    [Fact]
    public void Eraser_RemovesBlock()
    {
        _editor.Put(1, 1, ActivityType.Single);
        var p = WithTool(EditorTool.Eraser);

        p.CellClicked(new Point(1, 1));

        Assert.Null(BlockAt(1, 1));
        Assert.Equal(EditorTool.Eraser, p.ActiveTool);
    }

    [Fact]
    public void Eraser_OnEmptyCell_ShowsError()
    {
        var p = WithTool(EditorTool.Eraser);
        p.CellClicked(new Point(1, 1));

        Assert.Equal(MessageKind.Error, _view.LastKind);
        Assert.NotEqual("", _view.LastText);
    }

    [Fact]
    public void Eraser_WithConfirmationOn_AsksWhenBlockHasMessages()
    {
        _settings.ConfirmDiscardMessages = true;
        _dialogs.ConfirmAnswer = false;
        _editor.Put(1, 1, ActivityType.Single, Msg(MessageType.FromLeft));
        var p = WithTool(EditorTool.Eraser);

        p.CellClicked(new Point(1, 1));

        Assert.Equal(1, _dialogs.ConfirmAsked);
        Assert.NotNull(BlockAt(1, 1));
    }

    [Fact]
    public void DeleteSelected_RemovesBlockOfSelectedCell()
    {
        _editor.Put(2, 2, ActivityType.Single);
        var p = Create();
        p.CellClicked(new Point(2, 2));

        p.DeleteSelected();

        Assert.Null(BlockAt(2, 2));
    }

    [Fact]
    public void Commands_WithoutSelection_AskToSelectACell()
    {
        var p = Create();
        p.DeleteSelected();

        Assert.Equal(0, _changes);
        Assert.Equal(MessageKind.Info, _view.LastKind);
        Assert.Contains("cell", _view.LastText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PlaceBlock_UsesSelectedCell_AndDoesNotChangeTheTool()
    {
        var p = Create();
        p.CellRightClicked(new Point(3, 3));

        p.PlaceBlock(EditorTool.ActivitySingle);

        Assert.IsType<Activity>(BlockAt(3, 3));
        Assert.Equal(EditorTool.Select, p.ActiveTool);
    }

    [Theory]
    [InlineData(EditorTool.Select)]
    [InlineData(EditorTool.Eraser)]
    public void PlaceBlock_WithNonBlockTool_Throws(EditorTool tool)
        => Assert.Throws<ArgumentException>(() => Create().PlaceBlock(tool));

    [Fact]
    public void Edit_StartLifeline_ReplacesObjectInfo()
    {
        _editor.SetBlock(1, 1, Lifeline.Start(new ObjectInfo("A", "a")));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        _dialogs.ObjectInfoAnswer = new ObjectInfo("B", "b");

        p.EditSelected();

        Assert.Equal(new ObjectInfo("A", "a"), _dialogs.LastInitial);
        var lifeline = Assert.IsType<Lifeline>(BlockAt(1, 1));
        Assert.Equal(LifelineType.Start, lifeline.Type);
        Assert.Equal(new ObjectInfo("B", "b"), lifeline.ObjectInfo);
    }

    [Fact]
    public void Edit_Newborn_KeepsType()
    {
        _editor.SetBlock(1, 1, Lifeline.Newborn(new ObjectInfo("A", "a")));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        _dialogs.ObjectInfoAnswer = new ObjectInfo("B", "");

        p.EditSelected();

        Assert.Equal(LifelineType.Newborn, Assert.IsType<Lifeline>(BlockAt(1, 1)).Type);
    }

    [Fact]
    public void Edit_Cancelled_OrUnchanged_ChangesNothing()
    {
        var info = new ObjectInfo("A", "a");
        _editor.SetBlock(1, 1, Lifeline.Start(info));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        int before = _changes;

        _dialogs.ObjectInfoAnswer = null;
        p.EditSelected();
        _dialogs.ObjectInfoAnswer = info;
        p.EditSelected();

        Assert.Equal(before, _changes);
    }

    [Fact]
    public void Edit_ActivityOrEmptyCell_ShowsHint_WithoutDialog()
    {
        _editor.Put(1, 1, ActivityType.Single);
        var p = Create();

        p.CellClicked(new Point(1, 1));
        p.EditSelected();
        Assert.Equal(0, _dialogs.ObjectInfoAsked);
        Assert.NotEqual("", _view.LastText);

        p.CellClicked(new Point(4, 4));
        p.EditSelected();
        Assert.Equal(0, _dialogs.ObjectInfoAsked);
    }

    [Fact]
    public void DoubleClick_EditsOnlyInSelectMode()
    {
        _editor.SetBlock(1, 1, Lifeline.Start(new ObjectInfo("A", "a")));
        _dialogs.ObjectInfoAnswer = new ObjectInfo("B", "b");

        var painting = WithTool(EditorTool.ActivitySingle);
        painting.CellDoubleClicked(new Point(1, 1));
        Assert.Equal(0, _dialogs.ObjectInfoAsked);

        var selecting = Create();
        selecting.CellDoubleClicked(new Point(1, 1));
        Assert.Equal(1, _dialogs.ObjectInfoAsked);
    }

    [Fact]
    public void CopyPaste_CreatesIndependentCopies()
    {
        _editor.Put(1, 1, ActivityType.Start, new Message(MessageType.ToRight, "f", ["a"]));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        p.Copy();
        Assert.True(p.HasClipboard);

        p.CellClicked(new Point(3, 3));
        p.Paste();
        p.CellClicked(new Point(4, 4));
        p.Paste();

        var first = _editor.ActivityAt(3, 3);
        var second = _editor.ActivityAt(4, 4);
        Assert.NotSame(_editor.ActivityAt(1, 1), first);
        Assert.NotSame(first, second);
        Assert.Equal(ActivityType.Start, first.Type);
        Assert.Equal("f", Assert.Single(first.Messages).Name);
        Assert.NotNull(BlockAt(1, 1));
    }

    [Fact]
    public void Cut_RemovesSource_AndPasteRestoresElsewhere()
    {
        _editor.SetBlock(1, 1, Lifeline.Start(new ObjectInfo("A", "a")));
        var p = Create();
        p.CellClicked(new Point(1, 1));

        p.Cut();
        Assert.Null(BlockAt(1, 1));

        p.CellClicked(new Point(2, 2));
        p.Paste();
        Assert.Equal(new ObjectInfo("A", "a"), Assert.IsType<Lifeline>(BlockAt(2, 2)).ObjectInfo);
    }

    [Fact]
    public void Copy_EmptyCell_KeepsPreviousClipboard()
    {
        _editor.Put(1, 1, ActivityType.Single);
        var p = Create();
        p.CellClicked(new Point(1, 1));
        p.Copy();

        p.CellClicked(new Point(4, 4));
        p.Copy();

        p.CellClicked(new Point(2, 2));
        p.Paste();
        Assert.IsType<Activity>(BlockAt(2, 2));
    }

    [Fact]
    public void Paste_WithEmptyClipboard_ShowsHint()
    {
        var p = Create();
        p.CellClicked(new Point(1, 1));
        p.Paste();

        Assert.Equal(0, _changes);
        Assert.Contains("clipboard", _view.LastText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Paste_OverBlockWithMessages_AsksWhenEnabled()
    {
        _settings.ConfirmDiscardMessages = true;
        _dialogs.ConfirmAnswer = false;
        _editor.Put(1, 1, ActivityType.Single);
        _editor.Put(2, 2, ActivityType.Single, Msg(MessageType.FromLeft));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        p.Copy();
        p.CellClicked(new Point(2, 2));

        p.Paste();

        Assert.Equal(1, _dialogs.ConfirmAsked);
        Assert.Single(_editor.ActivityAt(2, 2).Messages);
    }

    [Fact]
    public void Paste_ViolatingRules_ShowsEditorError_AndChangesNothing()
    {
        _editor.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        var p = Create();
        p.CellClicked(new Point(1, 1));
        p.Copy();
        p.CellClicked(new Point(1, 7));
        int before = _changes;

        p.Paste();

        Assert.Equal(before, _changes);
        Assert.Null(BlockAt(1, 7));
        Assert.Equal(MessageKind.Error, _view.LastKind);
    }

    [Fact]
    public void SuccessfulOperation_ClearsTheMessage()
    {
        var p = Create();
        p.Copy();
        p.SetTool(EditorTool.ActivitySingle);
        p.CellClicked(new Point(1, 1));

        Assert.Equal("", _view.LastText);
    }

    [Fact]
    public void WithoutEditor_EverythingIsIgnored()
    {
        var p = new EditingPresenter(_view, _dialogs, () => null, _settings);

        p.CellClicked(new Point(1, 1));
        p.Copy();
        p.Paste();
        p.Cut();
        p.DeleteSelected();
        p.EditSelected();
        p.MoveSelection(1, 0);

        Assert.Null(p.SelectedCell);
        Assert.Null(p.SelectedBlock);
        Assert.Empty(_view.Messages);
    }

    [Fact]
    public void Resize_DropsSelectionOutsideCanvas()
    {
        var p = Create();
        p.CellClicked(new Point(5, 7));

        p.ResizeCanvas(4, 4);
        p.Revalidate();

        Assert.Equal(4, _editor.Canvas.SizeWidth);
        Assert.Null(p.SelectedCell);
    }
}