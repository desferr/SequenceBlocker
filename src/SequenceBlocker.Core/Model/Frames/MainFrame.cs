using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;

namespace SequenceBlocker.Core.Model.Frames;

public sealed class MainFrame : Frame
{
    private string _name;
    private string _calledBy;
    private string _resultType;
    private Argument[] _arguments;

    public override FrameKind FrameType => FrameKind.Main;
    public string Name
    {
        get => _name;
        set => _name = Guard.NotBlank(value, nameof(value));
    }
    public string CalledBy
    {
        get => _calledBy;
        set => _calledBy = (Guard.NotNull(value, nameof(value))).Trim();
    }
    public string ResultType
    {
        get => _resultType;
        set => _resultType = (Guard.NotNull(value, nameof(value))).Trim();
    }
    public IReadOnlyList<Argument> Arguments => _arguments;

    public MainFrame(Cell fromCell, Cell toCell, string name, string calledBy = "", IEnumerable<Argument>? arguments = null, string resultType = "") : base(fromCell, toCell)
    {
        _name = Guard.NotBlank(name, nameof(name));
        _calledBy = (Guard.NotNull(calledBy, nameof(calledBy))).Trim();
        _resultType = (Guard.NotNull(resultType, nameof(resultType))).Trim();
        _arguments = [];
        SetArguments(arguments ?? []);
    }
    public void SetArguments(IEnumerable<Argument> arguments)
    {
        var copy = Guard.NotNull(arguments, nameof(arguments)).ToArray();
        if (copy.Any(a => a is null)) throw new ArgumentException("Arguments cannot be null.", nameof(arguments));
        _arguments = copy;
    }
}