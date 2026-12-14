using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Frames;

public sealed class RefFrame : Frame
{
    private string _name;

    public override FrameKind FrameType => FrameKind.Ref;
    public string Name
    {
        get => _name;
        set => _name = Guard.NotBlank(value, nameof(value));
    }
    public string? CalledBy { get; set; }
    public IReadOnlyList<string>? Arguments { get; set; }
    public string? Result { get; set; }

    public RefFrame(Cell fromCell, Cell toCell, string name, string? calledBy = null, IEnumerable<string>? arguments = null, string? result = null) : base(fromCell, toCell)
    {
        _name = Guard.NotBlank(name, nameof(name));
        CalledBy = calledBy;
        Arguments = arguments?.ToArray();
        Result = result;
    }
}