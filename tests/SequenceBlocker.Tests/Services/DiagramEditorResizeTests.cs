using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Frames;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DiagramEditorResizeTests
{
    [Fact]
    public void Grow_KeepsCellObjects_AndMainFrameFollows()
    {
        var e = NewEditor(4, 4);
        var cell = e.C(2, 2);

        Assert.True(e.Resize(6, 7).IsSuccess);

        Assert.Same(cell, e.C(2, 2));
        Assert.Equal(42, e.Canvas.Cells.Count);
        Assert.Same(e.C(5, 6), e.Canvas.MainFrame!.ToCell);
    }

    [Fact]
    public void Shrink_EmptyArea_Succeeds_AndMainFrameFollows()
    {
        var e = NewEditor(6, 8);
        Assert.True(e.Resize(4, 5).IsSuccess);
        Assert.Equal(20, e.Canvas.Cells.Count);
        Assert.Same(e.C(3, 4), e.Canvas.MainFrame!.ToCell);
    }

    [Fact]
    public void Shrink_WithBlockInCutArea_Fails_AndKeepsSize()
    {
        var e = NewEditor(6, 8);
        e.Put(5, 1, ActivityType.Start);

        Assert.False(e.Resize(4, 8).IsSuccess);
        Assert.Equal(6, e.Canvas.SizeWidth);
    }

    [Fact]
    public void Shrink_ThatLeavesNoRoomBelowFrame_Fails()
    {
        var e = NewEditor(6, 8);
        e.AddFrame(new LoopFrame(e.C(1, 1), e.C(2, 5), "c"));

        Assert.False(e.Resize(6, 6).IsSuccess);
        Assert.True(e.Resize(6, 7).IsSuccess);
    }

    [Fact]
    public void Shrink_MakingSelfCallCellTheLastRow_Fails()
    {
        var e = NewEditor(6, 8);
        e.Put(1, 3, ActivityType.Start, Msg(MessageType.AddDepth));
        Assert.False(e.Resize(6, 4).IsSuccess);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(6, 8)]
    public void Resize_InvalidOrSameSize_Fails(int w, int h)
        => Assert.False(NewEditor(6, 8).Resize(w, h).IsSuccess);
}