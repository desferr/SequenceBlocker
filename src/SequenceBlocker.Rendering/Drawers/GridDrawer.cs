namespace SequenceBlocker.Rendering.Drawers;

internal sealed class GridDrawer : IDrawer
{
    public void Draw(RenderContext c)
    {
        if (!c.ShowGrid) return;

        float left = c.Range.X0 * c.Geo.CellWidth;
        float right = (c.Range.X1 + 1) * c.Geo.CellWidth;
        float top = c.Range.Y0 * c.Geo.CellHeight;
        float bottom = (c.Range.Y1 + 1) * c.Geo.CellHeight;

        for (int x = c.Range.X0; x <= c.Range.X1 + 1; x++) c.G.DrawLine(c.Res.Grid, x * c.Geo.CellWidth, top, x * c.Geo.CellWidth, bottom);
        for (int y = c.Range.Y0; y <= c.Range.Y1 + 1; y++) c.G.DrawLine(c.Res.Grid, left, y * c.Geo.CellHeight, right, y * c.Geo.CellHeight);
    }
}