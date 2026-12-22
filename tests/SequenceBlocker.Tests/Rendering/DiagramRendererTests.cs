using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;
using SequenceBlocker.Core.Services;
using SequenceBlocker.Rendering;
using SequenceBlocker.Tests.Samples;
using System.Drawing;
using System.Drawing.Imaging;
using Xunit.Abstractions;
using static SequenceBlocker.Tests.TestHelpers;

namespace SequenceBlocker.Tests.Rendering;

public class DiagramRendererTests(ITestOutputHelper output)
{
    private static Bitmap Render(DiagramEditor e, bool grid = false, bool frames = false, float scale = 1f)
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        return renderer.RenderToBitmap(e.Diagram, scale, grid, frames);
    }

    private static bool HasInk(Bitmap bmp, int left, int top, int right, int bottom)
    {
        for (int y = Math.Max(0, top); y <= Math.Min(bmp.Height - 1, bottom); y++)
            for (int x = Math.Max(0, left); x <= Math.Min(bmp.Width - 1, right); x++)
                if (bmp.GetPixel(x, y).ToArgb() != Color.White.ToArgb())
                    return true;
        return false;
    }

    [Fact]
    public void EmptyDiagram_IsBlank_WithoutGrid()
    {
        using var bmp = Render(NewEditor(4, 4));
        Assert.Equal(560, bmp.Width);
        Assert.Equal(280, bmp.Height);
        Assert.False(HasInk(bmp, 0, 0, bmp.Width - 1, bmp.Height - 1));
    }

    [Fact]
    public void Grid_DrawsCellBorders_OnlyWhenEnabled()
    {
        var e = NewEditor(4, 4);
        using var without = Render(e, grid: false);
        using var with = Render(e, grid: true);

        Assert.False(HasInk(without, 139, 100, 141, 101));
        Assert.True(HasInk(with, 139, 100, 141, 101));
    }

    [Fact]
    public void StandardLifeline_DrawsDashedAxis_AndNothingElse()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, Lifeline.Standard());
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 208, 70, 212, 139));
        Assert.False(HasInk(bmp, 141, 70, 200, 139));
        Assert.False(HasInk(bmp, 220, 70, 279, 139));
        Assert.False(HasInk(bmp, 0, 0, 559, 66));
    }

    [Fact]
    public void StartAndNewborn_PlaceObjectBoxDifferently()
    {
        var info = new ObjectInfo("Order", "o");

        var start = NewEditor(4, 4);
        start.SetBlock(1, 1, Lifeline.Start(info));
        using var startBmp = Render(start);

        var born = NewEditor(4, 4);
        born.SetBlock(1, 1, Lifeline.Newborn(info));
        using var bornBmp = Render(born);

        Assert.True(HasInk(startBmp, 160, 76, 170, 79));
        Assert.False(HasInk(bornBmp, 160, 76, 170, 79));
        Assert.True(HasInk(bornBmp, 160, 86, 170, 89));
    }

    [Fact]
    public void EndLifeline_DrawsCross_AtCellCenter()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, Lifeline.End());
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 204, 99, 216, 111));
        Assert.False(HasInk(bmp, 150, 113, 270, 139));
    }

    [Fact]
    public void ActivityStart_HasTopBorder_ButNoBottom()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, new Activity(ActivityType.Start));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 205, 69, 215, 71));
        Assert.False(HasInk(bmp, 205, 138, 215, 142));
        Assert.True(HasInk(bmp, 202, 90, 204, 120));
        Assert.True(HasInk(bmp, 216, 90, 218, 120));
    }

    [Fact]
    public void ActivityEnd_HasBottomBorder_ButNoTop()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, new Activity(ActivityType.End));
        using var bmp = Render(e);

        Assert.False(HasInk(bmp, 205, 68, 215, 72));
        Assert.True(HasInk(bmp, 205, 139, 215, 141));
    }

    [Fact]
    public void ActivityStandard_HasOnlySideBorders()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, new Activity(ActivityType.Standard));
        using var bmp = Render(e);

        Assert.False(HasInk(bmp, 205, 68, 215, 72));
        Assert.False(HasInk(bmp, 205, 138, 215, 142));
        Assert.True(HasInk(bmp, 202, 90, 204, 120));
    }

    [Fact]
    public void ActivityCoversLifelineAxis_ButNotWhenAbsent()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, new Activity(ActivityType.Standard));
        using var bmp = Render(e);

        Assert.False(HasInk(bmp, 207, 90, 213, 120));
    }

    [Fact]
    public void NestedActivity_IsShiftedRight_AndParentContinuesBehindIt()
    {
        var e = NewEditor(4, 5);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        Assert.Equal(1, e.ActivityAt(1, 2).Depth);

        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 202, 160, 204, 190));
        Assert.True(HasInk(bmp, 209, 160, 211, 190));
        Assert.True(HasInk(bmp, 223, 160, 225, 190));
    }

    [Fact]
    public void Scale_MultipliesBitmapSize()
    {
        using var bmp = Render(NewEditor(4, 4), scale: 2f);
        Assert.Equal(1120, bmp.Width);
        Assert.Equal(560, bmp.Height);
    }

    [Fact]
    public void TooLargeBitmap_ThrowsInsteadOfRunningOutOfMemory()
    {
        var e = NewEditor(300, 4);
        using var renderer = new DiagramRenderer(new RenderSettings());
        Assert.Throws<InvalidOperationException>(() => renderer.RenderToBitmap(e.Diagram));
    }

    [Fact]
    public void SampleDiagram_RendersWithoutExceptions_WithAndWithoutGrid()
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        var diagram = SampleDiagram.Build();

        using var a = renderer.RenderToBitmap(diagram, 1f, showGrid: false);
        using var b = renderer.RenderToBitmap(diagram, 1.5f, showGrid: true);
        Assert.True(HasInk(a, 0, 0, a.Width - 1, a.Height - 1));
    }

    [Fact]
    public void Render_PartialArea_DrawsOnlyThatArea()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, Lifeline.Standard());
        e.SetBlock(3, 1, Lifeline.Standard());

        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = new Bitmap(560, 280);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            renderer.Render(g, e.Diagram, new RectangleF(140, 70, 140, 70), showGrid: false);
        }

        Assert.True(HasInk(bmp, 208, 70, 212, 139));
        Assert.False(HasInk(bmp, 488, 70, 492, 139));
    }

    [Fact]
    public void ActivitySingle_HasBothBorders()
    {
        var e = NewEditor(4, 4);
        e.SetBlock(1, 1, new Activity(ActivityType.Single));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 205, 69, 215, 71));
        Assert.True(HasInk(bmp, 205, 139, 215, 141));
    }

    [Fact]
    public void NestedActivity_OneCell_IsClosedRectangle()
    {
        var e = NewEditor(4, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.RemoveDepth));
        e.Put(1, 3, ActivityType.End);
        Assert.Equal(1, e.ActivityAt(1, 2).Depth);

        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 219, 139, 222, 141));
        Assert.True(HasInk(bmp, 219, 209, 222, 211));
    }

    [Fact]
    public void NestedActivity_TwoCells_HasBordersOnlyAtTheEnds()
    {
        var e = NewEditor(4, 6);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        e.Put(1, 3, ActivityType.Standard, Msg(MessageType.RemoveDepth));
        e.Put(1, 4, ActivityType.End);

        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 219, 139, 222, 141));
        Assert.False(HasInk(bmp, 219, 207, 222, 213));
        Assert.True(HasInk(bmp, 219, 279, 222, 281));
    }

    [Fact]
    public void NestedActivity_BeyondVisualDepthLimit_HasNoBordersBetweenCoincidingLevels()
    {
        var settings = new RenderSettings { MaxVisualDepth = 1 };
        var e = NewEditor(4, 8);
        e.Put(1, 1, ActivityType.Start, Msg(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard, Msg(MessageType.AddDepth));
        e.Put(1, 3, ActivityType.Standard, Msg(MessageType.AddDepth));
        Assert.Equal(2, e.ActivityAt(1, 3).Depth);

        using var renderer = new DiagramRenderer(settings);
        using var bmp = renderer.RenderToBitmap(e.Diagram);

        Assert.False(HasInk(bmp, 219, 207, 222, 213));
    }

    [Fact]
    public void HorizontalArrow_DrawsLineBetweenSlots_AndNothingElseAround()
    {
        var e = NewEditor(4, 4);
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight));
        e.Put(3, 1, ActivityType.Start, new Message(MessageType.FromLeft));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 150, 77, 400, 80));
        Assert.False(HasInk(bmp, 150, 68, 400, 74));
        Assert.False(HasInk(bmp, 150, 84, 400, 90));
    }

    [Fact]
    public void Call_HasFilledHead_Return_HasOpenHead()
    {
        var call = NewEditor(4, 4);
        call.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight));
        call.Put(3, 1, ActivityType.Start, new Message(MessageType.FromLeft));
        using var callBmp = Render(call);

        var ret = NewEditor(5, 4);
        ret.Put(1, 2, ActivityType.End, new Message(MessageType.FromRight));
        ret.Put(4, 2, ActivityType.End, new Message(MessageType.ToLeft));
        using var retBmp = Render(ret);

        Assert.True(HasInk(callBmp, 475, 80, 475, 80));

        Assert.False(HasInk(retBmp, 225, 203, 225, 203));
        Assert.True(HasInk(retBmp, 225, 204, 225, 206));
    }

    [Fact]
    public void SelfCall_DrawsBracketRightOfActivity()
    {
        var e = NewEditor(4, 4);
        e.Put(1, 1, ActivityType.Start, new Message(MessageType.AddDepth));
        e.Put(1, 2, ActivityType.Standard);
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 245, 135, 247, 145));
        Assert.True(HasInk(bmp, 230, 131, 240, 132));
    }

    [Fact]
    public void ArrowWithoutReceiver_RunsToCanvasEdge()
    {
        var e = NewEditor(4, 4);
        e.Put(1, 1, ActivityType.Start, new Message(MessageType.ToRight));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 520, 77, 520, 80));
    }

    [Fact]
    public void ArrowWithoutSource_StartsAtCanvasEdge()
    {
        var e = NewEditor(4, 4);
        e.Put(2, 1, ActivityType.Start, new Message(MessageType.FromLeft));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 20, 77, 20, 80));
    }

    [Fact]
    public void Label_IsDrawnAboveTheLine()
    {
        var e = NewEditor(4, 4);
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "run"));
        e.Put(3, 1, ActivityType.Start, Msg(MessageType.FromLeft, "run"));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 265, 62, 295, 75));
        Assert.False(HasInk(bmp, 100, 62, 200, 75));
    }

    [Fact]
    public void Label_BackgroundCoversLifelineAxisUnderIt()
    {
        var e = NewEditor(5, 4);
        e.Put(0, 1, ActivityType.Start, Msg(MessageType.ToRight, "גûחמג"));
        e.SetBlock(2, 0, Lifeline.Standard());
        e.Put(4, 1, ActivityType.Start, Msg(MessageType.FromLeft, "גûחמג"));
        e.SetBlock(2, 1, Lifeline.Standard());
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 349, 50, 351, 52));
        Assert.True(HasInk(bmp, 349, 90, 351, 92));
    }

    [Fact]
    public void Arrow_PartlyVisible_IsDrawn_FullyHidden_IsNot()
    {
        var e = NewEditor(4, 6);
        e.Put(0, 1, ActivityType.Start, new Message(MessageType.ToRight));
        e.Put(3, 1, ActivityType.Start, new Message(MessageType.FromLeft));
        e.Put(0, 4, ActivityType.Start, new Message(MessageType.ToRight));
        e.Put(3, 4, ActivityType.Start, new Message(MessageType.FromLeft));

        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = new Bitmap(560, 420);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            renderer.Render(g, e.Diagram, new RectangleF(0, 0, 280, 140), showGrid: false);
        }

        Assert.True(HasInk(bmp, 100, 77, 200, 80));
        Assert.False(HasInk(bmp, 100, 286, 400, 291));
    }

    [Fact]
    public void OptFrame_DrawsBorderAndTab_InteriorStaysTransparent()
    {
        var e = NewEditor(6, 8);
        e.AddFrame(new OptFrame(e.C(1, 2), e.C(3, 4), "x > 0"));
        using var bmp = Render(e, frames: true);

        Assert.True(HasInk(bmp, 147, 250, 149, 250));
        Assert.True(HasInk(bmp, 300, 347, 300, 349));
        Assert.True(HasInk(bmp, 150, 161, 160, 163));
        Assert.False(HasInk(bmp, 245, 161, 247, 163));
        Assert.False(HasInk(bmp, 200, 200, 500, 320));
    }

    [Fact]
    public void OptFrame_DoesNotHideLifelineInside()
    {
        var e = NewEditor(6, 8);
        e.SetBlock(2, 3, Lifeline.Standard());
        e.AddFrame(new OptFrame(e.C(1, 2), e.C(3, 4), "x > 0"));
        using var bmp = Render(e, frames: true);

        Assert.True(HasInk(bmp, 348, 212, 352, 236));
    }

    [Fact]
    public void RefFrame_IsFilled_AndHidesLifelineUnderIt()
    {
        var e = NewEditor(6, 8);
        e.SetBlock(2, 3, Lifeline.Standard());
        e.AddFrame(new RefFrame(e.C(1, 2), e.C(3, 4), "calc"));
        using var bmp = Render(e, frames: true);

        Assert.False(HasInk(bmp, 348, 212, 352, 236));
    }

    [Fact]
    public void AltFrame_DrawsDashedDividerAtSegmentBoundary()
    {
        var e = NewEditor(6, 8);
        e.AddFrame(new AltFrame(e.C(0, 1), e.C(3, 4), [2], ["a", "b"]));
        using var bmp = Render(e, frames: true);

        Assert.True(HasInk(bmp, 20, 209, 120, 211));
        Assert.False(HasInk(bmp, 20, 196, 120, 206));
    }

    [Fact]
    public void MainFrame_IsDrawnAroundCanvas_OnlyWhenFramesAreShown()
    {
        var e = NewEditor(6, 8);
        using var renderer = new DiagramRenderer(new RenderSettings());
        using var hidden = renderer.RenderToBitmap(e.Diagram, 1f, false, showFrames: false);
        using var shown = renderer.RenderToBitmap(e.Diagram, 1f, false, showFrames: true);

        Assert.False(HasInk(hidden, 0, 0, hidden.Width - 1, hidden.Height - 1));
        Assert.True(HasInk(shown, 3, 100, 5, 100));
    }

    [Fact]
    public void CallToRefFrame_IsDrawnUpToTheFrame_AndNotBeyondIt()
    {
        var e = NewEditor(6, 8);
        e.Put(0, 2, ActivityType.Start, new Message(MessageType.ToRight));
        e.AddFrame(new RefFrame(e.C(3, 2), e.C(4, 3), "calc"));
        using var bmp = Render(e, frames: true);

        Assert.True(HasInk(bmp, 300, 147, 300, 150));
        Assert.False(HasInk(bmp, 700, 147, 720, 150));
    }

    [Fact]
    public void InlineSelf_DrawsBracketInsideOneCell()
    {
        var e = NewEditor(4, 4);
        e.Put(1, 1, ActivityType.Single, new Message(MessageType.InlineSelf, "m"));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 238, 90, 240, 120));
        Assert.True(HasInk(bmp, 225, 77, 235, 80));
        Assert.True(HasInk(bmp, 225, 130, 235, 133));
    }

    [Fact]
    public void InlineCall_ToLifeline_EndsOnTheAxis()
    {
        var e = NewEditor(5, 4);
        e.Put(0, 1, ActivityType.Single, Msg(MessageType.InlineToRight, "m"));
        e.SetBlock(3, 1, Lifeline.Standard(Msg(MessageType.InlineFromLeft)));
        using var bmp = Render(e);

        Assert.True(HasInk(bmp, 300, 77, 300, 80));
        Assert.False(HasInk(bmp, 495, 77, 520, 80));
    }

    [Fact(Skip = "Test with manual review")]
    public void Preview_SampleDiagram_ToPng()
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = renderer.RenderToBitmap(SampleDiagram.Build(), 1f, showGrid: true);

        string path = Path.Combine(Path.GetTempPath(), "sequenceblocker-preview.png");
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        output.WriteLine(path);
    }

    [Fact(Skip = "Test with manual review")]
    public void Preview_OrderCheckout_ToPng()
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = renderer.RenderToBitmap(OrderCheckoutDiagram.Build(), 1f, showGrid: true);

        string path = Path.Combine(Path.GetTempPath(), "sequenceblocker-order-checkout.png");
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        output.WriteLine(path);
    }

    [Fact(Skip = "Test with manual review")]
    public void Preview_StressDiagram_ToPng()
    {
        using var renderer = new DiagramRenderer(new RenderSettings());
        using var bmp = renderer.RenderToBitmap(StressDiagram.Build(), 1f, showGrid: true, showFrames: true);

        string path = Path.Combine(Path.GetTempPath(), "sequenceblocker-stress.png");
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        output.WriteLine(path);
    }
}