using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Blocks;

public sealed class Lifeline : Block
{
    public override BlockKind BlockType => BlockKind.Lifeline;
    public LifelineType Type { get; }
    public ObjectInfo? ObjectInfo { get; }

    public Lifeline(LifelineType type, ObjectInfo? objectInfo = null)
    {
        Type = Guard.Defined(type, nameof(type));

        bool needsInfo = type is LifelineType.Start or LifelineType.Newborn;
        if (needsInfo && objectInfo is null) throw new ArgumentException($"For a lifeline of type {type}, an object description is required.", nameof(objectInfo));
        if (!needsInfo && objectInfo is not null) throw new ArgumentException($"For a lifeline of type {type}, an object description is not required.", nameof(objectInfo));
        ObjectInfo = objectInfo;
    }

    public static Lifeline Start(ObjectInfo info) => new(LifelineType.Start, info);
    public static Lifeline Newborn(ObjectInfo info) => new(LifelineType.Newborn, info);
    public static Lifeline Standard() => new(LifelineType.Standard);
    public static Lifeline End() => new(LifelineType.End);
}