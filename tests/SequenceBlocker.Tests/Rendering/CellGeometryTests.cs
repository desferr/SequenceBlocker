using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Rendering;

public class CellGeometryTests
{
    private static CellGeometry Geo(RenderSettings? s = null) => new(s ?? new RenderSettings());

    private static void Near(double expected, float actual) => Assert.Equal(expected, actual, 3);

    [Fact]
    public void CellRect_AndAxis_AreCorrect()
    {
        var g = Geo();
        Assert.Equal(new RectangleF(280, 140, 140, 70), g.CellRect(2, 2));
        Near(350, g.AxisX(2));
    }

    [Fact]
    public void CellAt_IsInverseOfCellRect()
    {
        var g = Geo();
        Assert.Equal((2, 3), g.CellAt(new PointF(350, 215)));
        Assert.Equal((0, 0), g.CellAt(new PointF(0, 0)));
        Assert.Equal((-1, 0), g.CellAt(new PointF(-1, 5)));
    }

    [Fact]
    public void CanvasSize_IsCellsTimesCellSize()
        => Assert.Equal(new SizeF(560, 280), Geo().CanvasSize(4, 4));

    [Fact]
    public void VisibleRange_SingleCell()
    {
        var r = Geo().VisibleRange(new RectangleF(0, 0, 140, 70), 10, 10);
        Assert.Equal(new CellRange(0, 0, 0, 0), r);
    }

    [Fact]
    public void VisibleRange_AreaCrossingCellBoundaries()
    {
        var r = Geo().VisibleRange(new RectangleF(100, 50, 100, 100), 10, 10);
        Assert.Equal(new CellRange(0, 0, 1, 2), r);
    }

    [Fact]
    public void VisibleRange_IsClampedToCanvas()
    {
        var r = Geo().VisibleRange(new RectangleF(-500, -500, 5000, 5000), 4, 3);
        Assert.Equal(new CellRange(0, 0, 3, 2), r);
    }

    [Fact]
    public void VisibleRange_OutsideCanvas_IsEmpty()
        => Assert.True(Geo().VisibleRange(new RectangleF(2000, 0, 100, 100), 4, 4).IsEmpty);

    [Fact]
    public void DepthStep_DefaultsToHalfActivityWidth()
        => Near(7, Geo().DepthStep);

    [Fact]
    public void DepthStep_ShrinksInNarrowCells()
        => Near(2.5, Geo(new RenderSettings { CellWidth = 60 }).DepthStep);

    [Fact]
    public void DepthStep_IsZeroWhenThereIsNoRoom()
        => Near(0, Geo(new RenderSettings { CellWidth = 20 }).DepthStep);

    [Theory]
    [InlineData(40)]
    [InlineData(60)]
    [InlineData(100)]
    [InlineData(140)]
    [InlineData(200)]
    public void DeepestActivity_NeverLeavesTheCell(float cellWidth)
    {
        var s = new RenderSettings { CellWidth = cellWidth };
        var g = Geo(s);
        var deepest = g.ActivityRect(0, 0, s.MaxVisualDepth);
        Assert.True(deepest.Right <= g.CellRect(0, 0).Right - s.DepthRightMargin + 0.001f);
    }

    [Fact]
    public void ActivityRect_DepthBeyondLimit_IsClamped()
        => Assert.Equal(Geo().ActivityRect(1, 1, 6), Geo().ActivityRect(1, 1, 50));

    [Fact]
    public void ActivityRect_EachLevelShiftsRightByStep()
    {
        var g = Geo();
        Near(g.ActivityRect(1, 1, 0).Left + 14, g.ActivityRect(1, 1, 2).Left);
    }

    [Fact]
    public void ActivityRect_Depth0_IsCenteredOnAxisAndFillsCellHeight()
    {
        var r = Geo().ActivityRect(1, 1, 0);
        Near(203, r.Left);
        Near(217, r.Right);
        Near(70, r.Top);
        Near(70, r.Height);
    }

    [Theory]
    [InlineData(MessageSlot.TopLeft, 203, 78.4)]
    [InlineData(MessageSlot.BottomLeft, 203, 131.6)]
    [InlineData(MessageSlot.TopRight, 217, 78.4)]
    [InlineData(MessageSlot.BottomRight, 217, 131.6)]
    [InlineData(MessageSlot.CenterRight, 217, 105)]
    public void SlotPoint_Depth0_Cell_1_1(MessageSlot slot, double x, double y)
    {
        var p = Geo().SlotPoint(1, 1, slot, 0);
        Near(x, p.X);
        Near(y, p.Y);
    }

    [Fact]
    public void SlotPoint_FollowsActivityDepth()
    {
        var g = Geo();
        Near(g.SlotPoint(1, 1, MessageSlot.TopRight, 0).X + 14, g.SlotPoint(1, 1, MessageSlot.TopRight, 2).X);
    }

    [Fact]
    public void CenterLeft_IsLeftEdgeOfNewbornBoxAtItsVerticalCenter()
    {
        var g = Geo();
        var box = g.ObjectBox(2, 3, LifelineType.Newborn);
        var p = g.SlotPoint(2, 3, MessageSlot.CenterLeft, 0);
        Near(box.Left, p.X);
        Near(box.Top + box.Height / 2, p.Y);
    }

    [Fact]
    public void CreateArrow_IsHorizontal_CenterRightAndCenterLeftShareHeight()
    {
        var g = Geo();
        var source = g.SlotPoint(0, 4, MessageSlot.CenterRight, 0);
        var target = g.SlotPoint(3, 4, MessageSlot.CenterLeft, 0);
        Near(source.Y, target.Y);
    }

    [Fact]
    public void ObjectBox_Start_SitsAtTop_Newborn_IsCentered()
    {
        var g = Geo();
        var start = g.ObjectBox(1, 2, LifelineType.Start);
        var born = g.ObjectBox(1, 2, LifelineType.Newborn);

        Near(140 + 7, start.Top);
        Near(140 + 17.5, born.Top);
        Near(112, start.Width);
        Near(35, born.Height);
        Near(g.AxisX(1), start.Left + start.Width / 2);
    }

    [Fact]
    public void LifelineAxis_ForEachType()
    {
        var g = Geo();
        float axis = g.AxisX(1);

        var std = g.LifelineAxis(1, 1, LifelineType.Standard);
        Assert.Equal((new PointF(axis, 70), new PointF(axis, 140)), std);

        var end = g.LifelineAxis(1, 1, LifelineType.End);
        Assert.Equal((new PointF(axis, 70), new PointF(axis, 105)), end);

        var start = g.LifelineAxis(1, 1, LifelineType.Start);
        Near(g.ObjectBox(1, 1, LifelineType.Start).Bottom, start.From.Y);
        Near(140, start.To.Y);

        var born = g.LifelineAxis(1, 1, LifelineType.Newborn);
        Near(g.ObjectBox(1, 1, LifelineType.Newborn).Bottom, born.From.Y);
    }

    [Theory]
    [InlineData(0f, 70f)]
    [InlineData(140f, -1f)]
    public void InvalidCellSize_Throws(float w, float h)
        => Assert.Throws<ArgumentOutOfRangeException>(() => Geo(new RenderSettings { CellWidth = w, CellHeight = h }));

    [Fact]
    public void ActivityWiderThanCell_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Geo(new RenderSettings { ActivityWidth = 200 }));
}