using System.Drawing;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed record RenderContext(Graphics G, RenderSettings Settings, RenderResources Res, CellGeometry Geo, Canvas Canvas, CellRange Range, bool ShowGrid, RectangleF Area, IReadOnlyList<ResolvedArrow> Arrows, ArrowGeometry ArrowGeo, bool ShowFrames, IReadOnlyList<FrameLayout> Frames, FrameGeometry FrameGeo);

internal interface IDrawer
{
    void Draw(RenderContext c);
}