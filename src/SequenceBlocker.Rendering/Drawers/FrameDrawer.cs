using System.Drawing;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed class FrameDrawer : IDrawer
{
    public void Draw(RenderContext c)
    {
        if (!c.ShowFrames) return;

        float margin = c.Settings.FrameLineWidth;
        foreach (var layout in c.Frames)
        {
            if (!RectangleF.Inflate(layout.Rect, margin, margin).IntersectsWith(c.Area)) continue;
            DrawFrame(c, layout);
        }
    }

    private static void DrawFrame(RenderContext c, FrameLayout layout)
    {
        var r = layout.Rect;
        var tab = c.FrameGeo.TabRect(layout);

        if (layout.Frame is RefFrame) c.G.FillRectangle(c.Res.Fill, r);
        c.G.DrawRectangle(c.Res.FrameLine, r.X, r.Y, r.Width, r.Height);

        if (layout.Frame is AltFrame) DrawAltParts(c, layout);

        DrawTab(c, layout, tab);

        if (layout.Frame is RefFrame refFrame) DrawRefBody(c, layout, refFrame, tab);
    }

    private static void DrawAltParts(RenderContext c, FrameLayout layout)
    {
        var r = layout.Rect;

        foreach (float y in c.FrameGeo.DividerYs(layout)) c.G.DrawLine(c.Res.FrameDashedLine, r.Left, y, r.Right, y);

        foreach (var label in c.FrameGeo.AltConditions(layout))
        {
            c.G.FillRectangle(c.Res.Background, RectangleF.Inflate(label.Rect, 1 ,0));
            c.G.DrawString(label.Text, c.Res.Font, c.Res.Text, label.Rect, c.Res.NoWrapCentered);
        }
    }
    private static void DrawTab(RenderContext c, FrameLayout layout, RectangleF tab)
    {
        var polygon = c.FrameGeo.TabPolygon(tab);
        c.G.FillPolygon(c.Res.Fill, polygon);
        c.G.DrawPolygon(c.Res.FrameLine, polygon);

        c.G.DrawString(c.FrameGeo.TabText(layout.Frame), c.Res.Font, c.Res.Text, c.FrameGeo.TabTextArea(tab), c.Res.FrameTabText);
    }
    private static void DrawRefBody(RenderContext c, FrameLayout layout, RefFrame frame, RectangleF tab)
    {
        float pad = c.Settings.FrameTextPadding;
        var r = layout.Rect;
        var area = RectangleF.FromLTRB(r.Left + pad, tab.Bottom + pad, r.Right - pad, r.Bottom - pad);
        if (area.Width <= 0 || area.Height <= 0) return;

        c.G.DrawString(FrameGeometry.RefBodyText(frame), c.Res.Font, c.Res.Text, area, c.Res.CenteredText);
    }
}