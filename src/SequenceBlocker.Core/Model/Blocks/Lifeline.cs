using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Blocks;

public sealed class Lifeline : Block
{
    public override BlockKind BlockType => BlockKind.Lifeline;
    public LifelineType Type { get; }
    public ObjectInfo? ObjectInfo { get; }
    public IReadOnlyList<Message> Messages { get; }

    public Lifeline(LifelineType type, ObjectInfo? objectInfo = null, IReadOnlyList<Message>? messages = null)
    {
        Type = Guard.Defined(type, nameof(type));

        bool needsInfo = type is LifelineType.Start or LifelineType.Newborn;
        if (needsInfo && objectInfo is null) throw new ArgumentException($"For a lifeline of type {type}, an object description is required.", nameof(objectInfo));
        if (!needsInfo && objectInfo is not null) throw new ArgumentException($"For a lifeline of type {type}, an object description is not required.", nameof(objectInfo));
        ObjectInfo = objectInfo;

        var list = (messages ?? Array.Empty<Message>()).ToArray();
        if (list.Length > 0)
        {
            if (needsInfo) throw new ArgumentException($"Messages are not permitted on a lifeline of type {type}: an object rectangle is located there.", nameof(messages));
            foreach (var m in list)
            {
                if (m is null) throw new ArgumentException("Messages cannot be null.", nameof(messages));
                if (!m.Type.IsInlineReceiver()) throw new ArgumentException($"Only call receivers (InlineFromLeft, InlineFromRight) are permitted on a lifeline, not {m.Type}.", nameof(messages));
            }
        }
        Messages = Array.AsReadOnly(list);
    }

    public static Lifeline Start(ObjectInfo info) => new(LifelineType.Start, info);
    public static Lifeline Newborn(ObjectInfo info) => new(LifelineType.Newborn, info);
    public static Lifeline Standard(params Message[] messages) => new(LifelineType.Standard, null, messages);
    public static Lifeline End(params Message[] messages) => new(LifelineType.End, null, messages);
}