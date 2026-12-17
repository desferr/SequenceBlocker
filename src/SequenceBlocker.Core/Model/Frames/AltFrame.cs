using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Enums;
using System.Diagnostics;

namespace SequenceBlocker.Core.Model.Frames;

public sealed class AltFrame : Frame
{
    private int[] _delimiters = [];
    private string[] _conditions = [];

    public override FrameKind FrameType => FrameKind.Alt;
    public int CondAmount => _conditions.Length;
    public IReadOnlyList<int> Delimiters => _delimiters;
    public IReadOnlyList<string> Conditions => _conditions;

    public AltFrame(Cell fromCell, Cell toCell, IEnumerable<int> delimiters, IEnumerable<string> conditions) : base(fromCell, toCell)
    {
        SetSegments(delimiters, conditions);
    }
    public void SetSegments(IEnumerable<int> delimiters, IEnumerable<string> conditions)
    {
        var d = Guard.NotNull(delimiters, nameof(delimiters)).ToArray();
        var c = Guard.NotNull(conditions, nameof(conditions)).Select(s => (s ?? string.Empty).Trim()).ToArray();
        ValidateSegments(RowCount, d, c);
        _delimiters = d;
        _conditions = c;
    }
    protected override void OnBoundsChanging(Cell newFrom, Cell newTo) => ValidateSegments(newTo.PosY - newFrom.PosY + 1, _delimiters, _conditions);
    private static void ValidateSegments(int rowCount, int[] delimiters, string[] conditions)
    {
        if (conditions.Length < 2) throw new ArgumentException("AltFrame must contain at least two conditional segments.");
        if (delimiters.Length != conditions.Length - 1) throw new ArgumentException("The number of delimiters must be one less than the number of conditions.");
        int previous = 0;
        foreach (int d in delimiters)
        {
            if (d <= previous || d > rowCount - 1) throw new ArgumentException($"Segments boundaries must be strictly increasing and lie in the range 1...{rowCount - 1}.");
            previous = d;
        }
    }

    internal override string? CheckBounds(Cell newFrom, Cell newTo)
    {
        int rows = newTo.PosY - newFrom.PosY + 1;
        return Delimiters[^1] > rows - 1 ? $"AltFrame contains {_conditions.Length} segments, and they do not fit into {rows} row(s)." : null;
    }
}