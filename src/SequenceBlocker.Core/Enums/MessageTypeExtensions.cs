namespace SequenceBlocker.Core.Enums;

public static class MessageTypeExtensions
{
    public static bool IsDashed(this MessageType type) => type is MessageType.ToLeft or MessageType.FromRight or MessageType.RemoveDepth or MessageType.RemoveDepthFromRight or MessageType.RemoveDepthToLeft or MessageType.Create;
    public static MessageSlot GetSlot(this MessageType type) => type switch
    {
        MessageType.FromLeft or MessageType.AddDepthToLeft => MessageSlot.TopLeft,
        MessageType.ToLeft or MessageType.RemoveDepthToLeft => MessageSlot.BottomLeft,
        MessageType.ToRight or MessageType.AddDepthFromRight => MessageSlot.TopRight,
        MessageType.FromRight or MessageType.RemoveDepthFromRight or MessageType.AddDepth or MessageType.RemoveDepth => MessageSlot.BottomRight,
        MessageType.Create => MessageSlot.CenterRight,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown message type.")
    };
    public static MessageSlot? GetSlotInCellBelow(this MessageType type) => type is MessageType.AddDepth or MessageType.RemoveDepth ? MessageSlot.TopRight : null;
    public static bool IsCall(this MessageType type) => type is MessageType.FromLeft or MessageType.ToRight or MessageType.AddDepth or MessageType.AddDepthFromRight or MessageType.AddDepthToLeft;
}