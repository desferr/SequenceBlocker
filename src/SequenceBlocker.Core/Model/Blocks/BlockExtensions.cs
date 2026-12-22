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
}