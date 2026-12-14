using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model;

public sealed class Message
{
    public const string CreateName = "new";
    public MessageType Type { get; }
    public string Name { get; }
    public IReadOnlyList<string> Arguments { get; }

    public Message(MessageType type, string? name = null, IEnumerable<string>? arguments = null)
    {
        Type = Guard.Defined(type, nameof(type));
        Name = type == MessageType.Create ? CreateName : (name ?? string.Empty).Trim();

        var args = (arguments ?? Array.Empty<string>()).ToArray();
        if (args.Any(a => a is null)) throw new ArgumentException("Arguments cannot be null.", nameof(arguments));
        Arguments = Array.AsReadOnly(args);
    }
}