using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Rendering;

public class ArrowGeometryTests
{
    private static readonly RenderSettings Settings = new();
    private static readonly CellGeometry CellGeo = new(Settings);
    private static readonly FrameGeometry FrameGeo = new(CellGeo, Settings);
    private static readonly ArrowGeometry Geo = new(CellGeo, Settings, FrameGeo);

    private static ArrowShape ShapeOf(DiagramEditor e, MessageType type)
    {
        var arrow = MessageChecker.Resolve(e.Canvas).Arrows.Single(a => a.Type == type);
        return Geo.Build(arrow, e.Canvas);
    }

    private static void Near(double expected, float actual) => Assert.Equal(expected, actual, 2);

    private static void AssertPoint(double x, double y, PointF p)
    {
        Near(x, p.X);
        Near(y, p.Y);
    }

    [Fact]
    public void ToRight_GoesFromTopRightToTopLeftOfReceiver()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight, "f", ["1", "2"]));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.FromLeft, "f"));

        var s = ShapeOf(e, MessageType.ToRight);

        Assert.Equal(2, s.Points.Length);
        AssertPoint(77, 78.4, s.Points[0]);
        AssertPoint(483, 78.4, s.Points[1]);
        AssertPoint(483, 78.4, s.Tip);
        Assert.Equal(new PointF(1, 0), s.TipDirection);
        Assert.Equal("f(1, 2)", s.Text);
        Assert.Equal(LabelPlacement.AboveCentered, s.LabelPlacement);
        AssertPoint(280, 75.4, s.LabelAnchor);
        Near(398, s.LabelMaxWidth);
    }

    [Fact]
    public void ToLeft_PointsLeft()
    {
        var e = NewEditor();
        e.Put(1, 2, ActivityType.End, Msg(MessageType.FromRight, "r"));
        e.Put(4, 2, ActivityType.End, Msg(MessageType.ToLeft, "r"));

        var s = ShapeOf(e, MessageType.ToLeft);

        AssertPoint(623, 201.6, s.Points[0]);
        AssertPoint(217, 201.6, s.Points[1]);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);
    }

    [Fact]
    public void Create_IsHorizontal_ToLeftEdgeOfNewbornBox()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.Create));
        e.SetBlock(3, 2, Lifeline.Newborn(new ObjectInfo("A", "a")));

        var s = ShapeOf(e, MessageType.Create);

        Near(s.Points[0].Y, s.Points[1].Y);
        AssertPoint(77, 175, s.Points[0]);
        AssertPoint(490 - 56, 175, s.Points[1]);
        Assert.Equal("new", s.Text);
    }

    [Fact]
    public void Arrow_UsesDepthOfActivityAtItsEnds()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.AddDepthFromRight, "g"));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.AddDepthToLeft, "g"));
        Assert.Equal(1, e.ActivityAt(0, 1).Depth);

        var s = ShapeOf(e, MessageType.AddDepthToLeft);

        AssertPoint(77 + 7, 78.4, s.Points[1]);
    }

    [Fact]
    public void SourceWithoutReceiver_RunsToCanvasEdge()
    {
        var e = NewEditor(6, 8);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.ToRight));

        var s = ShapeOf(e, MessageType.ToRight);

        AssertPoint(217, 78.4, s.Points[0]);
        AssertPoint(840, 78.4, s.Points[1]);
    }

    [Fact]
    public void ReceiverWithoutSource_StartsAtCanvasEdge()
    {
        var e = NewEditor();
        e.Put(2, 1, ActivityType.Start, Msg(MessageType.FromLeft));

        var s = ShapeOf(e, MessageType.FromLeft);

        AssertPoint(0, 78.4, s.Points[0]);
        AssertPoint(343, 78.4, s.Points[1]);
    }

    [Fact]
    public void LeftArrowWithoutReceiver_RunsToLeftEdge()
    {
        var e = NewEditor();
        e.Put(2, 2, ActivityType.End, Msg(MessageType.ToLeft));

        var s = ShapeOf(e, MessageType.ToLeft);

        Near(0, s.Points[1].X);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);
    }

    [Fact]
    public void AddDepth_IsBracketIntoNestedActivityBelow()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);

        var s = ShapeOf(e, MessageType.AddDepth);

        Assert.Equal(4, s.Points.Length);
        AssertPoint(217, 131.6, s.Points[0]);
        AssertPoint(246, 131.6, s.Points[1]);
        AssertPoint(246, 148.4, s.Points[2]);
        AssertPoint(224, 148.4, s.Points[3]);
        AssertPoint(224, 148.4, s.Tip);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);

        Assert.Equal(LabelPlacement.RightOfAnchor, s.LabelPlacement);
        AssertPoint(249, 140, s.LabelAnchor);
        Assert.Equal("m()", s.Text);
    }

    [Fact]
    public void RemoveDepth_GoesFromNestedToOuterActivity()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.RemoveDepth, "res"));
        e.Put(1, 3, ActivityType.End);

        var s = ShapeOf(e, MessageType.RemoveDepth);

        AssertPoint(224, 201.6, s.Points[0]);
        AssertPoint(217, 218.4, s.Points[3]);
        AssertPoint(246, 201.6, s.Points[1]);
        Assert.Equal("res", s.Text);
    }

    [Fact]
    public void SelfCallOnLastRow_GoesStraightDownToCanvasEdge()
    {
        var e = NewEditor(4, 4);
        e.C(1, 3).Block = new Activity(ActivityType.Start, 0, [Msg(MessageType.AddDepth)]);

        var s = ShapeOf(e, MessageType.AddDepth);

        Assert.Equal(2, s.Points.Length);
        AssertPoint(217, 271.6, s.Points[0]);
        AssertPoint(217, 280, s.Points[1]);
        Assert.Equal(new PointF(0, 1), s.TipDirection);
    }

    [Fact]
    public void HeadCorners_AreBehindTheTipAndSymmetric()
    {
        var shape = new ArrowShape([new PointF(0, 50), new PointF(100, 50)], new PointF(100, 50),
            new PointF(1, 0), "", LabelPlacement.AboveCentered, default, 0, default);

        var (a, b) = Geo.HeadCorners(shape);

        AssertPoint(90, 54, a);
        AssertPoint(90, 46, b);
    }

    [Fact]
    public void Bounds_ContainLineAndLabelArea()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "run"));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.FromLeft, "run"));

        var s = ShapeOf(e, MessageType.ToRight);

        Assert.True(s.Bounds.Contains(s.Points[0]));
        Assert.True(s.Bounds.Contains(s.Points[1]));
        Assert.True(s.Bounds.Contains(s.LabelAnchor));
        Assert.True(s.Bounds.Top < s.LabelAnchor.Y - Settings.FontSize);
    }

    [Fact]
    public void ArrowWithEmptyText_HasEmptyLabel()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight));
        e.Put(3, 1, ActivityType.Start, new Message(MessageType.FromLeft));

        Assert.Equal("", ShapeOf(e, MessageType.ToRight).Text);
    }

    [Fact]
    public void SelfCallLabel_UsesFreeSpaceUpToNextBlock()
    {
        var e = NewEditor(6, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);
        e.SetBlock(3, 1, Lifeline.Standard());

        var s = ShapeOf(e, MessageType.AddDepth);

        Near(420 - 249 - Settings.LabelPadding - 2, s.LabelMaxWidth);
    }

    [Fact]
    public void SelfCallLabel_BlockInCellBelowAlsoLimits()
    {
        var e = NewEditor(6, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);
        e.SetBlock(3, 2, Lifeline.Standard());

        Near(420 - 249 - Settings.LabelPadding - 2, ShapeOf(e, MessageType.AddDepth).LabelMaxWidth);
    }

    [Fact]
    public void SelfCallLabel_IsCappedBySetting()
    {
        var e = NewEditor(8, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);

        Near(Settings.SelfCallLabelMaxWidth, ShapeOf(e, MessageType.AddDepth).LabelMaxWidth);
    }

    [Fact]
    public void SelfCallLabel_NeverNarrowerThanMinimum()
    {
        var e = NewEditor(4, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth, "m"));
        e.Put(1, 2, ActivityType.Standard);
        e.SetBlock(2, 1, Lifeline.Standard());

        Assert.True(ShapeOf(e, MessageType.AddDepth).LabelMaxWidth >= Settings.LabelMinWidth);
    }

    [Fact]
    public void CallToRefFrame_EndsOnItsLeftBorder_AtTopSlotHeight()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, Msg(MessageType.ToRight, "calc"));
        Assert.True(e.AddFrame(new RefFrame(e.C(3, 2), e.C(4, 3), "calc")).IsSuccess);

        var s = ShapeOf(e, MessageType.ToRight);

        AssertPoint(77, 148.4, s.Points[0]);
        AssertPoint(428, 148.4, s.Points[1]);
        Assert.Equal(new PointF(1, 0), s.TipDirection);
    }

    [Fact]
    public void ReturnFromRefFrame_StartsOnItsLeftBorder_AtBottomSlotHeightOfLastRow()
    {
        var e = NewEditor();
        e.Put(0, 3, ActivityType.Start, Msg(MessageType.FromRight, "res"));
        Assert.True(e.AddFrame(new RefFrame(e.C(3, 2), e.C(4, 3), "calc")).IsSuccess);

        var s = ShapeOf(e, MessageType.FromRight);

        AssertPoint(428, 271.6, s.Points[0]);
        AssertPoint(77, 271.6, s.Points[1]);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);
    }

    [Fact]
    public void RefFrame_InsideAnotherFrame_UsesItsOwnNestingInset()
    {
        var e = NewEditor();
        e.Put(0, 2, ActivityType.Start, Msg(MessageType.ToRight, "calc"));
        Assert.True(e.AddFrame(new OptFrame(e.C(2, 1), e.C(5, 4), "c")).IsSuccess);
        Assert.True(e.AddFrame(new RefFrame(e.C(3, 2), e.C(4, 3), "calc")).IsSuccess);

        var s = ShapeOf(e, MessageType.ToRight);

        AssertPoint(432, 148.4, s.Points[1]);
    }

    [Fact]
    public void ArrowsToRefFrame_LandOnItsBorder_AtAnyNestingLevel()
    {
        var e = NewEditor(8, 30);
        for (int i = 0; i < 10; i++)
            Assert.True(e.AddFrame(new OptFrame(e.C(0, 1 + i), e.C(7, 28 - i), "c")).IsSuccess);
        Assert.True(e.AddFrame(new RefFrame(e.C(3, 11), e.C(4, 12), "calc")).IsSuccess);

        e.Put(0, 11, ActivityType.Start, Msg(MessageType.ToRight, "calc"));
        e.Put(0, 12, ActivityType.End, Msg(MessageType.FromRight, "res"));

        var rect = FrameGeo.Layout(e.Canvas).Single(l => l.Frame is RefFrame).Rect;
        var call = ShapeOf(e, MessageType.ToRight);
        var ret = ShapeOf(e, MessageType.FromRight);

        Near(rect.Left, call.Points[1].X);
        Assert.InRange(call.Points[1].Y, rect.Top, rect.Bottom);
        Near(rect.Left, ret.Points[0].X);
        Assert.InRange(ret.Points[0].Y, rect.Top, rect.Bottom);
    }

    [Fact]
    public void InlineCall_ToALifeline_EndsOnItsAxis()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Single, Msg(MessageType.InlineToRight, "m"));
        e.SetBlock(3, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));

        var s = ShapeOf(e, MessageType.InlineToRight);

        AssertPoint(77, 78.4, s.Points[0]);
        AssertPoint(490, 78.4, s.Points[1]);
        Assert.Equal(new PointF(1, 0), s.TipDirection);
    }

    [Fact]
    public void InlineCall_ToANestedActivity_EndsOnItsRightEdge()
    {
        var e = NewEditor();
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(0, 2, ActivityType.Standard);
        e.Put(0, 3, ActivityType.Standard, Msg(MessageType.InlineFromRight));
        e.Put(3, 3, ActivityType.Single, Msg(MessageType.InlineToLeft, "m"));
        Assert.Equal(1, e.ActivityAt(0, 3).Depth);

        var s = ShapeOf(e, MessageType.InlineToLeft);

        AssertPoint(483, 218.4, s.Points[0]);
        AssertPoint(84, 218.4, s.Points[1]);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);
    }

    [Fact]
    public void InlineSelf_IsABracketFromTopRightToBottomRightOfTheSameCell()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf, "m"));

        var s = ShapeOf(e, MessageType.InlineSelf);

        Assert.Equal(4, s.Points.Length);
        AssertPoint(217, 78.4, s.Points[0]);
        AssertPoint(239, 78.4, s.Points[1]);
        AssertPoint(239, 131.6, s.Points[2]);
        AssertPoint(217, 131.6, s.Points[3]);
        AssertPoint(217, 131.6, s.Tip);
        Assert.Equal(new PointF(-1, 0), s.TipDirection);
        Assert.Equal(LabelPlacement.RightOfAnchor, s.LabelPlacement);
        AssertPoint(242, 105, s.LabelAnchor);
    }

    [Fact]
    public void InlineSelf_OnNestedActivity_StartsFromTheNestedEdge()
    {
        var e = NewEditor();
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        e.Put(1, 3, ActivityType.Standard, Msg(MessageType.InlineSelf, "m"));

        var s = ShapeOf(e, MessageType.InlineSelf);

        AssertPoint(224, 218.4, s.Points[0]);
        AssertPoint(246, 218.4, s.Points[1]);
        AssertPoint(224, 271.6, s.Points[3]);
    }

    [Fact]
    public void InlineSelf_LabelWidth_LooksOnlyAtItsOwnRow()
    {
        var below = NewEditor(3, 6);
        below.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf, "m"));
        below.SetBlock(2, 2, Lifeline.Standard());

        var sameRow = NewEditor(3, 6);
        sameRow.Put(1, 1, ActivityType.Single, Msg(MessageType.InlineSelf, "m"));
        sameRow.SetBlock(2, 1, Lifeline.Standard());

        Near(420 - 242 - Settings.LabelPadding - 2, ShapeOf(below, MessageType.InlineSelf).LabelMaxWidth);
        Near(280 - 242 - Settings.LabelPadding - 2, ShapeOf(sameRow, MessageType.InlineSelf).LabelMaxWidth);
    }
}