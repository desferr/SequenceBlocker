using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DiagramEditorMessageTests
{
    [Fact]
    public void AddMessage_ToLifeline_Fails()
    {
        var e = NewEditor();
        e.SetBlock(1, 1, Lifeline.Standard());
        Assert.False(e.AddMessage(1, 1, Msg(MessageType.FromLeft)).IsSuccess);
    }

    [Fact]
    public void AddMessage_ToEmptyCell_Fails()
        => Assert.False(NewEditor().AddMessage(1, 1, Msg(MessageType.FromLeft)).IsSuccess);

    [Fact]
    public void AddMessage_SameSlot_Fails()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft));

        var r = e.AddMessage(1, 1, Msg(MessageType.AddDepthToLeft));
        Assert.False(r.IsSuccess);
        Assert.Single(e.ActivityAt(1, 1).Messages);
    }

    [Fact]
    public void AddMessage_DifferentSlots_Succeeds()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft));
        Assert.True(e.AddMessage(1, 1, Msg(MessageType.ToLeft)).IsSuccess);
        Assert.True(e.AddMessage(1, 1, Msg(MessageType.ToRight)).IsSuccess);
        Assert.Equal(3, e.ActivityAt(1, 1).Messages.Count);
    }

    [Fact]
    public void AddMessage_WithIndex_InsertsAtPosition()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft, "first"));
        e.AddMessage(1, 1, Msg(MessageType.ToLeft, "second"), index: 0);
        Assert.Equal("second", e.ActivityAt(1, 1).Messages[0].Name);
        Assert.False(e.AddMessage(1, 1, Msg(MessageType.ToRight), index: 5).IsSuccess);
    }

    [Fact]
    public void AddDepth_OnLastRow_Fails()
    {
        var e = NewEditor(4, 4);
        e.Put(1, 3, ActivityType.Start);
        Assert.False(e.AddMessage(1, 3, Msg(MessageType.AddDepth)).IsSuccess);
    }

    [Fact]
    public void AddDepth_OccupiesTopRightOfCellBelow()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start);
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.ToRight));

        Assert.False(e.AddMessage(1, 1, Msg(MessageType.AddDepth)).IsSuccess);
    }

    [Fact]
    public void ToRight_BelowAddDepth_Fails()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);

        Assert.False(e.AddMessage(1, 2, Msg(MessageType.ToRight)).IsSuccess);
    }

    [Fact]
    public void AddDepth_UpdatesDepthOfCellBelow_AndRemoveMessageRestoresIt()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start);
        e.Put(1, 2, ActivityType.Standard);

        Assert.True(e.AddMessage(1, 1, Msg(MessageType.AddDepth)).IsSuccess);
        Assert.Equal(1, e.ActivityAt(1, 2).Depth);

        var removed = e.RemoveMessage(1, 1, 0);
        Assert.True(removed.IsSuccess);
        Assert.Equal(MessageType.AddDepth, removed.Value.Type);
        Assert.Equal(0, e.ActivityAt(1, 2).Depth);
    }

    [Fact]
    public void RemovingActivity_RecalculatesCellsBelow()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        Assert.Equal(1, e.ActivityAt(1, 2).Depth);

        e.RemoveBlock(1, 1);
        Assert.Equal(0, e.ActivityAt(1, 2).Depth);
    }

    [Fact]
    public void ReplaceMessage_ReturnsOld_AndChecksSlots()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.FromLeft, "a"), Msg(MessageType.ToLeft, "b"));

        Assert.False(e.ReplaceMessage(1, 1, 0, Msg(MessageType.RemoveDepthToLeft)).IsSuccess);

        var ok = e.ReplaceMessage(1, 1, 0, Msg(MessageType.AddDepthToLeft, "c"));
        Assert.True(ok.IsSuccess);
        Assert.Equal("a", ok.Value.Name);
        Assert.Equal("c", e.ActivityAt(1, 1).Messages[0].Name);
    }

    [Fact]
    public void RemoveMessage_InvalidIndex_Fails()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start);
        Assert.False(e.RemoveMessage(1, 1, 0).IsSuccess);
    }

    [Theory]
    [InlineData(MessageType.ToRight)]
    [InlineData(MessageType.FromRight)]
    [InlineData(MessageType.Create)]
    [InlineData(MessageType.AddDepth)]
    [InlineData(MessageType.InlineToRight)]
    public void InlineSelf_BlocksItsThreeRightSlots(MessageType other)
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf));
        Assert.False(e.AddMessage(1, 1, Msg(other)).IsSuccess);
    }

    [Fact]
    public void InlineSelf_LeavesLeftSlotsFree()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf));
        Assert.True(e.AddMessage(1, 1, Msg(MessageType.FromLeft)).IsSuccess);
        Assert.True(e.AddMessage(1, 1, Msg(MessageType.ToLeft)).IsSuccess);
    }

    [Fact]
    public void InlineSelf_BlocksAddDepthComingFromAbove()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start);
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.InlineSelf));
        Assert.False(e.AddMessage(1, 1, Msg(MessageType.AddDepth)).IsSuccess);
    }

    [Fact]
    public void InlineMessages_DoNotChangeDepth()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.InlineSelf));
        e.Put(1, 2, ActivityType.End);
        Assert.Equal(0, e.ActivityAt(1, 2).Depth);
    }

    [Fact]
    public void Lifeline_TwoReceiversInTheSameSlot_Fails()
        => Assert.False(NewEditor().SetBlock(1, 1,
            Lifeline.Standard(Msg(MessageType.InlineFromLeft), Msg(MessageType.InlineFromLeft))).IsSuccess);

    [Fact]
    public void Lifeline_ReceiverBelowAddDepth_Fails_AndSoIsAddDepthAboveReceiver()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        Assert.False(e.SetBlock(1, 2, Lifeline.Standard(Msg(MessageType.InlineFromRight))).IsSuccess);

        var f = NewEditor();
        f.SetBlock(1, 2, Lifeline.Standard(Msg(MessageType.InlineFromRight)));
        f.Put(1, 1, ActivityType.Start);
        Assert.False(f.AddMessage(1, 1, Msg(MessageType.AddDepth)).IsSuccess);
    }
}