using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DiagramEditorBlockTests
{
    [Fact]
    public void SetBlock_OutOfBounds_Fails()
    {
        var e = NewEditor(4, 4);
        var r = e.SetBlock(4, 0, new Activity(ActivityType.Start));
        Assert.False(r.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(r.Error));
    }

    [Fact]
    public void SetBlock_ReturnsPreviousBlock()
    {
        var e = NewEditor();
        var first = new Activity(ActivityType.Start);
        var second = new Activity(ActivityType.Standard);

        Assert.Null(e.SetBlock(1, 1, first).Value);
        Assert.Same(first, e.SetBlock(1, 1, second).Value);
        Assert.Same(second, e.C(1, 1).Block);
    }

    [Fact]
    public void SetBlock_SameBlockInTwoCells_Fails()
    {
        var e = NewEditor();
        var a = new Activity(ActivityType.Start);
        Assert.True(e.SetBlock(1, 1, a).IsSuccess);
        Assert.False(e.SetBlock(2, 1, a).IsSuccess);
    }

    [Fact]
    public void SetBlock_ActivityWithConflictingMessages_Fails()
    {
        var e = NewEditor();
        var a = new Activity(ActivityType.Start, 0,
            [Msg(MessageType.FromLeft), Msg(MessageType.AddDepthToLeft)]);
        Assert.False(e.SetBlock(1, 1, a).IsSuccess);
    }

    [Fact]
    public void RemoveBlock_ReturnsRemovedAndClearsCell()
    {
        var e = NewEditor();
        var lifeline = Lifeline.Standard();
        e.SetBlock(1, 1, lifeline);

        var r = e.RemoveBlock(1, 1);
        Assert.True(r.IsSuccess);
        Assert.Same(lifeline, r.Value);
        Assert.True(e.C(1, 1).IsEmpty);
    }

    [Fact]
    public void RemoveBlock_EmptyCell_Fails()
        => Assert.False(NewEditor().RemoveBlock(1, 1).IsSuccess);

    [Fact]
    public void Changed_RaisedOncePerSuccessfulOperation_NotOnFailure()
    {
        var e = NewEditor();
        int count = 0;
        e.Changed += (_, _) => count++;

        e.SetBlock(1, 1, new Activity(ActivityType.Start));
        Assert.Equal(1, count);

        e.SetBlock(99, 99, new Activity(ActivityType.Start));
        e.RemoveBlock(3, 3);
        Assert.Equal(1, count);
    }

    [Fact]
    public void CanSetBlock_DoesNotChangeAnything()
    {
        var e = NewEditor();
        int count = 0;
        e.Changed += (_, _) => count++;

        Assert.True(e.CanSetBlock(1, 1, new Activity(ActivityType.Start)).IsSuccess);
        Assert.True(e.C(1, 1).IsEmpty);
        Assert.Equal(0, count);
    }

    [Fact]
    public void SetInfo_RenamesDiagramAndDefaultHeader_OnlyWhenChanged()
    {
        var e = NewEditor();
        int count = 0;
        e.Changed += (_, _) => count++;

        Assert.True(e.SetInfo("Order", "text").IsSuccess);
        Assert.Equal("Order", e.Canvas.MainFrame!.Name);
        Assert.True(e.SetInfo("Order", "text").IsSuccess);
        Assert.Equal(1, count);
        Assert.False(e.SetInfo("  ", "").IsSuccess);
        Assert.Equal("Order", e.Diagram.Name);
    }
}