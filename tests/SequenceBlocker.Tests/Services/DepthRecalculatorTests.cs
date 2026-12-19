using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DepthRecalculatorTests
{
    [Fact]
    public void SelfCallsColumn_FromTheSpecificationExample()
    {
        var e = NewEditor(3, 8);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.AddDepth));
        e.Put(1, 3, ActivityType.Standard, Msg(MessageType.RemoveDepth));
        e.Put(1, 4, ActivityType.Standard, Msg(MessageType.RemoveDepth));
        e.Put(1, 5, ActivityType.End);

        int[] depths = [0, 1, 2, 1, 0];
        for (int i = 0; i < depths.Length; i++)
            Assert.Equal(depths[i], e.ActivityAt(1, 1 + i).Depth);

        Assert.Empty(DepthRecalculator.RecalculateColumn(e.Canvas, 1));
    }

    [Fact]
    public void AddDepthFromRight_RaisesCurrentCell_RemoveDepthFromRight_LowersFromNextCell()
    {
        var e = NewEditor(3, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepthFromRight));
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.RemoveDepthFromRight));
        e.Put(1, 3, ActivityType.End);

        Assert.Equal(1, e.ActivityAt(1, 1).Depth);
        Assert.Equal(1, e.ActivityAt(1, 2).Depth);
        Assert.Equal(0, e.ActivityAt(1, 3).Depth);
    }

    [Fact]
    public void GapInColumn_ResetsDepthAndReportsIssue()
    {
        var e = NewEditor(3, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));

        var issues = DepthRecalculator.RecalculateColumn(e.Canvas, 1);
        var issue = Assert.Single(issues);
        Assert.Equal(2, issue.Y);

        e.Put(1, 3, ActivityType.Standard);
        Assert.Equal(0, e.ActivityAt(1, 3).Depth);
    }

    [Fact]
    public void ExtraRemove_ClampsToZeroAndReportsIssue()
    {
        var e = NewEditor(3, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.RemoveDepth));
        e.Put(1, 2, ActivityType.Standard);

        Assert.Equal(0, e.ActivityAt(1, 2).Depth);
        Assert.NotEmpty(DepthRecalculator.RecalculateColumn(e.Canvas, 1));
    }

    [Fact]
    public void ColumnsAreIndependent()
    {
        var e = NewEditor(4, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        e.Put(2, 2, ActivityType.Standard);

        Assert.Equal(1, e.ActivityAt(1, 2).Depth);
        Assert.Equal(0, e.ActivityAt(2, 2).Depth);
    }
}