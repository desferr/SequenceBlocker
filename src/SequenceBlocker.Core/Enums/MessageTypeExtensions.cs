namespace SequenceBlocker.Core.Enums;

public static class MessageTypeExtensions
{
    private static readonly MessageSlot[] SelfLoopSlots = [MessageSlot.TopRight, MessageSlot.BottomRight, MessageSlot.CenterRight];
    public static bool IsDashed(this MessageType type) => type is MessageType.ToLeft or MessageType.FromRight or MessageType.RemoveDepth or MessageType.RemoveDepthFromRight or MessageType.RemoveDepthToLeft or MessageType.Create;
    public static MessageSlot GetSlot(this MessageType type) => type switch
    {
        MessageType.FromLeft or MessageType.AddDepthToLeft or MessageType.InlineToLeft or MessageType.InlineFromLeft => MessageSlot.TopLeft,
        MessageType.ToLeft or MessageType.RemoveDepthToLeft => MessageSlot.BottomLeft,
        MessageType.ToRight or MessageType.AddDepthFromRight or MessageType.InlineToRight or MessageType.InlineFromRight or MessageType.InlineSelf => MessageSlot.TopRight,
        MessageType.FromRight or MessageType.RemoveDepthFromRight or MessageType.AddDepth or MessageType.RemoveDepth => MessageSlot.BottomRight,
        MessageType.Create => MessageSlot.CenterRight,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown message type.")
    };
    public static MessageSlot? GetSlotInCellBelow(this MessageType type) => type is MessageType.AddDepth or MessageType.RemoveDepth ? MessageSlot.TopRight : null;
    public static bool IsCall(this MessageType type) => type is MessageType.FromLeft or MessageType.ToRight or MessageType.AddDepth or MessageType.AddDepthFromRight or MessageType.AddDepthToLeft or MessageType.InlineToRight or MessageType.InlineToLeft or MessageType.InlineSelf or MessageType.InlineFromLeft or MessageType.InlineFromRight;
    public static IReadOnlyList<MessageSlot> GetSlots(this MessageType type) => type == MessageType.InlineSelf ? SelfLoopSlots : new[] { type.GetSlot() };
    public static bool IsInlineSource(this MessageType type) => type is MessageType.InlineToRight or MessageType.InlineToLeft or MessageType.InlineSelf;
    public static bool IsInlineReceiver(this MessageType type) => type is MessageType.InlineFromLeft or MessageType.InlineFromRight;
}