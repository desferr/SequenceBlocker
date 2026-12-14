using SequenceBlocker.Core.Common;

namespace SequenceBlocker.Core.Model.Blocks;

public sealed record ObjectInfo
{ 
    public string Class { get;  }
    public string Name { get; }
    public ObjectInfo(string @class, string name)
    {
        Class = Guard.NotBlank(@class, nameof(@class));
        Name = (Guard.NotNull(name, nameof(name))).Trim();
    }
}