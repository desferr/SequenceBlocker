using SequenceBlocker.App.Interfaces;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.App.Presenters;

public sealed class FramePresenter(IEditorView view, EditingPresenter editing, Func<DiagramEditor?> getEditor)
{
    public void Create(FrameKind kind, Rectangle area)
    {
        if (getEditor() is not { } editor) return;
        var from = editor.Canvas.TryGetCell(area.X, area.Y);
        var to = editor.Canvas.TryGetCell(area.Right - 1, area.Bottom - 1);
        if (from is null || to is null) return;
        if (kind == FrameKind.Alt && area.Height < 2)
        {
            Report("An alt frame needs at least 2 rows.");
            return;
        }

        Frame frame = kind switch
        {
            FrameKind.Opt => new OptFrame(from, to, editing.Settings.Editor.Condition),
            FrameKind.Loop => new LoopFrame(from, to, editing.Settings.Editor.Condition),
            FrameKind.Break => new BreakFrame(from, to, editing.Settings.Editor.Condition),
            FrameKind.Ref => new RefFrame(from, to, editing.Settings.Editor.MethodName),
            FrameKind.Alt => new AltFrame(from, to, [area.Height / 2], [editing.Settings.Editor.Condition, ""]),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        var result = editor.AddFrame(frame);
        Report(result.Error);
        if (result.IsSuccess) editing.SelectFrame(frame);
    }

    public void SetCondition(Frame frame, string condition) => Replace(frame, () => frame switch
    {
        OptFrame => new OptFrame(frame.FromCell, frame.ToCell, condition),
        LoopFrame => new LoopFrame(frame.FromCell, frame.ToCell, condition),
        BreakFrame => new BreakFrame(frame.FromCell, frame.ToCell, condition),
        _ => throw new ArgumentException("This frame has no condition.")
    });
    public void SetRef(RefFrame frame, string name, string calledBy, IReadOnlyList<string> arguments, string result)
    {
        var args = arguments.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
        string? caller = Blank(calledBy);
        string? value = Blank(result);
        if (frame.Name == name.Trim() && frame.CalledBy == caller && frame.Result == value && args.SequenceEqual(frame.Arguments ?? [])) return;

        Replace(frame, () => new RefFrame(frame.FromCell, frame.ToCell, name, caller, args.Count > 0 ? args : null, value));
    }
    public void SetAlt(AltFrame frame, IReadOnlyList<int> delimiters, IReadOnlyList<string> conditions)
    {
        if (frame.Delimiters.SequenceEqual(delimiters) && frame.Conditions.SequenceEqual(conditions)) return;
        Replace(frame, () => new AltFrame(frame.FromCell, frame.ToCell, delimiters, conditions));
    }

    public void AddSegment(AltFrame frame)
    {
        var delimiters = frame.Delimiters.ToList();
        var free = Enumerable.Range(1, frame.RowCount - 1).Except(delimiters).ToList();
        if (free.Count == 0)
        {
            Report("No free row for a new segment: make the frame taller.");
            return;
        }

        int row = free.Contains(delimiters[^1] + 1) ? delimiters[^1] + 1 : free[^1];
        int index = delimiters.Count(d => d < row);
        delimiters.Insert(index, row);
        var conditions = frame.Conditions.ToList();
        conditions.Insert(index + 1, "");
        SetAlt(frame, delimiters, conditions);
    }
    public void RemoveSegment(AltFrame frame, int segment)
    {
        if (frame.CondAmount <= 2)
        {
            Report("An alt frame needs at least two segments.");
            return;
        }

        if (frame.Conditions[segment].Length > 0 && !editing.ConfirmLoss($"the segment \"{frame.Conditions[segment]}\"")) return;

        var delimiters = frame.Delimiters.ToList();
        var conditions = frame.Conditions.ToList();
        delimiters.RemoveAt(Math.Max(segment - 1, 0));
        conditions.RemoveAt(segment);
        SetAlt(frame, delimiters, conditions);
    }

    public void SetBounds(Frame frame, Rectangle cells)
    {
        if (getEditor() is not { } editor) return;
        var from = editor.Canvas.TryGetCell(cells.X, cells.Y);
        var to = editor.Canvas.TryGetCell(cells.Right - 1, cells.Bottom - 1);
        if (from is null || to is null) Report("These cells are outside the canvas.");
        else if (from != frame.FromCell || to != frame.ToCell) Report(editor.SetFrameBounds(frame, from, to).Error);
    }

    public void SetMain(string name, string calledBy, IReadOnlyList<(string Name, string Type)> arguments, string resultType)
    {
        if (getEditor() is not { } editor) return;
        var args = arguments.Where(a => Blank(a.Name) is not null && Blank(a.Type) is not null).Select(a => new Argument(a.Name, a.Type)).ToList();
        Report(editor.SetMainFrame(name, calledBy, args, resultType).Error);
    }

    private void Replace(Frame old, Func<Frame> create)
    {
        if (getEditor() is not { } editor) return;
        bool selected = ReferenceEquals(editing.SelectedFrame, old);
        try
        {
            var replacement = create();
            var result = editor.ReplaceFrame(old, replacement);
            Report(result.Error);
            if (result.IsSuccess && selected) editing.SelectFrame(replacement);
        }
        catch (ArgumentException ex)
        {
            Report(ex.Message);
        }
    }

    private static string? Blank(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void Report(string? error) => view.ShowMessage(error ?? "", error is null ? MessageKind.Info : MessageKind.Error);
}