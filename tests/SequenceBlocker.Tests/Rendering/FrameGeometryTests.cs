using System.Drawing;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Rendering;

public class FrameGeometryTests
{
    private static readonly RenderSettings S = new();
    private static readonly FrameGeometry G = new(new CellGeometry(S), S);

    private static T Add<T>(DiagramEditor e, T frame) where T : Frame
    {
        var r = e.AddFrame(frame);
        Assert.True(r.IsSuccess, r.Error);
        return frame;
    }

    private static FrameLayout LayoutOf(DiagramEditor e, Frame frame)
        => G.Layout(e.Canvas).Single(l => ReferenceEquals(l.Frame, frame));

    private static void Near(double expected, float actual) => Assert.Equal(expected, actual, 2);

    [Fact]
    public void MainFrame_IsLevel0_InsetFromCanvasEdges()
    {
        var e = NewEditor(6, 8);
        var l = LayoutOf(e, e.Canvas.MainFrame!);

        Assert.Equal(0, l.Level);
        Assert.Equal(new RectangleF(4, 2, 832, 556), l.Rect);
    }

    [Fact]
    public void FrameInsideMain_IsLevel1_InsetEightUnits()
    {
        var e = NewEditor();
        var loop = Add(e, new LoopFrame(e.C(1, 2), e.C(3, 4), "c"));

        var l = LayoutOf(e, loop);

        Assert.Equal(1, l.Level);
        Assert.Equal(new RectangleF(148, 142, 404, 206), l.Rect);
    }

    [Fact]
    public void NestedFrames_GetGrowingInset_AndOuterComeFirst()
    {
        var e = NewEditor();
        var loop = Add(e, new LoopFrame(e.C(0, 1), e.C(5, 6), "c"));
        var opt = Add(e, new OptFrame(e.C(1, 2), e.C(4, 5), "c"));

        var layout = G.Layout(e.Canvas);

        Assert.Equal([0, 1, 2], layout.Select(l => l.Level));
        Assert.Same(e.Canvas.MainFrame, layout[0].Frame);
        Assert.Same(loop, layout[1].Frame);
        Assert.Same(opt, layout[2].Frame);
        Assert.Equal(new RectangleF(152, 142, 536, 276), layout[2].Rect);
    }

    [Fact]
    public void Siblings_ShareLevel_KeepInsertionOrder()
    {
        var e = NewEditor();
        var a = Add(e, new LoopFrame(e.C(0, 1), e.C(1, 2), "c"));
        var b = Add(e, new OptFrame(e.C(3, 1), e.C(4, 2), "c"));

        var layout = G.Layout(e.Canvas);

        Assert.Equal([0, 1, 1], layout.Select(l => l.Level));
        Assert.Same(a, layout[1].Frame);
        Assert.Same(b, layout[2].Frame);
    }

    [Fact]
    public void TabText_ForEachKind()
    {
        var e = NewEditor();
        var opt = Add(e, new OptFrame(e.C(0, 1), e.C(1, 2), "x > 0"));
        var loop = Add(e, new LoopFrame(e.C(2, 1), e.C(3, 2), "i < n"));
        var brk = Add(e, new BreakFrame(e.C(4, 1), e.C(5, 2), "done"));
        var alt = Add(e, new AltFrame(e.C(0, 3), e.C(1, 6), [2], ["a", "b"]));
        var rf = Add(e, new RefFrame(e.C(2, 3), e.C(3, 4), "calc"));

        Assert.Equal("opt [x > 0]", G.TabText(opt));
        Assert.Equal("loop [i < n]", G.TabText(loop));
        Assert.Equal("break [done]", G.TabText(brk));
        Assert.Equal("alt", G.TabText(alt));
        Assert.Equal("ref", G.TabText(rf));
    }

    [Fact]
    public void MainFrame_TabText_IsSdWithSignature()
    {
        var e = NewEditor();
        var main = e.Canvas.MainFrame!;
        main.Name = "calc";
        Assert.Equal("sd calc()", G.TabText(main));

        main.CalledBy = "Client";
        main.ResultType = "int";
        main.SetArguments([new Argument("a", "int"), new Argument("b", "string")]);
        Assert.Equal("sd Client.calc(a: int, b: string): int", G.TabText(main));
    }

    [Fact]
    public void TabWidth_FollowsText()
    {
        var e = NewEditor();
        var opt = Add(e, new OptFrame(e.C(1, 2), e.C(3, 4), "x > 0"));

        var tab = G.TabRect(LayoutOf(e, opt));

        Near(148, tab.X);
        Near(142, tab.Y);
        Near(99.12, tab.Width);
        Near(20, tab.Height);
    }

    [Fact]
    public void TabWidth_HasMinimum()
    {
        var e = NewEditor();
        var alt = Add(e, new AltFrame(e.C(0, 1), e.C(3, 4), [2], ["a", "b"]));

        Near(36, G.TabRect(LayoutOf(e, alt)).Width);
    }

