using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Services;

public class DiagramEditorFrameTests
{
    private static LoopFrame Loop(DiagramEditor e, int x1, int y1, int x2, int y2)
        => new(e.C(x1, y1), e.C(x2, y2), "c");

    private static OptFrame Opt(DiagramEditor e, int x1, int y1, int x2, int y2)
        => new(e.C(x1, y1), e.C(x2, y2), "c");

    [Fact]
    public void NewDiagram_HasMainFrameCoveringCanvas()
    {
        var e = NewEditor(6, 8);
        var main = e.Canvas.MainFrame;
        Assert.NotNull(main);
        Assert.Same(e.C(0, 0), main!.FromCell);
        Assert.Same(e.C(5, 7), main.ToCell);
    }

    [Fact]
    public void AddFrame_SecondMainFrame_Fails()
    {
        var e = NewEditor();
        var second = new MainFrame(e.C(0, 0), e.C(5, 7), "x");
        Assert.False(e.AddFrame(second).IsSuccess);
    }

    [Fact]
    public void AddFrame_FullWidthInsideMain_Succeeds()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Loop(e, 0, 1, 5, 6)).IsSuccess);
    }

    [Fact]
    public void AddFrame_TouchingFirstOrLastRow_Fails()
    {
        var e = NewEditor();
        Assert.False(e.AddFrame(Loop(e, 1, 0, 3, 2)).IsSuccess);
        Assert.False(e.AddFrame(Loop(e, 1, 5, 3, 7)).IsSuccess);
    }

    [Fact]
    public void AddFrame_PartialOverlap_Fails()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Loop(e, 0, 1, 2, 4)).IsSuccess);
        Assert.False(e.AddFrame(Opt(e, 1, 3, 4, 6)).IsSuccess);
    }

    [Fact]
    public void AddFrame_SiblingsInAdjacentRows_Succeed()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Loop(e, 1, 1, 3, 2)).IsSuccess);
        Assert.True(e.AddFrame(Opt(e, 1, 3, 3, 4)).IsSuccess);
    }

    [Fact]
    public void AddFrame_NestedWithIndent_Succeeds()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Loop(e, 0, 1, 5, 6)).IsSuccess);
        Assert.True(e.AddFrame(Opt(e, 1, 2, 4, 5)).IsSuccess);
    }

    [Fact]
    public void AddFrame_NestedHorizontallyFlush_Succeeds()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Loop(e, 0, 1, 5, 6)).IsSuccess);
        Assert.True(e.AddFrame(Opt(e, 0, 2, 5, 5)).IsSuccess);
    }

    [Fact]
    public void AddFrame_NestedWithoutTopIndent_Fails()
    {
        var e = NewEditor();
        e.AddFrame(Loop(e, 0, 1, 5, 6));
        Assert.False(e.AddFrame(Opt(e, 1, 1, 4, 5)).IsSuccess);
    }

    [Fact]
    public void AddFrame_NestedWithoutBottomIndent_Fails()
    {
        var e = NewEditor();
        e.AddFrame(Loop(e, 0, 1, 5, 6));
        Assert.False(e.AddFrame(Opt(e, 1, 2, 4, 6)).IsSuccess);
    }

    [Fact]
    public void AddFrame_IdenticalBounds_Fails()
    {
        var e = NewEditor();
        e.AddFrame(Loop(e, 1, 2, 3, 4));
        Assert.False(e.AddFrame(Opt(e, 1, 2, 3, 4)).IsSuccess);
    }

    [Fact]
    public void AddFrame_OuterAroundExisting_Succeeds_WhenIndented()
    {
        var e = NewEditor();
        Assert.True(e.AddFrame(Opt(e, 1, 3, 2, 4)).IsSuccess);
        Assert.True(e.AddFrame(Loop(e, 0, 2, 3, 5)).IsSuccess);
        Assert.False(e.AddFrame(Loop(e, 0, 3, 3, 5)).IsSuccess);
    }

    [Fact]
    public void AddFrame_Twice_Fails()
    {
        var e = NewEditor();
        var f = Loop(e, 1, 1, 2, 2);
        Assert.True(e.AddFrame(f).IsSuccess);
        Assert.False(e.AddFrame(f).IsSuccess);
    }

    [Fact]
    public void AddFrame_WithForeignCells_Fails()
    {
        var e = NewEditor();
        var other = NewEditor();
        Assert.False(e.AddFrame(Loop(other, 1, 1, 2, 2)).IsSuccess);
    }

    [Fact]
    public void RemoveFrame_Main_Fails_Regular_Succeeds()
    {
        var e = NewEditor();
        Assert.False(e.RemoveFrame(e.Canvas.MainFrame!).IsSuccess);

        var f = Loop(e, 1, 1, 2, 2);
        e.AddFrame(f);
        Assert.True(e.RemoveFrame(f).IsSuccess);
        Assert.DoesNotContain(f, e.Canvas.Frames);
    }

    [Fact]
    public void SetFrameBounds_Main_Fails()
    {
        var e = NewEditor();
        Assert.False(e.SetFrameBounds(e.Canvas.MainFrame!, e.C(0, 0), e.C(3, 3)).IsSuccess);
    }

    [Fact]
    public void SetFrameBounds_Move_Succeeds()
    {
        var e = NewEditor();
        var f = Loop(e, 1, 1, 2, 2);
        e.AddFrame(f);

        Assert.True(e.SetFrameBounds(f, e.C(1, 3), e.C(2, 4)).IsSuccess);
        Assert.Same(e.C(1, 3), f.FromCell);
    }

    [Fact]
    public void SetFrameBounds_IntoPartialOverlap_Fails_AndKeepsOldBounds()
    {
        var e = NewEditor();
        var a = Loop(e, 0, 1, 1, 2);
        var b = Opt(e, 3, 1, 4, 2);
        e.AddFrame(a);
        e.AddFrame(b);

        Assert.False(e.SetFrameBounds(a, e.C(0, 1), e.C(3, 2)).IsSuccess);
        Assert.Same(e.C(1, 2), a.ToCell);
    }

    [Fact]
    public void SetFrameBounds_FromAfterTo_FailsWithoutException()
    {
        var e = NewEditor();
        var f = Loop(e, 1, 1, 2, 2);
        e.AddFrame(f);
        Assert.False(e.SetFrameBounds(f, e.C(3, 3), e.C(1, 1)).IsSuccess);
    }

    [Fact]
    public void SetFrameBounds_ShrinkingAltBelowSegments_Fails()
    {
        var e = NewEditor();
        var alt = new AltFrame(e.C(0, 1), e.C(3, 4), [1, 2, 3], ["a", "b", "c", "d"]);
        Assert.True(e.AddFrame(alt).IsSuccess);

        Assert.False(e.SetFrameBounds(alt, e.C(0, 1), e.C(3, 3)).IsSuccess);
        Assert.Same(e.C(3, 4), alt.ToCell);
    }
}