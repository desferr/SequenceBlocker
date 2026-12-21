using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Tests.Samples;

internal static class SampleHelpers
{
    private static readonly Message[] None = [];
    public static Message M(MessageType type, string name, params string[] args) => new(type, name, args);
    public static Cell CellAt(DiagramEditor e, int x, int y) => e.Canvas.GetCell(x, y);
    public static void Put(DiagramEditor e, int x, int y, Block block)
    {
        var r = e.SetBlock(x, y, block);
        if (!r.IsSuccess) throw new InvalidOperationException($"Example, cell ({x}, {y}): {r.Error}");
    }
    public static void Act(DiagramEditor e, int x, int y, ActivityType type, params Message[] messages) => Put(e, x, y, new Activity(type, 0, messages));
    public static void Lifelines(DiagramEditor e, int x, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++) Put(e, x, y, Lifeline.Standard());
    }
    public static void ActivityColumn(DiagramEditor e, int x, int y0, int y1, Dictionary<int, Message[]> messages)
    {
        for (int y = y0; y <= y1; y++)
        {
            var type = y == y0 ? ActivityType.Start : y == y1 ? ActivityType.End : ActivityType.Standard;
            Act(e, x, y, type, messages.GetValueOrDefault(y) ?? None);
        }
    }
    public static void AddFrame(DiagramEditor e, Frame frame)
    {
        var r = e.AddFrame(frame);
        if (!r.IsSuccess) throw new InvalidOperationException($"Example, frame {frame.FrameType}: {r.Error}");
    }
}