using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model;

public sealed class Message
{
    public const string CreateName = "new";
    public MessageType Type { get; }
    public string Name { get; }
    public IReadOnlyList<string> Arguments { get; }
    public string? ResultVariable { get; }

    public Message(MessageType type, string? name = null, IEnumerable<string>? arguments = null, string? resultVariable = null)
    {
        Type = Guard.Defined(type, nameof(type));

        string? variable = string.IsNullOrWhiteSpace(resultVariable) ? null : resultVariable.Trim();
        if (variable is not null && !type.IsInlineSource()) throw new ArgumentException($"The result variable is only applicable to inline messages, not to {type}.", nameof(resultVariable));
        ResultVariable = variable;

        if (type.IsInlineReceiver())
        {
            Name = string.Empty;
            Arguments = Array.AsReadOnly(Array.Empty<string>());
            return;
        }

        if (type == MessageType.Create) Name = CreateName;
        else if (type.IsInlineSource()) Name = Guard.NotBlank(name, nameof(name));
        else Name = (name ?? string.Empty).Trim();

        var args = (arguments ?? Array.Empty<string>()).ToArray();
        if (args.Any(a => a is null)) throw new ArgumentException("Arguments cannot be null.", nameof(arguments));
        Arguments = Array.AsReadOnly(args);
    }
}