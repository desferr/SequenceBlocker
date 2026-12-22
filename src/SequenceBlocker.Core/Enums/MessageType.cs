namespace SequenceBlocker.Core.Enums;

public enum MessageType
{
    FromLeft,
    ToLeft,
    ToRight,
    FromRight,
    AddDepth,
    RemoveDepth,
    AddDepthFromRight,
    AddDepthToLeft,
    RemoveDepthFromRight,
    RemoveDepthToLeft,
    Create,
    InlineToRight,
    InlineFromLeft,
    InlineToLeft,
    InlineFromRight,
    InlineSelf
}