using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Serialization;

internal static class SampleDiagram
{
    public const int NonEmptyCells = 12;
    public const int FrameCountWithMain = 6;

    public static Diagram Build()
    {
        var e = NewEditor(8, 12);
        e.Diagram.Description = "Пример для тестов сериализации";

        e.SetBlock(0, 1, Lifeline.Start(new ObjectInfo("Client", "c")));
        e.SetBlock(3, 1, Lifeline.Start(new ObjectInfo("Server", "")));

        e.Put(0, 2, ActivityType.Start, new Message(MessageType.ToRight, "login", ["u", "p"]));
        e.Put(3, 2, ActivityType.Start, new Message(MessageType.FromLeft, "login", ["u", "p"]));
        e.Put(3, 3, ActivityType.Standard, Msg(MessageType.AddDepth, "check"));
        e.Put(3, 4, ActivityType.Standard, Msg(MessageType.RemoveDepth, "ok"));
        e.Put(3, 5, ActivityType.End, Msg(MessageType.ToLeft, "token"));
        e.Put(0, 5, ActivityType.End, Msg(MessageType.FromRight, "token"));

        e.SetBlock(1, 6, Lifeline.Standard());
        e.SetBlock(2, 6, Lifeline.End());
        e.Put(0, 7, ActivityType.Standard, new Message(MessageType.Create));
        e.SetBlock(5, 7, Lifeline.Newborn(new ObjectInfo("Log", "l")));

        AddFrame(e, new LoopFrame(e.C(0, 2), e.C(4, 6), "i < n"));
        AddFrame(e, new AltFrame(e.C(1, 3), e.C(4, 5), [1, 2], ["a > 0", "a < 0", ""]));
        AddFrame(e, new OptFrame(e.C(0, 8), e.C(3, 9), "x > 0"));
        AddFrame(e, new BreakFrame(e.C(5, 8), e.C(7, 9), "done"));
        AddFrame(e, new RefFrame(e.C(0, 10), e.C(7, 10), "audit", "Client", ["u"], "bool"));

        var main = e.Canvas.MainFrame!;
        main.Name = "login";
        main.CalledBy = "Client";
        main.ResultType = "bool";
        main.SetArguments([new Argument("u", "string"), new Argument("p", "string")]);

        return e.Diagram;
    }

    private static void AddFrame(DiagramEditor e, Frame frame)
    {
        var r = e.AddFrame(frame);
        Assert.True(r.IsSuccess, r.Error);
    }
}