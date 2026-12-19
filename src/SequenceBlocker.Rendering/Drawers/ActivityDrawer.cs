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

                int deepest = c.Geo.VisualDepth(activity.Depth);

                for (int level = 0; level <= deepest; level++)
                {
                    var (top, bottom) = level == 0 ? BaseBorders(activity.Type) : (!HasLevel(c, x, y - 1, level), !HasLevel(c, x, y + 1, level));

                    DrawLevel(c, c.Geo.ActivityRect(x, y, level), top, bottom);
                }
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

    private static (bool Top, bool Bottom) BaseBorders(ActivityType type) => type switch
    {
        ActivityType.Start => (true, false),
        ActivityType.Standard => (false, false),
        ActivityType.End => (false, true),
        ActivityType.Single => (true, true),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown activity type.")
    };

    private static bool HasLevel(RenderContext c, int x, int y, int level) => c.Canvas.TryGetCell(x, y)?.Block is Activity a && c.Geo.VisualDepth(a.Depth) >= level;
}