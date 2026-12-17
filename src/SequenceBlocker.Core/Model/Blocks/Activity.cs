using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Blocks;

public sealed class Activity : Block
{
    private ActivityType _type;
    private int _depth;
    private readonly List<Message> _messages = new();

    public override BlockKind BlockType => BlockKind.Activity;
    public ActivityType Type
    {
        get => _type;
        internal set => _type = Guard.Defined(value, nameof(value));
    }
    public int Depth
    {
        get => _depth;
        internal set => _depth = Guard.NonNegative(value, nameof(value));
    }
    public IReadOnlyList<Message> Messages => _messages;

    public Activity(ActivityType type, int depth = 0, IEnumerable<Message>? messages = null)
    {
        Type = type;
        Depth = depth;
        if (messages is not null) foreach (var m in messages) AddMessage(m);
    }

    internal void AddMessage(Message message) => _messages.Add(Guard.NotNull(message, nameof(message)));
    internal void InsertMessage(int index, Message message) => _messages.Insert(index, Guard.NotNull(message, nameof(message)));
    internal bool RemoveMessage(Message message) => _messages.Remove(message);
    internal void RemoveMessageAt(int index) => _messages.RemoveAt(index);
    internal void ReplaceMessage(int index, Message message) => _messages[index] = Guard.NotNull(message, nameof(message));
    public bool HasMessage(MessageType type) => _messages.Any(m => m.Type == type);
}