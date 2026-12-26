using System.Drawing;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.Tests.Rendering;

public class SelectionOverlayTests
{
    [Fact]
    public void DrawsBorderAndTintInsideTheCell_NothingOutside()
    {
        var settings = new RenderSettings();
        using var bmp = new Bitmap(560, 280);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            SelectionOverlay.Draw(g, new CellGeometry(settings), settings, 1, 1);
        }

        int white = Color.White.ToArgb();
        Assert.NotEqual(white, bmp.GetPixel(141, 100).ToArgb());
        Assert.NotEqual(white, bmp.GetPixel(200, 100).ToArgb());
        Assert.Equal(white, bmp.GetPixel(100, 100).ToArgb());
        Assert.Equal(white, bmp.GetPixel(300, 100).ToArgb());
    }
}