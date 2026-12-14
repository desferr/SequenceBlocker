namespace SequenceBlocker.Core.Enums;

public static class MessageTypeExtensions
{
    public static bool IsDashed(this MessageType type) => type is MessageType.ToLeft or MessageType.FromRight or MessageType.RemoveDepth or MessageType.RemoveDepthFromRight or MessageType.RemoveDepthToLeft or MessageType.Create;
}