using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed class ActivityDrawer : IDrawer
{
    public void Draw(RenderContext c)
    {
        for (int y = c.Range.Y0; y <= c.Range.Y1; y++)
        {
            for (int x = c.Range.X0; x <= c.Range.X1; x++)
            {
                if (c.Canvas.GetCell(x, y).Block is not Activity activity) continue;

                int level = c.Geo.VisualDepth(activity.Depth);

                for (int l = 0; l < level; l++) DrawLevel(c, c.Geo.ActivityRect(x, y, l), drawTop: false, drawBottom: false);
                DrawLevel(c, c.Geo.ActivityRect(x, y, level), drawTop: activity.Type == ActivityType.Start, drawBottom: activity.Type == ActivityType.End);
            }
        }
    }

    private static void DrawLevel(RenderContext c, RectangleF r, bool drawTop, bool drawBottom)
    {
        c.G.FillRectangle(c.Res.Fill, r);
        c.G.DrawLine(c.Res.Line, r.Left, r.Top, r.Left, r.Bottom);
        c.G.DrawLine(c.Res.Line, r.Right, r.Top, r.Right, r.Bottom);
        if (drawTop) c.G.DrawLine(c.Res.Line, r.Left, r.Top, r.Right, r.Top);
        if (drawBottom) c.G.DrawLine(c.Res.Line, r.Left, r.Bottom, r.Right, r.Bottom);
    }
}