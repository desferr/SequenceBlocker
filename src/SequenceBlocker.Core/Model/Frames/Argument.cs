using SequenceBlocker.Core.Common;

namespace SequenceBlocker.Core.Model.Frames;

public sealed record Argument
{ 
    public string Name { get; }
    public string Type { get; }

    public Argument(string name, string type)
    {
        Name = Guard.NotBlank(name, nameof(name));
        Type = Guard.NotBlank(type, nameof(type));
    }
}