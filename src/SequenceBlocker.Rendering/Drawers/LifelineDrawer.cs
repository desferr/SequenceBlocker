using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed class LifelineDrawer : IDrawer
{
    public void Draw(RenderContext c)
    {
        for (int y = c.Range.Y0; y <= c.Range.Y1; y++)
        {
            for (int x = c.Range.X0; x <= c.Range.X1; x++)
            {
                if (c.Canvas.GetCell(x, y).Block is not Lifeline lifeline) continue;

                var (from, to) = c.Geo.LifelineAxis(x, y, lifeline.Type);
                if (from != to) c.G.DrawLine(c.Res.DashedLine, from, to);

                switch (lifeline.Type)
                {
                    case LifelineType.Start or LifelineType.Newborn:
                        DrawObjectBox(c, x, y, lifeline);
                        break;
                    case LifelineType.End:
                        DrawCross(c, x, y);
                        break;
                    case LifelineType.Standard:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(lifeline.Type), lifeline.Type, "An unknown type of lifeline.");
                }
            }
        }
    }

    private static void DrawObjectBox(RenderContext c, int x, int y, Lifeline lifeline)
    {
        var box = c.Geo.ObjectBox(x, y, lifeline.Type);
        c.G.FillRectangle(c.Res.Fill, box);
        c.G.DrawRectangle(c.Res.Line, box.X, box.Y, box.Width, box.Height);

        var textArea = RectangleF.Inflate(box, -c.Settings.ObjectTextPaddingX, -c.Settings.ObjectTextPaddingY);
        c.G.DrawString(ObjectLabel.Format(lifeline.ObjectInfo!), c.Res.Font, c.Res.Text, textArea, c.Res.CenteredText);
    }
    private static void DrawCross(RenderContext c, int x, int y)
    {
        var center = c.Geo.EndCrossCenter(x, y);
        float h = c.Settings.EndCrossSize / 2;
        c.G.DrawLine(c.Res.Line, center.X - h, center.Y - h, center.X + h, center.Y + h);
        c.G.DrawLine(c.Res.Line, center.X - h, center.Y + h, center.X + h, center.Y - h);
    }
}