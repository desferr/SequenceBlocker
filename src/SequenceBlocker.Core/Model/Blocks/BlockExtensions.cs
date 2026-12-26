namespace SequenceBlocker.Core.Model.Blocks;

public static class BlockExtensions
{
    private static readonly IReadOnlyList<Message> NoMessages = Array.Empty<Message>();
    public static IReadOnlyList<Message> MessagesOrEmpty(this Block? block) => block switch
    {
        Activity a => a.Messages,
        Lifeline l => l.Messages,
        _ => NoMessages
    };
    public static Block Clone(this Block block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return block switch
        {
            Activity a => new Activity(a.Type, 0, a.Messages),
            Lifeline l => new Lifeline(l.Type, l.ObjectInfo, l.Messages),
            _ => throw new NotSupportedException($"Block kind {block.BlockType} cannot be cloned.")
        };
    }
}