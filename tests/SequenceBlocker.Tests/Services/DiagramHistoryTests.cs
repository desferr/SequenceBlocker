using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DiagramHistoryTests
{
    [Fact]
    public void UndoRedo_WalkThroughStates_AndNewChangeDropsRedo()
    {
        var e = NewEditor();
        var history = new DiagramHistory(e.Diagram);
        history.Record(e.Diagram);
        Assert.False(history.CanUndo);

        e.Put(1, 1, ActivityType.Single);
        history.Record(e.Diagram);

        Assert.True(history.Undo().Value.Canvas.GetCell(1, 1).IsEmpty);
        Assert.False(history.Redo().Value.Canvas.GetCell(1, 1).IsEmpty);

        history.Undo();
        e.Put(2, 2, ActivityType.Single);
        history.Record(e.Diagram);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void Depth_IsLimited()
    {
        var e = NewEditor();
        var history = new DiagramHistory(e.Diagram, () => 2);
        for (int x = 0; x < 4; x++)
        {
            e.Put(x, 1, ActivityType.Single);
            history.Record(e.Diagram);
        }

        Assert.True(history.Undo().IsSuccess);
        Assert.True(history.Undo().IsSuccess);
        Assert.False(history.CanUndo);
    }
}