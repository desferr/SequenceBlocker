using System.Text;
using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Serialization;

namespace SequenceBlocker.Core.Services;

public sealed class DiagramHistory
{
    private readonly List<string> _states = [];
    private readonly Func<int> _depth;
    private int _index;

    public DiagramHistory(Diagram diagram, Func<int>? depth = null)
    {
        _depth = depth ?? (() => 100);
        _states.Add(Snapshot(diagram));
    }

    public string Current => _states[_index];
    public bool CanUndo => _index > 0;
    public bool CanRedo => _index < _states.Count - 1;

    public void Record(Diagram diagram)
    {
        var state = Snapshot(diagram);
        if (state == Current) return;

        _states.RemoveRange(_index + 1, _states.Count - _index - 1);
        _states.Add(state);
        while (_states.Count > Math.Max(_depth(), 1) + 1) _states.RemoveAt(0);
        _index = _states.Count - 1;
    }

    public OperationResult<Diagram> Undo() => CanUndo ? Restore(_index - 1) : OperationResult<Diagram>.Fail("Nothing to undo.");
    public OperationResult<Diagram> Redo() => CanRedo ? Restore(_index + 1) : OperationResult<Diagram>.Fail("Nothing to redo.");

    private OperationResult<Diagram> Restore(int index)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(_states[index]));
        var result = DiagramSerializer.Load(stream);
        if (result.IsSuccess) _index = index;
        return result;
    }

    private static string Snapshot(Diagram diagram)
    {
        using var stream = new MemoryStream();
        DiagramSerializer.Save(diagram, stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}