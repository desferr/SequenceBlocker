using System.Drawing;

namespace SequenceBlocker.Rendering;

public static class SelectionOverlay
{
    public static void Draw(Graphics g, CellGeometry geometry, RenderSettings settings, int x, int y, int columns = 1, int rows = 1)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(geometry);
        ArgumentNullException.ThrowIfNull(settings);

        var rect = geometry.CellRect(x, y);
        rect.Width *= columns;
        rect.Height *= rows;
        using var fill = new SolidBrush(Color.FromArgb(Math.Clamp(settings.SelectionFillAlpha, 0, 255), settings.SelectionColor));
        using var pen = new Pen(settings.SelectionColor, settings.SelectionLineWidth);

        g.FillRectangle(fill, rect);
        var inner = RectangleF.Inflate(rect, -settings.SelectionLineWidth / 2, -settings.SelectionLineWidth / 2);
        g.DrawRectangle(pen, inner.X, inner.Y, inner.Width, inner.Height);
    }
}