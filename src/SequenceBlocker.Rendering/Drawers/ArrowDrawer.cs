using System.Drawing;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed class ArrowDrawer : IDrawer
{
    public void Draw(RenderContext c)
    {
        var layouts = c.Frames.Count > 0 ? c.Frames : c.Arrows.Any(a => a.Source?.OnRef is not null || a.Target?.OnRef is not null) ? c.FrameGeo.Layout(c.Canvas) : null;

        var visible = new List<(ResolvedArrow Arrow, ArrowShape Shape)>();
        foreach (var arrow in c.Arrows)
        {
            var shape = c.ArrowGeo.Build(arrow, c.Canvas, layouts);
            if (shape.Bounds.IntersectsWith(c.Area)) visible.Add((arrow, shape));
        }

        foreach (var (arrow, shape) in visible) DrawLineWithHead(c, arrow, shape);

        foreach (var (_, shape) in visible) DrawLabel(c, shape);
    }

    private static void DrawLineWithHead(RenderContext c, ResolvedArrow arrow, ArrowShape shape)
    {
        var pen = arrow.IsDashed ? c.Res.DashedLine : c.Res.Line;
        c.G.DrawLines(pen, shape.Points);

        var (a, b) = c.ArrowGeo.HeadCorners(shape);
        if (arrow.Type.IsCall())
        {
            c.G.FillPolygon(c.Res.LineBrush, new[] { shape.Tip, a, b });
        }
        else
        {
            c.G.DrawLine(c.Res.Line, a, shape.Tip);
            c.G.DrawLine(c.Res.Line, b, shape.Tip);
        }
    }
    private static void DrawLabel(RenderContext c, ArrowShape shape)
    {
        if (shape.Text.Length == 0) return;

        var format = shape.LabelPlacement == LabelPlacement.AboveCentered ? c.Res.LabelCentered : c.Res.LabelLeft;

        var layout = new SizeF(shape.LabelMaxWidth, c.Settings.LabelMaxHeight);
        var size = c.G.MeasureString(shape.Text, c.Res.Font, layout, format);

        var rect = shape.LabelPlacement == LabelPlacement.AboveCentered ? new RectangleF(shape.LabelAnchor.X - size.Width / 2, shape.LabelAnchor.Y - size.Height, size.Width, size.Height) : new RectangleF(shape.LabelAnchor.X, shape.LabelAnchor.Y - size.Height / 2, size.Width, size.Height);

        c.G.FillRectangle(c.Res.Background, RectangleF.Inflate(rect, c.Settings.LabelPadding, 1));

        c.G.DrawString(shape.Text, c.Res.Font, c.Res.Text, RectangleF.Inflate(rect, 1, 0), format);
    }
}