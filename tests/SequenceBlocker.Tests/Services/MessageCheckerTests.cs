using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class MessageCheckerTests
{
    private static MessageResolution Resolve(DiagramEditor e) => MessageChecker.Resolve(e.Canvas);

    private static RefFrame AddRef(DiagramEditor e, int x1, int y1, int x2, int y2)
    {
        var f = new RefFrame(e.C(x1, y1), e.C(x2, y2), "calc");
        var r = e.AddFrame(f);
        Assert.True(r.IsSuccess, r.Error);
        return f;
    }

    [Fact]
    public void ToRight_FindsNearestFromLeft_SkippingEmptyLifelinesAndOtherActivities()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight, "f", ["1", "2"]));
        e.SetBlock(1, 1, Lifeline.Standard());
        e.Put(2, 1, ActivityType.Standard);
        e.Put(4, 1, ActivityType.Start, Msg(MessageType.FromLeft, "f"));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(0, 1, MessageSlot.TopRight), arrow.Source);
        Assert.Equal(new ArrowEnd(4, 1, MessageSlot.TopLeft), arrow.Target);
        Assert.Equal(ArrowDirection.Right, arrow.Direction);
        Assert.False(arrow.IsDashed);
        Assert.Equal("f(1, 2)", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void ToLeft_FindsFromRight_OnTheLeft_Dashed()
    {
        var e = NewEditor();
        e.Put(1, 2, ActivityType.End, Msg(MessageType.FromRight, "r"));
        e.Put(4, 2, ActivityType.End, new Message(MessageType.ToLeft, "r", ["ignored"]));

        var arrow = Assert.Single(Resolve(e).Arrows);
        Assert.Equal(new ArrowEnd(4, 2, MessageSlot.BottomLeft), arrow.Source);
        Assert.Equal(new ArrowEnd(1, 2, MessageSlot.BottomRight), arrow.Target);
        Assert.Equal(ArrowDirection.Left, arrow.Direction);
        Assert.True(arrow.IsDashed);
        Assert.Equal("r", arrow.Text);
    }

    [Fact]
    public void AddDepthToLeft_FindsAddDepthFromRight()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Standard, Msg(MessageType.AddDepthFromRight, "g"));
        e.Put(3, 2, ActivityType.Standard, Msg(MessageType.AddDepthToLeft, "g"));

        var arrow = Assert.Single(Resolve(e).Arrows);
        Assert.Equal(new ArrowEnd(3, 2, MessageSlot.TopLeft), arrow.Source);
        Assert.Equal(new ArrowEnd(0, 2, MessageSlot.TopRight), arrow.Target);
        Assert.Equal("g()", arrow.Text);
        Assert.False(arrow.IsDashed);
    }

    [Fact]
    public void RemoveDepthFromRight_FindsRemoveDepthToLeft_OnTheRight()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Standard, new Message(MessageType.RemoveDepthFromRight));
        e.Put(3, 3, ActivityType.Standard, new Message(MessageType.RemoveDepthToLeft));

        var arrow = Assert.Single(Resolve(e).Arrows);
        Assert.Equal(new ArrowEnd(0, 3, MessageSlot.BottomRight), arrow.Source);
        Assert.Equal(new ArrowEnd(3, 3, MessageSlot.BottomLeft), arrow.Target);
        Assert.Equal(ArrowDirection.Right, arrow.Direction);
        Assert.True(arrow.IsDashed);
        Assert.Equal("", arrow.Text);
    }

    [Fact]
    public void DifferentFamilies_DoNotPairWithEachOther()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Standard, Msg(MessageType.AddDepthFromRight));
        e.Put(3, 1, ActivityType.Standard, Msg(MessageType.ToLeft));

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);
        Assert.All(r.Arrows, a => Assert.True(a.IsOpenEnded));
        Assert.Equal(2, r.Issues.Count);
    }

    [Fact]
    public void Source_WithoutReceiver_IsOpenEndedAndReportsIssue()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.ToRight, "f"));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.NotNull(arrow.Source);
        Assert.Null(arrow.Target);
        Assert.True(arrow.IsOpenEnded);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void Receiver_WithoutSource_IsOpenEndedAndTakesTextFromReceiver()
    {
        var e = NewEditor();
        e.Put(2, 1, ActivityType.Start, Msg(MessageType.FromLeft, "f"));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Null(arrow.Source);
        Assert.Equal(new ArrowEnd(2, 1, MessageSlot.TopLeft), arrow.Target);
        Assert.Equal(ArrowDirection.Right, arrow.Direction);
        Assert.Equal("f()", arrow.Text);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void Source_DoesNotLookInOtherRows()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight));
        e.Put(3, 2, ActivityType.Start, Msg(MessageType.FromLeft));

        Assert.Equal(2, Resolve(e).Issues.Count);
    }

    [Fact]
    public void Receiver_AcceptsOnlyOneSource()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight));
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.ToRight));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.FromLeft));

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);

        var closed = Assert.Single(r.Arrows, a => !a.IsOpenEnded);
        Assert.Equal(0, closed.Source!.Value.X);
        var open = Assert.Single(r.Arrows, a => a.IsOpenEnded);
        Assert.Equal(1, open.Source!.Value.X);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void Chain_EachSourcePairsWithNearestFreeReceiver()
    {
        var e = NewEditor(7, 4);
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "a"));
        e.Put(2, 1, ActivityType.Start, Msg(MessageType.FromLeft, "a"), Msg(MessageType.ToRight, "b"));
        e.Put(5, 1, ActivityType.Start, Msg(MessageType.FromLeft, "b"));

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);
        Assert.Equal(2, r.Arrows[0].Target!.Value.X);
        Assert.Equal(5, r.Arrows[1].Target!.Value.X);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void Create_FindsNewbornLifeline_AndAlwaysSaysNew()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.Create, "ignored"));
        e.SetBlock(1, 2, Lifeline.Standard());
        e.SetBlock(3, 2, Lifeline.Newborn(new ObjectInfo("Order", "o")));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(0, 2, MessageSlot.CenterRight), arrow.Source);
        Assert.Equal(new ArrowEnd(3, 2, MessageSlot.CenterLeft), arrow.Target);
        Assert.True(arrow.IsDashed);
        Assert.Equal("new", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void Create_WithArguments_ShowsThem()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.Create, null, ["x", "y"]));
        e.SetBlock(2, 2, Lifeline.Newborn(new ObjectInfo("A", "a")));

        Assert.Equal("new(x, y)", Assert.Single(Resolve(e).Arrows).Text);
    }

    [Fact]
    public void Create_WithoutNewborn_IsOpenEnded()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.Create));
        e.SetBlock(2, 2, Lifeline.Start(new ObjectInfo("A", "a")));

        var r = Resolve(e);
        Assert.True(Assert.Single(r.Arrows).IsOpenEnded);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void Newborn_WithoutCreate_HasNoArrow_ButReportsIssue()
    {
        var e = NewEditor();
        e.SetBlock(2, 2, Lifeline.Newborn(new ObjectInfo("A", "a")));

        var r = Resolve(e);
        Assert.Empty(r.Arrows);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void TwoCreates_OneNewborn_SecondIsOpenEnded()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.Create));
        e.Put(1, 2, ActivityType.Start, new Message(MessageType.Create));
        e.SetBlock(3, 2, Lifeline.Newborn(new ObjectInfo("A", "a")));

        var r = Resolve(e);
        Assert.Single(r.Arrows, a => !a.IsOpenEnded);
        Assert.Single(r.Arrows, a => a.IsOpenEnded);
    }

    [Fact]
    public void AddDepth_GoesToTopRightOfCellBelow()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(1, 1, MessageSlot.BottomRight), arrow.Source);
        Assert.Equal(new ArrowEnd(1, 2, MessageSlot.TopRight), arrow.Target);
        Assert.Equal(ArrowDirection.Down, arrow.Direction);
        Assert.False(arrow.IsDashed);
        Assert.Equal("m()", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void RemoveDepth_IsDashedReturnWithNameOnly()
    {
        var e = NewEditor();
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 3, ActivityType.Standard, Msg(MessageType.RemoveDepth, "res"));
        e.Put(1, 4, ActivityType.End);

        var arrow = Resolve(e).Arrows.Single(a => a.Type == MessageType.RemoveDepth);
        Assert.True(arrow.IsDashed);
        Assert.Equal("res", arrow.Text);
        Assert.Equal(new ArrowEnd(1, 4, MessageSlot.TopRight), arrow.Target);
    }

    [Fact]
    public void AddDepth_WithEmptyCellBelow_StillHasTarget_AndNoDuplicateIssue()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));

        var r = Resolve(e);
        Assert.NotNull(Assert.Single(r.Arrows).Target);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void AddDepth_OnLastRow_HasNoTarget_AndReportsIssue()
    {
        var e = NewEditor(4, 4);
        e.C(1, 3).Block = new Activity(ActivityType.Start, 0, [Msg(MessageType.AddDepth)]);

        var r = Resolve(e);
        Assert.Null(Assert.Single(r.Arrows).Target);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void Text_CallWithoutArguments_HasEmptyParentheses()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "run"));
        Assert.Equal("run()", Assert.Single(Resolve(e).Arrows).Text);
    }

    [Fact]
    public void Text_CallWithoutName_IsEmpty()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight));
        Assert.Equal("", Assert.Single(Resolve(e).Arrows).Text);
    }

    [Fact]
    public void Callback_FullScenario_ResolvesAllFourArrows()
    {
        var e = NewEditor(5, 7);
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "f"));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.FromLeft, "f"));
        e.Put(0, 2, ActivityType.Standard, Msg(MessageType.AddDepthFromRight, "g"));
        e.Put(3, 2, ActivityType.Standard, Msg(MessageType.AddDepthToLeft, "g"));
        e.Put(0, 3, ActivityType.Standard, new Message(MessageType.RemoveDepthFromRight));
        e.Put(3, 3, ActivityType.Standard, new Message(MessageType.RemoveDepthToLeft));
        e.Put(0, 4, ActivityType.End, Msg(MessageType.FromRight, "r"));
        e.Put(3, 4, ActivityType.End, Msg(MessageType.ToLeft, "r"));

        var r = Resolve(e);
        Assert.Equal(
            [MessageType.ToRight, MessageType.AddDepthToLeft, MessageType.RemoveDepthFromRight, MessageType.ToLeft],
            r.Arrows.Select(a => a.Type));
        Assert.All(r.Arrows, a => Assert.False(a.IsOpenEnded));
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void Resolve_IsPure_SameResultOnRepeatedCalls()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight));
        e.Put(2, 1, ActivityType.Start, Msg(MessageType.FromLeft));

        Assert.Equal(Resolve(e).Arrows, Resolve(e).Arrows);
    }

    [Fact]
    public void CenterLeft_IsNotUsedByAnyMessageType()
    => Assert.DoesNotContain(Enum.GetValues<MessageType>(), t => t.GetSlot() == MessageSlot.CenterLeft);

    [Theory]
    [InlineData(MessageType.FromLeft, true)]
    [InlineData(MessageType.AddDepthToLeft, true)]
    [InlineData(MessageType.ToLeft, false)]
    [InlineData(MessageType.Create, false)]
    public void IsCall_MatchesSpecification(MessageType type, bool expected)
        => Assert.Equal(expected, type.IsCall());

    [Fact]
    public void ToRight_StopsAtLeftBorderOfRefFrame_InItsTopRow()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.ToRight, "calc", ["x"]));
        var rf = AddRef(e, 3, 2, 4, 3);

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(0, 2, MessageSlot.TopRight), arrow.Source);
        Assert.Equal(new ArrowEnd(3, 2, MessageSlot.TopLeft, rf), arrow.Target);
        Assert.False(arrow.IsOpenEnded);
        Assert.Equal("calc(x)", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void RefFrame_ReturnsToNearestFromRight_FromItsBottomRow()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Start, Msg(MessageType.FromRight, "res"));
        var rf = AddRef(e, 3, 2, 4, 3);

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(MessageType.FromRight, arrow.Type);
        Assert.Equal(new ArrowEnd(3, 3, MessageSlot.BottomLeft, rf), arrow.Source);
        Assert.Equal(new ArrowEnd(0, 3, MessageSlot.BottomRight), arrow.Target);
        Assert.Equal(ArrowDirection.Left, arrow.Direction);
        Assert.True(arrow.IsDashed);
        Assert.Equal("res", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void SingleRowRefFrame_TakesCallAndReturnInTheSameRow()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start,
            Msg(MessageType.ToRight, "calc"), Msg(MessageType.FromRight, "res"));
        AddRef(e, 3, 2, 4, 2);

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);
        Assert.All(r.Arrows, a => Assert.False(a.IsOpenEnded));
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void ToRight_InNonTopRowOfRef_PassesUnderTheFrame()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Start, Msg(MessageType.ToRight, "f"));
        e.Put(5, 3, ActivityType.Start, Msg(MessageType.FromLeft, "f"));
        AddRef(e, 3, 2, 4, 3);

        var arrow = Assert.Single(Resolve(e).Arrows);
        Assert.Null(arrow.Target!.Value.OnRef);
        Assert.Equal(5, arrow.Target.Value.X);
    }

    [Fact]
    public void RefFrame_AbsorbsCall_EvenIfAnActivityWithFromLeftIsHiddenUnderIt()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, Msg(MessageType.ToRight, "f"));
        e.Put(3, 2, ActivityType.Start, Msg(MessageType.FromLeft, "f"));
        var rf = AddRef(e, 3, 2, 4, 3);

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);
        Assert.Same(rf, r.Arrows.Single(a => a.Type == MessageType.ToRight).Target!.Value.OnRef);
        Assert.True(r.Arrows.Single(a => a.Type == MessageType.FromLeft).IsOpenEnded);
    }

    [Fact]
    public void RefFrame_AcceptsOnlyOneCall_SecondContinuesAndIsOpenEnded()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, Msg(MessageType.ToRight, "a"));
        e.Put(1, 2, ActivityType.Start, Msg(MessageType.ToRight, "b"));
        AddRef(e, 3, 2, 4, 3);

        var r = Resolve(e);
        Assert.Equal(0, Assert.Single(r.Arrows, a => !a.IsOpenEnded).Source!.Value.X);
        Assert.Equal(1, Assert.Single(r.Arrows, a => a.IsOpenEnded).Source!.Value.X);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void RefFrame_ReturnsOnlyOnce_ToTheNearestReceiver()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Start, Msg(MessageType.FromRight, "far"));
        e.Put(1, 3, ActivityType.Start, Msg(MessageType.FromRight, "near"));
        AddRef(e, 3, 2, 4, 3);

        var r = Resolve(e);
        Assert.Equal(1, Assert.Single(r.Arrows, a => !a.IsOpenEnded).Target!.Value.X);
        Assert.Equal(0, Assert.Single(r.Arrows, a => a.IsOpenEnded).Target!.Value.X);
    }

    [Fact]
    public void RefFrame_DoesNotStealFromRight_FromARegularToLeft()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Start, Msg(MessageType.FromRight, "r"));
        e.Put(5, 3, ActivityType.Start, Msg(MessageType.ToLeft, "r"));
        AddRef(e, 2, 2, 3, 3);

        var arrow = Assert.Single(Resolve(e).Arrows);
        Assert.Equal(MessageType.ToLeft, arrow.Type);
        Assert.Equal(5, arrow.Source!.Value.X);
    }

    [Fact]
    public void RefFrame_LeftOfTheSource_ReceivesNothing()
    {
        var e = NewEditor();
        AddRef(e, 0, 2, 1, 3);
        e.Put(3, 2, ActivityType.Start, Msg(MessageType.ToRight, "f"));

        Assert.True(Assert.Single(Resolve(e).Arrows).IsOpenEnded);
    }

    [Fact]
    public void InlineToRight_FindsReceiverOnALifeline_SkippingOthers()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Single, new Message(MessageType.InlineToRight, "calc", ["a", "b"], "r"));
        e.SetBlock(1, 1, Lifeline.Standard());
        e.Put(2, 1, ActivityType.Standard);
        e.SetBlock(4, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(0, 1, MessageSlot.TopRight), arrow.Source);
        Assert.Equal(new ArrowEnd(4, 1, MessageSlot.TopLeft), arrow.Target);
        Assert.Equal(ArrowDirection.Right, arrow.Direction);
        Assert.False(arrow.IsDashed);
        Assert.Equal("r = calc(a, b)", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void InlineToLeft_FindsReceiverOnAnActivity()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Single, Msg(MessageType.InlineFromRight));
        e.Put(3, 2, ActivityType.Single, new Message(MessageType.InlineToLeft, "m"));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(new ArrowEnd(3, 2, MessageSlot.TopLeft), arrow.Source);
        Assert.Equal(new ArrowEnd(0, 2, MessageSlot.TopRight), arrow.Target);
        Assert.Equal(ArrowDirection.Left, arrow.Direction);
        Assert.Equal("m()", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void InlineSelf_IsALoopInsideOneCell()
    {
        var e = NewEditor();
        e.Put(1, 2, ActivityType.Single, new Message(MessageType.InlineSelf, "m", ["x"]));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Equal(ArrowDirection.SelfLoop, arrow.Direction);
        Assert.Equal(new ArrowEnd(1, 2, MessageSlot.TopRight), arrow.Source);
        Assert.Equal(new ArrowEnd(1, 2, MessageSlot.BottomRight), arrow.Target);
        Assert.False(arrow.IsOpenEnded);
        Assert.False(arrow.IsDashed);
        Assert.Equal("m(x)", arrow.Text);
        Assert.Empty(r.Issues);
    }

    [Fact]
    public void InlineSource_WithoutReceiver_IsOpenEnded()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineToRight));

        var r = Resolve(e);
        Assert.True(Assert.Single(r.Arrows).IsOpenEnded);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void InlineReceiver_WithoutSource_IsOpenEnded_WithEmptyText()
    {
        var e = NewEditor();
        e.SetBlock(2, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));

        var r = Resolve(e);
        var arrow = Assert.Single(r.Arrows);
        Assert.Null(arrow.Source);
        Assert.Equal(new ArrowEnd(2, 1, MessageSlot.TopLeft), arrow.Target);
        Assert.Equal("", arrow.Text);
        Assert.Single(r.Issues);
    }

    [Fact]
    public void InlineReceiver_AcceptsOnlyOneSource()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Single, Msg(MessageType.InlineToRight, "a"));
        e.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineToRight, "b"));
        e.SetBlock(3, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));

        var r = Resolve(e);
        Assert.Equal(0, Assert.Single(r.Arrows, a => !a.IsOpenEnded).Source!.Value.X);
        Assert.Equal(1, Assert.Single(r.Arrows, a => a.IsOpenEnded).Source!.Value.X);
    }

    [Fact]
    public void InlineFamily_DoesNotPairWithOrdinaryCalls()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Single, Msg(MessageType.InlineToRight));
        e.Put(3, 1, ActivityType.Single, Msg(MessageType.FromLeft));

        var r = Resolve(e);
        Assert.Equal(2, r.Arrows.Count);
        Assert.All(r.Arrows, a => Assert.True(a.IsOpenEnded));
    }
}