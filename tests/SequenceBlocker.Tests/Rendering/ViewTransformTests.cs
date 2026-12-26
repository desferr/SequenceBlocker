using System.Drawing;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Rendering;

public class ViewTransformTests
{
    private static ViewTransform Make(float contentW = 2000, float contentH = 1000,
        float viewW = 400, float viewH = 300)
    {
        var v = new ViewTransform();
        v.SetContent(new SizeF(contentW, contentH));
        v.SetViewport(new SizeF(viewW, viewH));
        return v;
    }

    private static void Near(double expected, float actual) => Assert.Equal(expected, actual, 3);

    [Fact]
    public void Defaults_AreZoom1AtOrigin()
    {
        var v = Make();
        Near(1, v.Zoom);
        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
        Assert.Equal(new RectangleF(0, 0, 400, 300), v.VisibleArea);
    }

    [Fact]
    public void ScreenAndLogical_AreInverse()
    {
        var v = Make();
        v.ScrollToPixels(100, 50);
        v.ZoomAt(new PointF(120, 80), 1.7f);

        var logical = new PointF(333, 222);
        var back = v.ScreenToLogical(v.LogicalToScreen(logical));
        Near(logical.X, back.X);
        Near(logical.Y, back.Y);
    }

    [Fact]
    public void ZoomAt_KeepsThePointUnderTheCursor()
    {
        var v = Make();
        v.ScrollToPixels(100, 50);
        var screen = new PointF(200, 100);
        var before = v.ScreenToLogical(screen);

        v.ZoomAt(screen, 2f);

        Near(2, v.Zoom);
        var after = v.ScreenToLogical(screen);
        Near(before.X, after.X);
        Near(before.Y, after.Y);
        Near(200, v.OffsetX);
        Near(100, v.OffsetY);
    }

    [Fact]
    public void Zoom_IsLimited()
    {
        var v = Make();
        v.ZoomAt(PointF.Empty, 1000f);
        Near(ViewTransform.MaxZoom, v.Zoom);
        v.ZoomAt(PointF.Empty, 0.0001f);
        Near(ViewTransform.MinZoom, v.Zoom);
    }

    [Fact]
    public void ZoomingOut_PastTheContent_ResetsOffset()
    {
        var v = Make(1000, 500, 400, 300);
        v.ScrollToPixels(300, 100);

        v.SetZoomAt(PointF.Empty, 0.25f);

        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void ScrollByPixels_IsClampedToTheContent()
    {
        var v = Make(1000, 500, 400, 300);

        v.ScrollByPixels(10_000, 10_000);
        Near(600, v.OffsetX);
        Near(200, v.OffsetY);

        v.ScrollByPixels(-10_000, -10_000);
        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void ScrollIsMeasuredInScreenPixels()
    {
        var v = Make();
        v.SetZoomAt(PointF.Empty, 2f);

        v.ScrollByPixels(100, 0);
        Near(50, v.OffsetX);

        v.ScrollToPixels(200, 60);
        Near(100, v.OffsetX);
        Near(30, v.OffsetY);
        Near(200, v.OffsetPixelsX);
    }

    [Fact]
    public void SetViewport_ReclampsOffset()
    {
        var v = Make(1000, 500, 400, 300);
        v.ScrollToPixels(600, 0);

        v.SetViewport(new SizeF(800, 300));

        Near(200, v.OffsetX);
    }

    [Fact]
    public void SetContent_ReclampsOffset()
    {
        var v = Make(1000, 500, 400, 300);
        v.ScrollToPixels(600, 200);

        v.SetContent(new SizeF(500, 300));

        Near(100, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void VisibleArea_FollowsZoomAndOffset()
    {
        var v = Make();
        v.SetZoomAt(PointF.Empty, 2f);
        v.ScrollToPixels(200, 100);

        Assert.Equal(new RectangleF(100, 50, 200, 150), v.VisibleArea);
    }

    [Fact]
    public void Fit_ChoosesTheSmallerRatio_AndResetsOffset()
    {
        var v = Make(1000, 500, 500, 500);
        v.ScrollToPixels(10, 10);

        v.FitToViewport(marginPixels: 0);

        Near(0.5, v.Zoom);
        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void Fit_RespectsTheMargin()
    {
        var v = Make(1000, 500, 500, 500);
        v.FitToViewport(marginPixels: 10);
        Near(0.48, v.Zoom);
    }

    [Fact]
    public void Fit_IsLimitedByZoomRange()
    {
        var small = Make(10, 10, 1000, 1000);
        small.FitToViewport();
        Near(ViewTransform.MaxZoom, small.Zoom);

        var huge = Make(100_000, 100_000, 400, 300);
        huge.FitToViewport();
        Near(ViewTransform.MinZoom, huge.Zoom);
    }

    [Fact]
    public void Fit_WithEmptyContent_ChangesNothing()
    {
        var v = Make(0, 0, 400, 300);
        v.FitToViewport();
        Near(1, v.Zoom);
    }

    [Fact]
    public void Reset_RestoresZoomAndOffset()
    {
        var v = Make();
        v.ZoomAt(new PointF(50, 50), 2f);
        v.ScrollByPixels(100, 100);

        v.Reset();

        Near(1, v.Zoom);
        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void ContentPixels_IsContentTimesZoom()
    {
        var v = Make(1000, 500);
        v.SetZoomAt(PointF.Empty, 2f);
        Assert.Equal(new SizeF(2000, 1000), v.ContentPixels);
    }

    [Fact]
    public void EnsureVisible_AlreadyVisible_ChangesNothing()
    {
        var v = Make();
        v.EnsureVisible(new RectangleF(100, 100, 140, 70));
        Near(0, v.OffsetX);
        Near(0, v.OffsetY);
    }

    [Fact]
    public void EnsureVisible_RectToTheRightAndBelow_AlignsItsFarEdges()
    {
        var v = Make();
        v.EnsureVisible(new RectangleF(500, 400, 140, 70));
        Near(240, v.OffsetX);
        Near(170, v.OffsetY);
    }

    [Fact]
    public void EnsureVisible_RectToTheLeft_AlignsItsNearEdge()
    {
        var v = Make();
        v.ScrollToPixels(600, 300);
        v.EnsureVisible(new RectangleF(100, 50, 140, 70));
        Near(100, v.OffsetX);
        Near(50, v.OffsetY);
    }

    [Fact]
    public void EnsureVisible_RectLargerThanWindow_AlignsTopLeft()
    {
        var v = Make(2000, 1000, 100, 100);
        v.EnsureVisible(new RectangleF(300, 200, 140, 70));
        Near(300, v.OffsetX);
        Near(170, v.OffsetY);
    }
}