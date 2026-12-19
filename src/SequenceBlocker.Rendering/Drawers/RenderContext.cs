using System.Drawing;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.Rendering.Drawers;

internal sealed record RenderContext(Graphics G, RenderSettings Settings, RenderResources Res, CellGeometry Geo, Canvas Canvas, CellRange Range, bool ShowGrid);

internal interface IDrawer
{
    void Draw(RenderContext c);
}