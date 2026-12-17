using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Tests.Services;

public class MessageSlotsTests
{
    [Theory]
    [InlineData(MessageType.FromLeft, MessageSlot.TopLeft)]
    [InlineData(MessageType.AddDepthToLeft, MessageSlot.TopLeft)]
    [InlineData(MessageType.ToLeft, MessageSlot.BottomLeft)]
    [InlineData(MessageType.RemoveDepthToLeft, MessageSlot.BottomLeft)]
    [InlineData(MessageType.ToRight, MessageSlot.TopRight)]
    [InlineData(MessageType.AddDepthFromRight, MessageSlot.TopRight)]
    [InlineData(MessageType.FromRight, MessageSlot.BottomRight)]
    [InlineData(MessageType.RemoveDepthFromRight, MessageSlot.BottomRight)]
    [InlineData(MessageType.AddDepth, MessageSlot.BottomRight)]
    [InlineData(MessageType.RemoveDepth, MessageSlot.BottomRight)]
    [InlineData(MessageType.Create, MessageSlot.CenterRight)]
    public void GetSlot_MatchesSpecification(MessageType type, MessageSlot expected)
        => Assert.Equal(expected, type.GetSlot());

    [Fact]
    public void EveryMessageTypeHasSlot()
    {
        foreach (var type in Enum.GetValues<MessageType>())
            type.GetSlot();
    }

    [Theory]
    [InlineData(MessageType.AddDepth)]
    [InlineData(MessageType.RemoveDepth)]
    public void SelfCalls_ArriveInTopRightOfCellBelow(MessageType type)
        => Assert.Equal(MessageSlot.TopRight, type.GetSlotInCellBelow());

    [Theory]
    [InlineData(MessageType.FromLeft)]
    [InlineData(MessageType.AddDepthFromRight)]
    [InlineData(MessageType.Create)]
    public void OtherTypes_DoNotReachCellBelow(MessageType type)
        => Assert.Null(type.GetSlotInCellBelow());
}