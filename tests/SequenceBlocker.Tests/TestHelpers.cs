using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Tests;

internal static class TestHelpers
{
    public static DiagramEditor NewEditor(int width = 6, int height = 8) => new(Diagram.CreateEmpty("Test", width, height));
    public static Message Msg(MessageType type, string name = "m") => new(type, name);

    public static void Put(this DiagramEditor e, int x, int y, ActivityType type, params Message[] messages)
    {
        var r = e.SetBlock(x, y, new Activity(type, 0, messages));
        Assert.True(r.IsSuccess, r.Error);
    }

    public static Activity ActivityAt(this DiagramEditor e, int x, int y) => (Activity)e.Canvas.GetCell(x, y).Block!;
    public static Cell C(this DiagramEditor e, int x, int y) => e.Canvas.GetCell(x, y);
}