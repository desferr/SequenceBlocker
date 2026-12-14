using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Blocks;

public abstract class Block
{ 
    public abstract BlockKind BlockType { get; }
}