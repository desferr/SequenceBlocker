using System.Drawing;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.AppLogic;

public class FramePresenterTests
{
    private readonly DiagramEditor _editor = NewEditor(6, 8);
    private readonly FakeEditorView _view = new();
    private readonly EditingPresenter _editing;
    private readonly FramePresenter _frames;

    public FramePresenterTests()
    {
        _editing = new EditingPresenter(_view, new FakeEditorDialogs(), () => _editor, new UserSettings());
        _frames = new FramePresenter(_view, _editing, () => _editor);
    }

    [Fact]
    public void DraggedArea_BecomesSelectedFrame_AndCanBeDeleted()
    {
        _editing.CellClicked(new Point(3, 4));
        _editing.CellDragged(new Point(1, 1));
        Assert.Equal(new Rectangle(1, 1, 3, 4), _view.Area);

        _frames.Create(FrameKind.Opt, _view.Area!.Value);
        Assert.IsType<OptFrame>(_editing.SelectedFrame);

        _frames.SetCondition(_editing.SelectedFrame!, "x > 0");
        Assert.Equal("x > 0", Assert.IsType<OptFrame>(_editing.SelectedFrame).Condition);

        _editing.DeleteSelected();
        Assert.Single(_editor.Canvas.Frames);
    }

    [Fact]
    public void AltSegments_CanBeAddedAndRemoved()
    {
        _frames.Create(FrameKind.Alt, new Rectangle(1, 1, 3, 4));

        _frames.AddSegment((AltFrame)_editing.SelectedFrame!);
        Assert.Equal([2, 3], ((AltFrame)_editing.SelectedFrame!).Delimiters);

        _frames.RemoveSegment((AltFrame)_editing.SelectedFrame!, 0);
        Assert.Equal([3], ((AltFrame)_editing.SelectedFrame!).Delimiters);
    }

    [Fact]
    public void MainFrameFields_GoThroughTheEditor()
    {
        int changes = 0;
        _editor.Changed += (_, _) => changes++;

        _frames.SetMain("calc", "Client", [("a", "int"), ("", "")], "int");

        Assert.Single(_editor.Canvas.MainFrame!.Arguments);
        Assert.Equal(1, changes);
    }
}