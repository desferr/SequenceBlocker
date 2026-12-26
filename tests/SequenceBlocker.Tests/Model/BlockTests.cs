using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Tests.Model;

public class BlockTests
{
    private static readonly ObjectInfo Info = new("Order", "o1");

    [Theory]
    [InlineData(LifelineType.Start)]
    [InlineData(LifelineType.Newborn)]
    public void Lifeline_StartAndNewborn_RequireObjectInfo(LifelineType type)
        => Assert.Throws<ArgumentException>(() => new Lifeline(type));

    [Theory]
    [InlineData(LifelineType.Standard)]
    [InlineData(LifelineType.End)]
    public void Lifeline_StandardAndEnd_ForbidObjectInfo(LifelineType type)
        => Assert.Throws<ArgumentException>(() => new Lifeline(type, Info));

    [Fact]
    public void Lifeline_Factories_ProduceCorrectTypes()
    {
        Assert.Equal(LifelineType.Start, Lifeline.Start(Info).Type);
        Assert.Equal(LifelineType.Standard, Lifeline.Standard().Type);
        Assert.Null(Lifeline.End().ObjectInfo);
        Assert.Equal(BlockKind.Lifeline, Lifeline.Standard().BlockType);
    }

    [Fact]
    public void Activity_NegativeDepth_Throws()
        => Assert.ThrowsAny<ArgumentException>(() => new Activity(ActivityType.Start, depth: -1));

    [Fact]
    public void Activity_UndefinedType_Throws()
        => Assert.ThrowsAny<ArgumentException>(() => new Activity((ActivityType)99));

    [Fact]
    public void Activity_Messages_AddRemoveReplace()
    {
        var a = new Activity(ActivityType.Standard);
        var m1 = new Message(MessageType.FromLeft, "run");
        var m2 = new Message(MessageType.ToLeft, "result");

        a.AddMessage(m1);
        a.InsertMessage(0, m2);
        Assert.Same(m2, a.Messages[0]);
        Assert.True(a.HasMessage(MessageType.FromLeft));

        a.RemoveMessage(m2);
        Assert.Single(a.Messages);
        Assert.False(a.HasMessage(MessageType.ToLeft));
    }

    [Fact]
    public void ObjectInfo_BlankClass_Throws()
        => Assert.Throws<ArgumentException>(() => new ObjectInfo("  ", "x"));

    [Fact]
    public void ObjectInfo_HasValueEquality()
        => Assert.Equal(new ObjectInfo("A", "b"), new ObjectInfo(" A ", "b"));

    [Theory]
    [InlineData(LifelineType.Standard)]
    [InlineData(LifelineType.End)]
    public void Lifeline_StandardAndEnd_AcceptReceivers(LifelineType type)
    {
        var l = new Lifeline(type, null, [new Message(MessageType.InlineFromLeft)]);
        Assert.Single(l.Messages);
    }

    [Theory]
    [InlineData(LifelineType.Start)]
    [InlineData(LifelineType.Newborn)]
    public void Lifeline_StartAndNewborn_RejectMessages(LifelineType type)
        => Assert.Throws<ArgumentException>(() =>
            new Lifeline(type, Info, [new Message(MessageType.InlineFromLeft)]));

    [Fact]
    public void Lifeline_RejectsSourcesAndOrdinaryMessages()
    {
        Assert.Throws<ArgumentException>(() => Lifeline.Standard(new Message(MessageType.InlineToRight, "m")));
        Assert.Throws<ArgumentException>(() => Lifeline.End(new Message(MessageType.FromLeft, "m")));
    }

    [Fact]
    public void Clone_Activity_IsIndependent_KeepsTypeAndMessages_ResetsDepth()
    {
        var original = new Activity(ActivityType.End, 3, [new Message(MessageType.FromLeft, "f")]);
        var copy = Assert.IsType<Activity>(original.Clone());

        Assert.NotSame(original, copy);
        Assert.Equal(ActivityType.End, copy.Type);
        Assert.Equal(0, copy.Depth);
        Assert.Equal("f", Assert.Single(copy.Messages).Name);
    }

    [Fact]
    public void Clone_Lifeline_KeepsObjectInfoAndReceivers()
    {
        var original = new Lifeline(LifelineType.Standard, null, [new Message(MessageType.InlineFromLeft)]);
        var copy = Assert.IsType<Lifeline>(original.Clone());
        Assert.NotSame(original, copy);
        Assert.Single(copy.Messages);

        var start = Lifeline.Start(Info);
        Assert.Equal(Info, Assert.IsType<Lifeline>(start.Clone()).ObjectInfo);
    }
}