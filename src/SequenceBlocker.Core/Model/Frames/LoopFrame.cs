using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Frames;

public sealed class LoopFrame : Frame
{
    private string _condition;
    public override FrameKind FrameType => FrameKind.Loop;
    public string Condition
    {
        get => _condition;
        set => _condition = Guard.NotBlank(value, nameof(value));
    }

    public LoopFrame(Cell fromCell, Cell toCell, string condition) : base(fromCell, toCell)
    {
        _condition = Guard.NotBlank(condition, nameof(condition));
    }
}