    [Fact]
    public void TabWidth_NeverExceedsFrameMinusMargin()
    {
        var e = NewEditor();
        var opt = Add(e, new OptFrame(e.C(1, 2), e.C(1, 3), "очень длинное условие выполнения цикла"));

        var l = LayoutOf(e, opt);

        Near(124, l.Rect.Width);
        Near(116, G.TabRect(l).Width);
    }

    [Fact]
    public void TabPolygon_CutsBottomRightCorner()
    {
        var p = G.TabPolygon(new RectangleF(10, 20, 100, 20));

        Assert.Equal(
            [new PointF(10, 20), new PointF(110, 20), new PointF(110, 34), new PointF(104, 40), new PointF(10, 40)],
            p);
    }

    [Fact]
    public void RefBodyText_OnlyName_WhenNothingElseIsGiven()
    {
        var e = NewEditor();
        Assert.Equal("calc", FrameGeometry.RefBodyText(new RefFrame(e.C(0, 1), e.C(1, 2), "calc")));
    }

    [Fact]
    public void RefBodyText_FullSignature()
    {
        var e = NewEditor();
        var f = new RefFrame(e.C(0, 1), e.C(1, 2), "calc", "A", ["x", "y"], "int");
        Assert.Equal("sd A.calc(x, y): int", FrameGeometry.RefBodyText(f));
    }

    [Fact]
    public void RefBodyText_OmitsMissingParts()
    {
        var e = NewEditor();
        Assert.Equal("sd calc(x)", FrameGeometry.RefBodyText(new RefFrame(e.C(0, 1), e.C(1, 2), "calc", null, ["x"], null)));
        Assert.Equal("sd calc(): int", FrameGeometry.RefBodyText(new RefFrame(e.C(0, 1), e.C(1, 2), "calc", null, null, "int")));
        Assert.Equal("sd A.calc()", FrameGeometry.RefBodyText(new RefFrame(e.C(0, 1), e.C(1, 2), "calc", "A", null, null)));
    }

    [Fact]
    public void Alt_DividersAndConditions_AreCenteredUnderSegmentTops()
    {
        var e = NewEditor();
        var alt = Add(e, new AltFrame(e.C(0, 1), e.C(3, 4), [2], ["a", "b"]));
        var l = LayoutOf(e, alt);

        Near(210, Assert.Single(G.DividerYs(l)));

        var labels = G.AltConditions(l);
        Assert.Equal(["[a]", "[b]"], labels.Select(x => x.Text));
        Near(264.12, labels[0].Rect.X);
        Near(76, labels[0].Rect.Y);
        Near(214, labels[1].Rect.Y);
    }

    [Fact]
    public void Alt_EmptyCondition_IsElse()
    {
        var e = NewEditor();
        var alt = Add(e, new AltFrame(e.C(0, 1), e.C(3, 4), [2], ["a", ""]));

        Assert.Equal("[else]", G.AltConditions(LayoutOf(e, alt))[1].Text);
    }

    [Fact]
    public void Alt_FirstCondition_MovesBelowTab_WhenTabGetsInTheWay()
    {
        var e = NewEditor();
        var alt = Add(e, new AltFrame(e.C(1, 1), e.C(1, 3), [1], ["условие длиннее", "b"]));
        var l = LayoutOf(e, alt);

        var tab = G.TabRect(l);
        var labels = G.AltConditions(l);

        Near(tab.Bottom + S.FrameTextPadding, labels[0].Rect.Y);
        Near(144, labels[1].Rect.Y);
    }

    [Fact]
    public void AltOnlyMembers_RejectOtherFrames()
    {
        var e = NewEditor();
        var opt = Add(e, new OptFrame(e.C(0, 1), e.C(1, 2), "c"));
        Assert.Throws<ArgumentException>(() => G.DividerYs(LayoutOf(e, opt)));
        Assert.Throws<ArgumentException>(() => G.AltConditions(LayoutOf(e, opt)));
    }

    [Fact]
    public void VerticalInset_DoesNotGrowWithNesting()
    {
        var e = NewEditor(6, 12);
        var outer = Add(e, new LoopFrame(e.C(0, 1), e.C(5, 10), "c"));
        var inner = Add(e, new OptFrame(e.C(0, 2), e.C(5, 9), "c"));

        Near(70 + S.FrameVerticalInset, LayoutOf(e, outer).Rect.Top);
        Near(140 + S.FrameVerticalInset, LayoutOf(e, inner).Rect.Top);
        Near(770 - S.FrameVerticalInset, LayoutOf(e, outer).Rect.Bottom);
    }

    [Fact]
    public void HorizontalInset_IsCapped()
    {
        var e = NewEditor(6, 8);
        Assert.Equal(new RectangleF(40, 2, 760, 556), G.Rect(e.Canvas.MainFrame!, level: 50));
    }

    [Fact]
    public void VerticalInsetAboveSlotHeight_IsRejected()
    {
        var bad = new RenderSettings { FrameVerticalInset = 9 };
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameGeometry(new CellGeometry(bad), bad));
    }
}