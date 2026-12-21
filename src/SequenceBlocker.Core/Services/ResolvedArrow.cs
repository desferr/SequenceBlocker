using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Core.Services;

public readonly record struct ArrowEnd(int X, int Y, MessageSlot Slot, RefFrame? OnRef = null);

public sealed record ResolvedArrow(MessageType Type, ArrowDirection Direction, ArrowEnd? Source, ArrowEnd? Target, bool IsDashed, string Text)
{
    public bool IsOpenEnded => Source is null || Target is null;
}

public sealed record MessageIssue(int X, int Y, string Description);

public sealed record MessageResolution(IReadOnlyList<ResolvedArrow> Arrows, IReadOnlyList<MessageIssue> Issues);